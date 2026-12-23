using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Property-change routing: which ViewModels the movie patches subscribe, re-announcing declared changes, overlay changes, auto popups, and typed-text echo.
    /// And what the game's own moves of everything moved (BulkMove).
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>True when this ViewModel's screen wants live property-change events routed in.</summary>
        public bool WantsPropertyChanges(object? dataSource)
        {
            if (dataSource == null)
            {
                return false;
            }

            ScreenDescriptor? descriptor = _registry.Resolve(dataSource.GetType());
            return descriptor != null
                && (descriptor.ReannounceOnPropertyChange.Count > 0
                    || descriptor.TextEchoProperty != null
                    || descriptor.AutoPopups != null
                    || descriptor.TurnedTabProperty != null
                    || descriptor.OverlaySession != null);
        }

        /// <summary>
        /// Properties holding child ViewModels whose change events should route to this
        /// ViewModel as well (children created once and mutated in place fire no events on
        /// their host).
        /// </summary>
        public IReadOnlyList<string> GetChildSubscriptionProperties(object? dataSource)
        {
            if (dataSource == null)
            {
                return Array.Empty<string>();
            }

            ScreenDescriptor? descriptor = _registry.Resolve(dataSource.GetType());
            return descriptor?.ChildViewModelProperties ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        /// <summary>
        /// A property changed on a live ViewModel (routed from the typed
        /// PropertyChangedWithValue events by the game-facing layer). If it belongs to the
        /// top context and is declared in ReannounceOnPropertyChange, the screen re-announces
        /// with live content.
        /// </summary>
        public void OnViewModelPropertyChanged(object? viewModel, string? propertyName)
        {
            if (viewModel == null || propertyName == null)
            {
                return;
            }

            PurgeDeadContexts();
            foreach (OverlayEntry overlay in _overlays)
            {
                if (!ReferenceEquals(overlay.ViewModel, viewModel))
                {
                    continue;
                }

                // An overlay's session takes the change first: the flag opens it, and
                // while it is up the change is its own (typed text, declared content).
                if (HandleOverlaySessionChange(overlay, propertyName))
                {
                    return;
                }

                if (IsDeclaredChange(overlay.Descriptor, propertyName) && !ThePanelWentAway(overlay, propertyName))
                {
                    if (overlay.Descriptor.SpeaksOncePerFrame || overlay.Panel != null)
                    {
                        // The game may be in the middle of its own update: the overlay is
                        // composed at the frame's upkeep, when everything is set.
                        overlay.ChangedSinceComposed = propertyName;
                    }
                    else
                    {
                        AnnounceOverlay(overlay, propertyName);
                    }
                }

                return;
            }

            NoteTurnedTab(viewModel, propertyName);

            // Auto popups open on the game's own schedule: any routed change on a host
            // that declares them — top or buried — re-checks visibility. A popup already
            // on top re-announces on the changes its own descriptor declares (a follow-up
            // decision swaps content on the same popup ViewModel; child routing reports
            // those events as the host's).
            NarrationContext? autoPopupHost = null;
            foreach (NarrationContext candidate in _contexts)
            {
                if (ReferenceEquals(candidate.ViewModel, viewModel) && candidate.Descriptor.AutoPopups != null)
                {
                    autoPopupHost = candidate;
                    break;
                }
            }

            if (autoPopupHost != null)
            {
                if (CheckAutoPopups(autoPopupHost, propertyName))
                {
                    return; // the popup announced itself
                }

                NarrationContext? currentTop = Top;
                if (currentTop != null
                    && !ReferenceEquals(currentTop, autoPopupHost)
                    && IsAutoPopupOf(autoPopupHost, currentTop)
                    && IsDeclaredChange(currentTop.Descriptor, propertyName))
                {
                    SayTheChangeInItsTime(currentTop);
                    return;
                }
            }

            NarrationContext? context = Top;
            if (context == null
                || !ReferenceEquals(context.ViewModel, viewModel)
                || !context.IsAvailable())
            {
                return; // Buried or unknown screens stay silent; the top context owns speech.
            }

            if (context.Descriptor.TextEchoProperty != null
                && string.Equals(context.Descriptor.TextEchoProperty, propertyName, StringComparison.Ordinal))
            {
                AnnounceTextEcho(context);
                return;
            }

            if (IsDeclaredChange(context.Descriptor, propertyName))
            {
                SayTheChangeInItsTime(context);
            }
        }

        /// <summary>A declared change of a screen: said now, or at the frame's upkeep where the screen speaks once a frame.</summary>
        private void SayTheChangeInItsTime(NarrationContext context)
        {
            if (context.Descriptor.SpeaksOncePerFrame)
            {
                context.ChangeIsDue = true;
            }
            else
            {
                SayTheChange(context);
            }
        }

        /// <summary>
        /// The upkeep's part for a screen that speaks once a frame (SpeaksOncePerFrame): what
        /// changed on it is said now, when the game has set all of it, unless the game has set it
        /// back as well. Where something came up over the screen in the meantime, it waits until
        /// the screen is in front again.
        /// </summary>
        private void SayWhatChanged()
        {
            NarrationContext? top = Top;
            if (top == null || !top.ChangeIsDue || !top.IsAvailable())
            {
                return;
            }

            if (WhatItsChangesHold(top).SequenceEqual(top.HeldAsSaid))
            {
                top.ChangeIsDue = false;
                return;
            }

            SayTheChange(top);
        }

        /// <summary>What the properties with a declared change hold now. Nothing for a screen that speaks at each change: it holds none against another.</summary>
        private IReadOnlyList<object?> WhatItsChangesHold(NarrationContext context) =>
            context.Descriptor.SpeaksOncePerFrame
                ? context.Descriptor.ReannounceOnPropertyChange
                    .Select(property => ReflectionAccess.ReadProperty<object?>(context.ViewModel, property, _log))
                    .ToArray()
                : Array.Empty<object?>();

        /// <summary>All that the screen shows now has been said: a change from here on is held against it.</summary>
        private void IsSaidAsItIs(NarrationContext context)
        {
            context.ChangeIsDue = false;
            context.HeldAsSaid = WhatItsChangesHold(context);
        }

        /// <summary>
        /// The player has this screen before them from here on, and a change is held against what
        /// it shows now. One that still waits for its turn stays news (SayWhatChanged).
        /// </summary>
        private void TakesCharge(NarrationContext context)
        {
            context.InCharge = true;
            if (!context.ChangeIsDue)
            {
                IsSaidAsItIs(context);
            }
        }

        private void SayTheChange(NarrationContext context)
        {
            IsSaidAsItIs(context);
            TheScreenSaysItself();
            ScreenDescriptor descriptor = context.Descriptor;
            if ((descriptor.ReannounceRestartsList || descriptor.ReannounceRestartsScreen) && context.Source != null)
            {
                context.Navigator = new ListNavigator(context.Source); // a fresh one stands before the first row
            }

            if (descriptor.ReannounceRestartsScreen)
            {
                // The whole screen was swapped in place: the new content's hint is news.
                _screenReader.Announce(Sentences.Join(BuildAttachParts(context)), AnnouncementPriority.High);
            }
            else
            {
                AnnounceChangedContent(context);
            }
        }

        /// <summary>
        /// The game is about to run a method of a screen's view model (BulkMovePatch). Where the
        /// screen declares it as a bulk move, the screen is looked at now, and what comes back
        /// says, once the game is done, what was moved: at once or behind the game's own words, as
        /// every answer to a key. Null where there is nothing to say.
        /// </summary>
        internal Action? WatchBulkMove(object viewModel, string method)
        {
            BulkMove? move = _contexts.Find(context => ReferenceEquals(context.ViewModel, viewModel))
                ?.Descriptor.BulkMoves.FirstOrDefault(declared => declared.Method == method);
            string what = $"bulk move '{method}'";
            Func<string>? whatMoved = move == null
                ? null
                : ReflectionAccess.Guard<Func<string>?>(_log, what, null, () => move.Watch(viewModel, _log));
            if (whatMoved == null)
            {
                return null;
            }

            TheGameActsNow(cutsOff: false);
            return () =>
            {
                string? text = ReflectionAccess.Guard<string?>(_log, what, null, whatMoved);
                if (text != null)
                {
                    _screenReader.Announce(text, BehindTheGame);
                }
            };
        }

        /// <summary>
        /// A declared change re-reads the screen's live content. The usage hint spoke at
        /// attach and would be noise here; so is the screen's name where the descriptor
        /// says so (ScreenNameSpeech: the board game's turn switches, every conversation
        /// line). Of a hint in parts, those that are new follow the content (AttachHintParts).
        /// An introduction still waiting for its content (IntroductionWaitsForContent)
        /// completes on the first change that brings some: the content, then the hint,
        /// without the name the attach already spoke.
        /// </summary>
        private void AnnounceChangedContent(NarrationContext context)
        {
            if (context.IntroductionPending)
            {
                List<string> content = BuildContentParts(context);
                if (!HasSomethingToSay(context, content))
                {
                    return; // still nothing to say; wait for the next change
                }

                context.IntroductionPending = false;
                List<string> parts = AssembleParts(context, content, includeHint: true, name: string.Empty);
                _screenReader.Announce(Sentences.Join(parts), AnnouncementPriority.High);
                return;
            }

            List<string> changed = BuildAttachParts(
                context,
                includeHint: false,
                includeScreenName: context.Descriptor.ScreenNameSpeech == ScreenNameSpeech.Always);
            if (changed.Exists(Sentences.SaysSomething))
            {
                changed.AddRange(NewPartsOfTheHint(context));
            }

            string text = Sentences.Join(changed);
            if (text.Length > 0)
            {
                _screenReader.Announce(text, AnnouncementPriority.High);
            }
        }

        /// <summary>The parts of the hint that the player did not hear with the screen's last text (ScreenDescriptor.AttachHintParts); none where the hint is one text.</summary>
        private IEnumerable<string> NewPartsOfTheHint(NarrationContext context)
        {
            IReadOnlyList<string> heard = context.HintHeard;
            return context.Descriptor.AttachHintParts == null ? Array.Empty<string>() : Hint(context).Except(heard);
        }

        /// <summary>
        /// Seed the echo diff base so pre-filled default text is not replayed as typing. The
        /// game's reason is not seeded: the one popup it uses for all its questions can still
        /// hold the reason of the last one, and an empty field is refused before any key.
        /// </summary>
        private void SeedTextEchoState(NarrationContext context)
        {
            if (context.Descriptor.TextEchoProperty != null)
            {
                context.LastEchoText = ReflectionAccess.ReadProperty<string>(
                    context.ViewModel, context.Descriptor.TextEchoProperty, _log);
                context.OpeningKeyTypes = true;
            }
        }

        /// <summary>
        /// The echo property changed on the focused text field: speak the diff (the typed
        /// or deleted characters) at Interrupt priority — fast typing preempts itself and
        /// repeated characters bypass the dedup window.
        /// </summary>
        private void AnnounceTextEcho(NarrationContext context)
        {
            if (context.OpeningKeyTypes)
            {
                return; // not the player's: FinishTextEcho takes it out
            }

            ScreenDescriptor descriptor = context.Descriptor;
            string? newText = ReflectionAccess.ReadProperty<string>(
                context.ViewModel, descriptor.TextEchoProperty, _log);
            bool obfuscated = descriptor.TextEchoObfuscatedProperty != null
                && ReflectionAccess.ReadProperty<bool>(
                    context.ViewModel, descriptor.TextEchoObfuscatedProperty, _log);
            string? echo = TextEchoComposer.ComposeChange(context.LastEchoText, newText, obfuscated);
            context.EchoReasonDue |= !IsSameText(context.LastEchoText, newText);
            context.LastEchoText = newText;
            if (echo != null)
            {
                _screenReader.Announce(echo, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Writes into the text field of the screen in front (round 149, the console's earlier
        /// commands and completions). Nobody typed it, so it is not echoed: who writes it says it.
        /// </summary>
        internal void WriteIntoTheField(string text)
        {
            NarrationContext? context = PeekAvailableTop();
            if (context?.Descriptor.TextEchoProperty != null)
            {
                context.LastEchoText = text; // before the write, which tells of the change
                ReflectionAccess.WriteProperty(context.ViewModel, context.Descriptor.TextEchoProperty, text, _log);
            }
        }

        /// <summary>
        /// What a text field leaves for the frame after (round 122, read from the game's
        /// code, v1.5.7). A dialog's field takes the keyboard while the dialog loads, and
        /// the letter of the very key that opened it arrives after that: a name dialog
        /// opened with Space began with a space. That letter goes here and not in the change
        /// itself, where the field still counts its cursor from it. And the game runs its
        /// rule about a text only after it has told of the new one: the reason against it is
        /// there by now, and is said when it is a new one.
        /// </summary>
        private void FinishTextEcho()
        {
            NarrationContext? top = Top;
            string? textProperty = top?.Descriptor.TextEchoProperty;
            if (textProperty == null)
            {
                return;
            }

            if (top!.OpeningKeyTypes)
            {
                if (!IsSameText(ReflectionAccess.ReadProperty<string>(top.ViewModel, textProperty, _log), top.LastEchoText))
                {
                    _log.Info("The key that opened the text field typed into it; that is taken out.");
                    ReflectionAccess.WriteProperty(top.ViewModel, textProperty, top.LastEchoText ?? string.Empty, _log);
                }

                top.OpeningKeyTypes = false;
            }
            else if (top.EchoReasonDue)
            {
                top.EchoReasonDue = false;
                string? reason = top.Descriptor.TextEchoValidationProperty == null
                    ? null
                    : ReflectionAccess.ReadPropertyAsText(top.ViewModel, top.Descriptor.TextEchoValidationProperty, _log);
                string? announcement = TextEchoComposer.ComposeValidationChange(top.LastEchoReason, reason);
                top.LastEchoReason = reason;
                if (announcement != null)
                {
                    _screenReader.Announce(announcement, AnnouncementPriority.High);
                }
            }
        }

        private static bool IsSameText(string? one, string? other) =>
            string.Equals(one ?? string.Empty, other ?? string.Empty, StringComparison.Ordinal);

        /// <summary>Is this context one of the host's declared auto popups? (Descriptors are registered instances.)</summary>
        private static bool IsAutoPopupOf(NarrationContext host, NarrationContext candidate)
        {
            var entries = host.Descriptor.AutoPopups;
            if (entries == null)
            {
                return false;
            }

            foreach ((_, _, ScreenDescriptor popupDescriptor) in entries)
            {
                if (ReferenceEquals(popupDescriptor, candidate.Descriptor))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ThePanelWentAway(OverlayEntry overlay, string propertyName) =>
            propertyName == overlay.Descriptor.OverlayShownProperty
            && !ReflectionAccess.ReadProperty<bool>(overlay.ViewModel, propertyName, _log);

        private static bool IsDeclaredChange(ScreenDescriptor descriptor, string propertyName)
        {
            foreach (string declaredName in descriptor.ReannounceOnPropertyChange)
            {
                if (string.Equals(declaredName, propertyName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
