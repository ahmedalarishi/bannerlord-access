using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Activation: Enter, Space, digit answers, the suppression flags screens set, and the embedded popups an activation or a routed change can open.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// What Enter does when it comes up, on what it went down on; true when there was
        /// something to act on. Null while that release is nothing to the mod.
        /// </summary>
        private Func<bool>? _enterUp;

        /// <summary>
        /// The screen on which Enter last went down, and whether the press is the mod's there.
        /// It is kept until the next press: the game and the mod both act as the key comes up,
        /// and which of them does so first cannot be known (round 158).
        /// </summary>
        private (NarrationContext Screen, bool IsTheMods)? _enterDown;

        /// <summary>Whether Enter is left to the game here: the screen says so, and the row it is for has none of its own.</summary>
        private bool EnterBelongsToTheGame(NarrationContext context, bool mainRow = false) =>
            LeavesEnterToTheGame(context.Descriptor)
            && (IsGridActive(context) || context.Navigator?.EnterAt(RowOfEnter(context, context.Navigator, mainRow)) == null);

        /// <summary>
        /// Whether the screen leaves Enter to the game. One that takes the keys of every screen from
        /// the game as well leaves it only while no key can be kept from it: one press would press
        /// the row and close the screen (round 162).
        /// </summary>
        private bool LeavesEnterToTheGame(ScreenDescriptor screen) =>
            screen.TabbedOptions != null
            || (screen.SuppressEnterActivation && !(screen.TakesScreenKeys && _keepsKeysFromTheGame?.Invoke() == true));

        /// <summary>The row that Enter is for: the screen's main row, where the press or the screen asks for it and there is one, else the row in focus.</summary>
        private static int RowOfEnter(NarrationContext context, ListNavigator navigator, bool mainRow) =>
            (mainRow || context.Descriptor.EnterPressesMainRow ? navigator.FindMainRow() : null) ?? navigator.CurrentIndex;

        /// <summary>
        /// Whether the mod's Enter stands in the place of the game's on this screen: the mod
        /// narrates it and acts on its rows itself, or on the one row that the press went down
        /// on (round 158). Asked by the patches that keep the smithy's own Enter from forging
        /// and a barter's from proposing (Hooks/HarmonyPatches/ModsEnter.cs). A popup over the
        /// screen changes nothing.
        /// </summary>
        public bool TakesEnterFrom(object viewModel)
        {
            NarrationContext? context = _contexts.Find(c => ReferenceEquals(c.ViewModel, viewModel));
            if (context == null)
            {
                return false;
            }

            return _enterDown is { } down && ReferenceEquals(down.Screen, context) ? down.IsTheMods : !EnterBelongsToTheGame(context);
        }

        /// <summary>
        /// Enter went down (round 96). The mod's own Enter acts when the key comes up, on
        /// what it went down on: this remembers what that is, down to the row or the
        /// board's square (round 122). Where Enter is the game's, the press only arms what
        /// the game's own Enter will mean (a popup's close words), as before, and the
        /// release is nothing to the mod. With Shift the press is for the screen's main row
        /// (round 122, the user's wish: an instant forge).
        /// </summary>
        public void NoteEnterPressed(bool shift = false)
        {
            ForgetEnter();
            if (IsModalOverlayShowing)
            {
                _enterUp = EnterOnTheNotice();
                return;
            }

            PurgeDeadContexts();
            _gestures++;
            NarrationContext? context = FindAvailableTop();
            if (context == null)
            {
                return;
            }

            bool isTheGames = EnterBelongsToTheGame(context, shift);
            _enterDown = (context, !isTheGames);
            if (isTheGames)
            {
                Activate(shift);
                return;
            }

            Func<bool> enter = EnterAction(context, shift);
            _enterUp = () =>
            {
                PurgeDeadContexts();
                return ReferenceEquals(AvailableTop(), context) && enter();
            };
        }

        /// <summary>
        /// Enter came up: the mod's Enter action, when what the key went down on is still
        /// there. A screen that came on top or was uncovered in between does not take the
        /// key as its own (an Enter that closed a screen through the game must not activate
        /// the one underneath), and no row takes it for another. True when the release was
        /// the mod's to act on.
        /// </summary>
        public bool NoteEnterReleased()
        {
            Func<bool>? enterUp = _enterUp;
            _enterUp = null;
            if (enterUp == null)
            {
                return false;
            }

            if (!enterUp())
            {
                _log.Debug("What Enter went down on is gone or covered; nothing activated.");
                return false;
            }

            return true;
        }

        /// <summary>
        /// The Enter that went down is nobody's any more (round 149). A screen with a key table
        /// of its own has come up over what it was for, and takes its release.
        /// </summary>
        public void ForgetEnter()
        {
            _enterUp = null;
            _enterDown = null;
        }

        /// <summary>
        /// The Enter action itself, on the screen that owns the keys now. On tabbed options
        /// hosts this does nothing: the screen's own tick already maps Enter to
        /// save-and-close and Escape to discard-and-close, and double-acting would toggle
        /// an item in the same instant the screen closes. A row with an Enter of its own has
        /// it there too (ListSource.EnterAt). The key table reaches it through
        /// <see cref="NoteEnterPressed"/> and <see cref="NoteEnterReleased"/>.
        /// </summary>
        /// <param name="mainRow">
        /// Press the screen's main row (RowMarks.MainAction) and not the row under the
        /// cursor; a screen without one takes the press as a plain Enter.
        /// </param>
        public void Activate(bool mainRow = false)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (EnterBelongsToTheGame(context, mainRow))
            {
                // Enter is the game's here, and does nothing while the button it presses is
                // grey: the mod says why (round 147, the owner's choice).
                string? refusal = ReflectionAccess.Guard<string?>(
                    _log, "why Enter does nothing", null,
                    () => context.Descriptor.DoneButton?.Refusal(context.ViewModel, _log));
                if (refusal != null)
                {
                    _screenReader.Announce(refusal, AnnouncementPriority.Interrupt);
                    return;
                }

                // A popup that says what its close means arms that now: the game acts on the
                // key's release, and the close speaks it.
                if (context.Descriptor.PopupConfirmedAnnouncement != null)
                {
                    TheGameActsNow(cutsOff: false);
                    context.PendingClose = PopupClose.Confirmed;
                }

                return;
            }

            EnterAction(context, mainRow)();
        }

        /// <summary>
        /// What Enter does on this screen as it stands now, to be run at once or when the key
        /// comes up: the board's, else the row's, else the screen's own. A row does what Space
        /// does, or what it has for Enter alone. False when what it was for is no longer there.
        /// </summary>
        private Func<bool> EnterAction(NarrationContext context, bool mainRow)
        {
            if (IsGridActive(context))
            {
                Func<string> enter = context.Grid!.RememberEnter();
                return () => TryGridGesture(context, _ => enter());
            }

            ListNavigator? navigator = context.Navigator;
            if (navigator == null)
            {
                return () =>
                {
                    ActivateScreen(context);
                    return true;
                };
            }

            int index = RowOfEnter(context, navigator, mainRow);
            bool hasItsOwn = navigator.EnterAt(index) != null;
            Func<int> row = navigator.Remember(index);
            return () =>
            {
                if (IsGridActive(context) || !ReferenceEquals(context.Navigator, navigator) || (index >= 0 && row() < 0))
                {
                    return false;
                }

                if (hasItsOwn)
                {
                    return RunOwnEnter(context, navigator, row());
                }

                ActivateItemOn(context, row);
                return true;
            };
        }

        /// <summary>The Enter that a row has for itself (ListSource.EnterAt): it sounds as a press does, and says what came of it. What it opened speaks for itself.</summary>
        private bool RunOwnEnter(NarrationContext context, ListNavigator navigator, int row)
        {
            Func<string?>? enter = navigator.EnterAt(row);
            if (enter == null)
            {
                return false;
            }

            _log.Debug($"Enter on '{context.Descriptor.ScreenName}' row: {navigator.Read(row)}");
            string? sound = navigator.SoundAt(row);
            TheGameActsNow();
            string? outcome = ReflectionAccess.Guard<string?>(_log, "a row's own Enter", null, enter);
            PlayPressSound(sound);
            if (!string.IsNullOrWhiteSpace(outcome))
            {
                _screenReader.Announce(outcome!, BehindTheGame);
            }

            return true;
        }

        private void ActivateScreen(NarrationContext context)
        {
            if (context.Descriptor.ActivateMethod == null)
            {
                return;
            }

            bool invoked = ReflectionAccess.InvokeParameterlessMethod(
                context.ViewModel, context.Descriptor.ActivateMethod, _log);
            if (invoked)
            {
                _playActivationSound?.Invoke();
            }

            if (invoked && context.Descriptor.PopContextOnActivate)
            {
                _contexts.Remove(context);
                _focusOffset = 0;
                _log.Info($"Context popped after activation ('{context.Descriptor.ScreenName}', depth {_contexts.Count}).");
                AnnounceRestoredTop();
            }
        }

        /// <summary>
        /// Space: activate the focused list item on any screen — the only activation path on
        /// tabbed screens (where Enter belongs to the game), a secondary one elsewhere.
        /// </summary>
        public void ActivateCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (TryGridGesture(context, grid => grid.Activate()))
            {
                return;
            }

            if (context.Navigator == null)
            {
                return;
            }

            ActivateItemOn(context);
        }

        /// <summary>True while the top screen reserves bare Space for the game (conversations).</summary>
        public bool BareSpaceActivationSuppressed
        {
            get
            {
                PurgeDeadContexts();
                return Top?.Descriptor.SuppressBareSpaceActivation == true;
            }
        }

        /// <summary>
        /// True while the screen that owns the keys reserves bare U for the game (the
        /// deployment screen, where U is the campaign fleet key); Ctrl+Space still works.
        /// </summary>
        public bool BareAlternateActionSuppressed
        {
            get
            {
                PurgeDeadContexts();
                return AvailableTop()?.Descriptor.SuppressBareAlternateAction == true;
            }
        }

        /// <summary>True while the screen that owns the keys moves a whole stack at Ctrl plus Space; its second action is on U alone.</summary>
        public bool CtrlSpaceMovesTheStack
        {
            get
            {
                PurgeDeadContexts();
                return AvailableTop()?.Descriptor.CtrlSpaceMovesTheStack == true;
            }
        }

        /// <summary>
        /// Number key: activate the item at a one-based visible position — how conversation
        /// answers are chosen, since Space and Enter are the game's continue keys there.
        /// Only descriptors that opt in respond.
        /// </summary>
        public void ActivateItemAtPosition(int oneBasedPosition)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || context.Navigator == null
                || !context.Descriptor.DigitItemActivation)
            {
                return;
            }

            if (context.Navigator.TryFocusVisiblePosition(oneBasedPosition - 1))
            {
                ActivateItemOn(context);
            }
        }

        private void ActivateItemOn(NarrationContext context) =>
            ActivateItemOn(context, () => context.Navigator!.CurrentIndex);

        /// <summary>
        /// Activates a row, the cursor's or another; the cursor stays. What was still being read is
        /// cut off before the press, and what came of it waits behind what the game says of it
        /// (<see cref="BehindTheGame"/>), as the smithy's "New Smithing Part Unlocked". Where no row
        /// is pressed nothing is cut off but by the answer: a Space may be meant for what stood
        /// there before, and reach a screen that has just begun to read itself (round 89).
        /// </summary>
        /// <param name="row">Where the row stands, asked again after the press: it may have moved.</param>
        private void ActivateItemOn(NarrationContext context, Func<int> row)
        {
            ListNavigator navigator = context.Navigator!;
            NarrationContext? beneath = context.Opener ?? _contexts.ElementAtOrDefault(_contexts.IndexOf(context) - 1);
            int index = row();
            string? sound = navigator.SoundAt(index);
            ActivationResult result = navigator.Activate(index, () => TheGameActsNow());
            if (!result.Activated && result.NothingToActivate && IsInAWait(context))
            {
                // Round 152, captivity, and round 158, every wait whose own text is in focus: the
                // game's Space runs time there, and the time keys' table says what it did.
                _log.Debug($"Space left to the game's time on '{context.Descriptor.ScreenName}': no row is in focus there.");
                return;
            }

            if (!result.Activated)
            {
                _screenReader.Announce(
                    result.Announcement,
                    result.NothingToActivate ? AnnouncementPriority.Again : AnnouncementPriority.Interrupt);
                return;
            }

            // Field diagnosability for EVERY source (factory, custom, delegate rows): an
            // activation that visibly "does nothing" is attributable from the log alone.
            // Round 69: the delegate-row screens (deployment, barter, kingdom...) had been
            // invisible to the factory-level line this replaces.
            _log.Debug($"Activated '{context.Descriptor.ScreenName}' row: {TextSanitizer.Sanitize(result.Announcement)}");

            // The mouse path plays button audio at the widget layer we bypass;
            // this is the same call the game's views make (experimental).
            PlayPressSound(sound);

            if (TryOpenActivationPopup(context, row()))
            {
                return; // the popup announced itself; it owns the keys now
            }

            if (!ReferenceEquals(Top, context))
            {
                // The activation itself opened a new surface (a movie load, or an auto
                // popup pushed by the change events it raised) — that surface announced
                // itself and owns speech; re-reading the old row would talk over it.
                // A choice that took its own popup away opened nothing (round 122), and nor did
                // one that took its screen (round 160, an offer of marriage): what the row has to
                // say about it is heard over the screen that is back, or on the bare map. The game
                // may have said something of its own with a screen; that is heard first.
                if (result.Speak && ReferenceEquals(Top, beneath))
                {
                    _screenReader.Announce(result.Announcement, context.Opener == null ? AnnouncementPriority.High : BehindTheGame);
                }

                return;
            }

            if (context.Descriptor.ActivateRebuildsList && context.Source != null)
            {
                // Space changed what the list shows (a party's popup opened or closed):
                // the cursor follows, as after a drill.
                string? said = RestartBrowsing(context, row(), result.Speak ? result.Announcement : null);
                if (said != null)
                {
                    _screenReader.Announce(said, BehindTheGame);
                    return;
                }
            }

            if (result.Speak)
            {
                // The row reported its own outcome (a bookmark toggled, a board move
                // committed) — that IS the feedback; the row text would be stale.
                _screenReader.Announce(result.Announcement, BehindTheGame);
                return;
            }

            if (context.Descriptor.AnnounceCurrentAfterActivate)
            {
                // The item changed state in place — speak the new state (selected-item
                // details included), plus any activate-only detail texts and the
                // screen-level result of the action.
                int now = row();
                var parts = new List<string> { ComposeItemAnnouncement(context, now, navigator.Read(now)) };
                AppendItemProperties(parts, context, now, context.Descriptor.ItemActivateAnnounceProperties);
                AppendScreenProperties(parts, context);
                _screenReader.Announce(Sentences.Join(parts), BehindTheGame);
            }

            // Otherwise stay silent on success: the incoming screen announces itself.
        }

        private void AppendScreenProperties(List<string> parts, NarrationContext context)
        {
            foreach (string propertyName in context.Descriptor.ActivateAnnounceScreenProperties)
            {
                string? value = ReflectionAccess.ReadProperty<string>(context.ViewModel, propertyName, _log);
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add(value!);
                }
            }
        }

        /// <summary>
        /// An activation may open an embedded popup (the clan card selection) — one that
        /// never loads a movie of its own. If the declared popup is now visible, push a
        /// synthetic context over it whose liveness IS the popup's visibility: the game
        /// closing it (native Done or Escape) purges the context on the next action.
        /// </summary>
        private bool TryOpenActivationPopup(NarrationContext context, int openerIndex)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            if (descriptor.ActivationPopupProperty == null || descriptor.ActivationPopupDescriptor == null)
            {
                return false;
            }

            return TryPushPopupContext(
                context,
                descriptor.ActivationPopupProperty,
                descriptor.ActivationPopupVisibleProperty,
                descriptor.ActivationPopupDescriptor,
                openerIndex);
        }

        /// <summary>
        /// A popup closed by the game after a key armed what its close means (round 91):
        /// Escape speaks the popup's PopupCanceledAnnouncement; Enter speaks what the row
        /// it was opened from says now (the game's state after the change, read live),
        /// else the popup's PopupConfirmedAnnouncement. A popup with a PopupClosedText says
        /// that, whatever closed it, at the frame's upkeep. Nothing when the screen under it
        /// went away too.
        /// </summary>
        private void AnnouncePopupClose(NarrationContext closed)
        {
            if (OpenerOf(closed) is not NarrationContext opener)
            {
                return;
            }

            if (closed.Descriptor.PopupClosedText != null)
            {
                // The words wait for the game, and the cursor does not: the next Enter may come before them.
                ReflectionAccess.Guard(_log, "popup closed row", true, () =>
                {
                    if (closed.Descriptor.PopupClosedRow != null)
                    {
                        opener.Navigator?.LeaveMainRow(closed.Descriptor.PopupClosedRow);
                    }

                    return true;
                });
                _closedWithWords.Enqueue(closed);
                return;
            }

            if (closed.PendingClose == PopupClose.None)
            {
                return;
            }

            string? text = closed.PendingClose == PopupClose.Canceled
                ? closed.Descriptor.PopupCanceledAnnouncement
                : OpenerOutcome(closed, opener) ?? closed.Descriptor.PopupConfirmedAnnouncement;
            _log.Debug($"Popup '{closed.Descriptor.ScreenName}' closed after {closed.PendingClose}: {text ?? "(nothing to say)"}.");
            if (!string.IsNullOrWhiteSpace(text))
            {
                _screenReader.Announce(text!, BehindTheGame);
            }
        }

        /// <summary>The popups that closed since the last upkeep and have words for what their close left (ScreenDescriptor.PopupClosedText).</summary>
        private readonly Queue<NarrationContext> _closedWithWords = new Queue<NarrationContext>();

        /// <summary>
        /// What the close of a popup left, read when the game has done with it (round 165): it
        /// tells of the popup's flag in the middle of its own close, and the party screen counts
        /// anew only after that. By now the screen has said its name, where a question of the
        /// game's stood over the popup.
        /// </summary>
        private void SayWhatTheClosedLeft()
        {
            while (_closedWithWords.Count > 0)
            {
                NarrationContext closed = _closedWithWords.Dequeue();
                if (OpenerOf(closed) is not NarrationContext opener)
                {
                    continue;
                }

                string? left = ReflectionAccess.Guard<string?>(
                    _log, "popup closed text", null, () => closed.Descriptor.PopupClosedText!(opener.ViewModel, _log));
                if (!string.IsNullOrWhiteSpace(left))
                {
                    _screenReader.Announce(left!, AnnouncementPriority.High);
                }
            }
        }

        /// <summary>
        /// The screen that a popup stood over; null where that went away too: with its layer, or by
        /// the release of its movie, which takes it off the stack while its layer may still stand.
        /// </summary>
        private NarrationContext? OpenerOf(NarrationContext closed) =>
            closed.Opener is NarrationContext opener
                && _contexts.Contains(opener)
                && ReflectionAccess.Guard(_log, "popup opener liveness probe", false, opener.IsAlive)
                ? opener
                : null;

        private string? OpenerOutcome(NarrationContext closed, NarrationContext opener)
        {
            ListSource? source = opener.Source;
            int index = closed.OpenerIndex;
            if (source?.PopupOutcomeAt == null || index < 0)
            {
                return null;
            }

            string? outcome = ReflectionAccess.Guard<string?>(
                _log, "popup outcome", null, () => source.PopupOutcomeAt(index));
            return string.IsNullOrWhiteSpace(outcome) ? null : outcome;
        }

        /// <summary>
        /// Auto popups declared by this context: embedded popups the game opens on its own
        /// (the kingdom election, the gift-fief chooser). Checked at attach and on every
        /// routed host change; a popup that turned visible pushes over the host. One that
        /// waits for its content (PopupOpensOnChangeOf) is looked at on that change only.
        /// </summary>
        private bool CheckAutoPopups(NarrationContext hostContext, string? changedProperty = null)
        {
            var entries = hostContext.Descriptor.AutoPopups;
            if (entries == null)
            {
                return false;
            }

            bool pushedAny = false;
            foreach ((string popupProperty, string visibleProperty, ScreenDescriptor popupDescriptor) in entries)
            {
                string? opensOn = popupDescriptor.PopupOpensOnChangeOf;
                if (opensOn != null && !string.Equals(opensOn, changedProperty, StringComparison.Ordinal))
                {
                    continue;
                }

                if (TryPushPopupContext(hostContext, popupProperty, visibleProperty, popupDescriptor, openerIndex: -1))
                {
                    pushedAny = true;
                }
            }

            return pushedAny;
        }

        private bool TryPushPopupContext(
            NarrationContext context, string popupProperty, string visibleProperty, ScreenDescriptor popupDescriptor,
            int openerIndex)
        {
            object? popup = ReflectionAccess.ReadProperty<object>(context.ViewModel, popupProperty, _log);
            object? flagHolder = popupDescriptor.PopupFlagOnHost ? context.ViewModel : popup;
            if (popup == null || !ReflectionAccess.ReadProperty<bool>(flagHolder, visibleProperty, _log))
            {
                return false;
            }

            foreach (NarrationContext existing in _contexts)
            {
                if (ReferenceEquals(existing.ViewModel, popup))
                {
                    return false; // already open
                }
            }

            if (popupDescriptor.PopupButton != null)
            {
                LeaveTheClickOnItsButton(context, popupDescriptor);
            }

            Func<bool> parentAlive = context.IsAlive;
            bool PopupLive() =>
                ReflectionAccess.Guard(_log, "popup parent liveness probe", false, parentAlive)
                && ReflectionAccess.ReadProperty<bool>(flagHolder, visibleProperty, _log);

            var popupContext = new NarrationContext(popup, popupDescriptor, PopupLive, PopupLive)
            {
                Opener = context,
                OpenerIndex = openerIndex,
                MovieButtons = context.MovieButtons,
                OpenedAtGesture = _gestures,
            };
            ListSource? source;
            if (popupDescriptor.PopupListSource != null)
            {
                source = ReflectionAccess.Guard<ListSource?>(_log, "popup list source", null,
                    () => popupDescriptor.PopupListSource(popup, context.ViewModel, _log));
            }
            else if (popupDescriptor.CustomListSource != null)
            {
                source = ReflectionAccess.Guard<ListSource?>(_log, "popup list source", null,
                    () => popupDescriptor.CustomListSource(popup, _log));
            }
            else
            {
                source = ViewModelListSourceFactory.TryCreate(popup, popupDescriptor, _log);
            }

            popupContext.UseList(source);
            SeedTextEchoState(popupContext);
            _contexts.Add(popupContext);
            _focusOffset = 0;
            _log.Info($"Embedded popup opened: '{popupDescriptor.ScreenName}' ({popup.GetType().Name}).");
            Introduce(popupContext);
            return true;
        }

        /// <summary>
        /// A popup that the game shuts unless the last click was on its own button (round 154,
        /// ScreenDescriptor.PopupButton): as it opens, the screen under it leaves the game's
        /// record of a click on that button, as a real click does. The game reads the record in
        /// the frame's late update, after this.
        /// </summary>
        private void LeaveTheClickOnItsButton(NarrationContext host, ScreenDescriptor popup)
        {
            string button = popup.PopupButton!;
            IMovieButtons? buttons = host.MovieButtons;
            if (buttons == null)
            {
                _log.WarnOnce($"'{popup.ScreenName}' opens on the button '{button}', and '{host.Descriptor.ScreenName}' "
                    + "came without a way to its widgets: the game may shut the popup at once.");
                return;
            }

            ReflectionAccess.Guard(_log, $"the record of a click on '{button}'", false, () => buttons.LeaveClickOn(button));
        }
    }
}
