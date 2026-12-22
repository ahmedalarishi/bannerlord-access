using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Overlays and companions: floating narration that never enters the stack (hints, objectives, notices, news), the modal Enter, Ctrl+O review, and the silent companion ViewModels.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// True when a screen that is up already says this message-log line in its own
        /// words (ScreenDescriptor.MutedMessageTextIds; round 94: the board game's move
        /// messages). The game-facing caller resolves a game text id to its current
        /// text; a line is muted only when it is exactly one of those texts.
        /// </summary>
        public bool IsMessageMuted(string? text, Func<string, string?> resolveGameText)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            PurgeDeadContexts();
            string line = text!.Trim();
            foreach (NarrationContext context in _contexts)
            {
                foreach (string id in context.Descriptor.MutedMessageTextIds)
                {
                    string? muted = ReflectionAccess.Guard<string?>(
                        _log, $"game text '{id}'", null, () => resolveGameText(id));
                    if (muted != null && string.Equals(muted.Trim(), line, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private NarrationContext? FindOverlaySession(OverlayEntry overlay)
        {
            foreach (NarrationContext context in _contexts)
            {
                if (context.IsOverlaySession && ReferenceEquals(context.ViewModel, overlay.ViewModel))
                {
                    return context;
                }
            }

            return null;
        }

        /// <summary>
        /// A change on an overlay that declares a session (round 96). No session up: the
        /// flag may have just come up, which opens one. A session up: the change is the
        /// session's, handled as on any screen (declared content re-read, typed text
        /// echoed), and the overlay itself stays quiet. True when the session took it.
        /// </summary>
        private bool HandleOverlaySessionChange(OverlayEntry overlay, string propertyName)
        {
            if (overlay.Descriptor.OverlaySession == null)
            {
                return false;
            }

            NarrationContext? session = FindOverlaySession(overlay);
            if (session == null)
            {
                return TryOpenOverlaySession(overlay);
            }

            if (session.Descriptor.TextEchoProperty != null
                && string.Equals(session.Descriptor.TextEchoProperty, propertyName, StringComparison.Ordinal))
            {
                AnnounceTextEcho(session);
            }
            else if (IsDeclaredChange(session.Descriptor, propertyName))
            {
                SayTheChangeInItsTime(session);
            }

            return true;
        }

        /// <summary>
        /// Opens the overlay's session when its flag reads true and none is open: a
        /// screen over the overlay's own view model, alive exactly as long as the flag
        /// (the purge then speaks its SessionClosedAnnouncement). It introduces itself
        /// here, so the per-frame upkeep finds it already announced and in charge.
        /// </summary>
        private bool TryOpenOverlaySession(OverlayEntry overlay)
        {
            if (overlay.Descriptor.OverlaySession == null || FindOverlaySession(overlay) != null)
            {
                return false;
            }

            (string visibleProperty, ScreenDescriptor sessionDescriptor) = overlay.Descriptor.OverlaySession.Value;
            object viewModel = overlay.ViewModel;
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, visibleProperty, _log))
            {
                return false;
            }

            Func<bool> overlayAlive = overlay.IsAlive;
            bool SessionLive() =>
                ReflectionAccess.Guard(_log, "overlay liveness probe", false, overlayAlive)
                && ReflectionAccess.ReadProperty<bool>(viewModel, visibleProperty, _log);

            var session = new NarrationContext(viewModel, sessionDescriptor, SessionLive, SessionLive)
            {
                IsOverlaySession = true,
                SeenAvailable = true,
            };
            ListSource? source = sessionDescriptor.CustomListSource != null
                ? ReflectionAccess.Guard<ListSource?>(_log, "session list source", null,
                    () => sessionDescriptor.CustomListSource(viewModel, _log))
                : ViewModelListSourceFactory.TryCreate(viewModel, sessionDescriptor, _log);
            session.UseList(source);
            SeedTextEchoState(session);
            _contexts.Add(session);
            _focusOffset = 0;
            _log.Info($"Overlay session opened: '{sessionDescriptor.ScreenName}' over '{overlay.Descriptor.ScreenName}'.");
            Introduce(session);
            return true;
        }

        /// <summary>An overlay session that ended says so: the keyboard is the player's again.</summary>
        private void AnnounceSessionClose(NarrationContext closed)
        {
            if (!closed.IsOverlaySession)
            {
                return;
            }

            _log.Info($"Overlay session closed: '{closed.Descriptor.ScreenName}'.");
            if (!string.IsNullOrWhiteSpace(closed.Descriptor.SessionClosedAnnouncement))
            {
                _screenReader.Announce(closed.Descriptor.SessionClosedAnnouncement!, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>Is an overlay with this screen name currently live? (e.g. "Orders".)</summary>
        public bool HasLiveOverlayNamed(string screenName)
        {
            PurgeDeadContexts();
            foreach (OverlayEntry overlay in _overlays)
            {
                if (overlay.Descriptor.ScreenName == screenName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The view model of a live overlay, by its screen name; null when none is live.
        /// For a game-facing reader that needs the overlay's own state (the battle order
        /// panel's formations and sets, round 111). When the game has loaded the same
        /// screen more than once, the newest live one is the answer. It changes nothing:
        /// an overlay's own composer may ask it while the overlays are being gone through.
        /// </summary>
        public object? TryGetOverlayViewModel(string screenName)
        {
            for (int index = _overlays.Count - 1; index >= 0; index--)
            {
                OverlayEntry overlay = _overlays[index];
                if (overlay.Descriptor.ScreenName == screenName
                    && ReflectionAccess.Guard(_log, "overlay liveness probe", false, overlay.IsAlive))
                {
                    return overlay.ViewModel;
                }
            }

            return null;
        }

        /// <summary>
        /// Enter pressed with no navigable context: a modal overlay (a full-screen story
        /// notification demanding a click) that declares a modal flag and a dismiss method
        /// gets activated. Returns true when one was.
        /// </summary>
        public bool TryActivateModalOverlay()
        {
            PurgeDeadContexts();
            OverlayEntry? overlay = FindShowingModalOverlay();
            if (overlay == null)
            {
                return false;
            }

            ScreenDescriptor descriptor = overlay.Descriptor;
            if (ReflectionAccess.InvokeParameterlessMethod(overlay.ViewModel, descriptor.OverlayActivateMethod, _log))
            {
                _log.Info($"Modal overlay '{descriptor.ScreenName}' dismissed via Enter.");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Is a modal overlay (a story notification waiting for its click) showing right now?
        /// While it is, it has the keyboard (round 158), as in the game: the notice's layer takes
        /// the focus, no other layer is given a key, and the state behind it stands still but for
        /// one notice (GauntletSceneNotification.OnTick, ScreenManager.EarlyUpdate and
        /// GameStateManager.OnTick, read from the game's code, v1.5.7). It is no screen, so what
        /// asks who has the keyboard is told of it: <see cref="MapKeysReach"/>,
        /// <see cref="TimeKeysReach"/> and <see cref="HasFocusedNavigation"/>, and the screens'
        /// own key table (NavigationHotkeys), which says why the keys rest.
        /// </summary>
        public bool IsModalOverlayShowing
        {
            get
            {
                PurgeDeadContexts();
                return FindShowingModalOverlay() != null;
            }
        }

        /// <summary>A key was pressed that rests behind a story notice (round 158): the player may have missed that one is up, and Enter is the only way out of it.</summary>
        public void SayAStoryNoticeIsUp() => _screenReader.Announce(ScreenRefusals.AStoryNoticeIsUp, AnnouncementPriority.Interrupt);

        /// <summary>The one that is showing among the overlays as they stand: who asks has cleared the dead ones away.</summary>
        private OverlayEntry? FindShowingModalOverlay()
        {
            foreach (OverlayEntry overlay in _overlays)
            {
                ScreenDescriptor descriptor = overlay.Descriptor;
                if (descriptor.OverlayModalProperty == null || descriptor.OverlayActivateMethod == null)
                {
                    continue;
                }

                if (ReflectionAccess.ReadProperty<bool>(overlay.ViewModel, descriptor.OverlayModalProperty, _log))
                {
                    return overlay;
                }
            }

            return null;
        }

        private void AnnounceOverlay(OverlayEntry overlay, string changedProperty)
        {
            string? text = NewsOf(overlay, out AnnouncementPriority priority);
            if (!string.IsNullOrEmpty(text))
            {
                if (overlay.Descriptor.OverlayQuietOnRepeat
                    && string.Equals(text, overlay.LastSpokenText, StringComparison.Ordinal))
                {
                    _log.Debug($"Overlay '{overlay.Descriptor.ScreenName}' stayed quiet on '{changedProperty}': same text as last time.");
                    return;
                }

                overlay.LastSpokenText = text;
                overlay.SpokeAs = ++_overlayLines;
                if (!overlay.Descriptor.OverlayNotSaidAgain)
                {
                    overlay.Line.Said();
                }

                _screenReader.Announce(text!, priority);
            }
            else
            {
                _log.Debug($"Overlay '{overlay.Descriptor.ScreenName}' stayed silent on '{changedProperty}' (composer returned empty).");
            }
        }

        /// <summary>
        /// What an overlay has to say at a change. It informs without cutting off what is being
        /// said; only a panel with a clock on it cuts in, as it comes up and as it goes.
        /// </summary>
        private string? NewsOf(OverlayEntry overlay, out AnnouncementPriority priority)
        {
            priority = AnnouncementPriority.Normal;
            if (overlay.Panel == null)
            {
                return Compose(overlay, overlay.Descriptor.OverlayComposer);
            }

            bool wasUp = overlay.Panel.IsUp;
            string? news = overlay.Panel.Look(LinesOf(overlay), lastWordsMayBeUnheard: overlay.Line.IsOpen);
            if (overlay.Panel.IsUp == wasUp)
            {
                return news;
            }

            if (overlay.Descriptor.OverlayLinesCutIn)
            {
                priority = AnnouncementPriority.Interrupt;
            }

            return wasUp ? Compose(overlay, overlay.Descriptor.OverlayLinesGone) : news;
        }

        /// <summary>How many lines the overlays have spoken on their own so far.</summary>
        private int _overlayLines;

        private string? Compose(OverlayEntry overlay, Func<object, LogService, string?>? composer) =>
            composer == null
                ? null
                : ReflectionAccess.Guard<string?>(_log, "overlay composition", null, () => composer(overlay.ViewModel, _log));

        private IReadOnlyList<PanelLine>? LinesOf(OverlayEntry overlay) =>
            ReflectionAccess.Guard<IReadOnlyList<PanelLine>?>(
                _log, "overlay lines", null, () => overlay.Descriptor.OverlayLines!(overlay.ViewModel, _log));

        private string? WholeOf(OverlayEntry overlay) => overlay.Panel == null
            ? Compose(overlay, overlay.Descriptor.OverlayReview ?? overlay.Descriptor.OverlayComposer)
            : PanelLinesWatch.Whole(LinesOf(overlay));

        /// <summary>
        /// What a held key cut off, read anew: the last line of an overlay with a composer, every
        /// line that came meanwhile of a panel, and of one that is gone what there is to say of that.
        /// </summary>
        private string? UnheardOf(OverlayEntry overlay)
        {
            if (overlay.Panel == null)
            {
                return Compose(overlay, overlay.Descriptor.OverlayComposer);
            }

            return overlay.Panel.IsUp
                ? overlay.Panel.Unheard(LinesOf(overlay))
                : Compose(overlay, overlay.Descriptor.OverlayLinesGone);
        }

        /// <summary>
        /// The frame's upkeep for overlays, with or without a screen up (the key table calls
        /// it every frame): an overlay that speaks once a frame
        /// (ScreenDescriptor.SpeaksOncePerFrame, OverlayLines) is composed now if one of
        /// its declared properties changed, whatever their number.
        /// </summary>
        public void SpeakOverlaysThatChanged()
        {
            // Every frame, and nearly always with nothing to do: no liveness probe before
            // something has changed.
            bool anyChanged = false;
            for (int i = 0; i < _overlays.Count; i++)
            {
                if (_overlays[i].ChangedSinceComposed != null)
                {
                    anyChanged = true;
                    break;
                }
            }

            if (!anyChanged)
            {
                return;
            }

            PurgeDeadContexts();
            foreach (OverlayEntry overlay in _overlays.ToArray())
            {
                string? changed = overlay.ChangedSinceComposed;
                if (changed != null)
                {
                    overlay.ChangedSinceComposed = null;
                    AnnounceOverlay(overlay, changed);
                }
            }
        }

        /// <summary>
        /// What an overlay said by itself while a key was held was cut off by the screen reader
        /// (RepeatingKey). It is said once more when that key is up, read anew. Called every
        /// frame, after the keys.
        /// </summary>
        /// <param name="heldFor">How long the key that repeats has been down, in seconds; null while none is.</param>
        public void SayAgainWhatAKeyCutOff(float? heldFor)
        {
            List<OverlayEntry>? cutOff = null;
            foreach (OverlayEntry overlay in _overlays)
            {
                if (overlay.Line.IsDueAgain(heldFor))
                {
                    (cutOff ??= new List<OverlayEntry>()).Add(overlay);
                }
            }

            if (cutOff == null)
            {
                return;
            }

            PurgeDeadContexts();
            string text = InOneLine(cutOff.Where(_overlays.Contains).Select(UnheardOf));
            if (text.Length > 0)
            {
                _screenReader.Announce(text, AnnouncementPriority.Again);
            }
        }

        /// <summary>What several overlays say at once. One line for all, as a second would cut off the first.</summary>
        private static string InOneLine(IEnumerable<string?> texts) =>
            Sentences.Join(texts.Where(text => !string.IsNullOrEmpty(text)).Select(text => text!).ToList());

        /// <summary>
        /// On-demand review of every live overlay's full state (objectives, hints) — bound
        /// to a hotkey. The one that spoke last comes first: it is what the key is mostly
        /// pressed for. Speaks "No objectives." when nothing composes, so the key always
        /// gives feedback.
        /// </summary>
        public void AnnounceOverlays()
        {
            PurgeDeadContexts();
            string text = InOneLine(_overlays.OrderByDescending(overlay => overlay.SpokeAs).Select(WholeOf));
            _screenReader.Announce(text.Length > 0 ? text : "No objectives.", AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// The live ViewModel behind a named companion, or null when none is registered
        /// or its layer has finalized — for game-side readers that need a movie-bound
        /// VM the mod never navigates (the mission name markers behind quest targets).
        /// </summary>
        public object? TryGetCompanionViewModel(string companionName)
        {
            PurgeDeadContexts();
            return _companions.TryGetValue(companionName, out CompanionEntry companion)
                ? companion.ViewModel
                : null;
        }
    }
}
