using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Story notices: an overlay that has the keyboard for as long as it is up. Enter closes it, and one with buttons is answered with them first (round 159, StoryNoticeButtons).
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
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

        /// <summary>
        /// Why a key does nothing while a story notice is up, with what takes the player on from
        /// it, or null while none is: the player may have missed that one is up (round 158), and
        /// one with buttons waits for them (round 159).
        /// </summary>
        public string? StoryNoticeRefusal
        {
            get
            {
                PurgeDeadContexts();
                OverlayEntry? notice = FindShowingModalOverlay();
                return notice == null ? null : ScreenRefusals.AStoryNoticeIsUp(notice.Buttons?.WayOn ?? StoryNoticeWords.EnterClosesIt);
            }
        }

        /// <summary>A key was pressed that rests behind a story notice.</summary>
        public void SayAStoryNoticeIsUp()
        {
            if (StoryNoticeRefusal is { } refusal)
            {
                _screenReader.Announce(refusal, AnnouncementPriority.Interrupt);
            }
        }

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

        /// <summary>
        /// A notice came up or went: its buttons begin anew, with the cursor above them and none
        /// pressed. The game has one view model for all of its notices, so these also tell one
        /// notice from the next.
        /// </summary>
        private void BeginWithItsButtons(OverlayEntry overlay)
        {
            ScreenDescriptor descriptor = overlay.Descriptor;
            overlay.Buttons = descriptor.OverlayQuestion == null || descriptor.OverlayModalProperty == null
                ? null
                : new StoryNoticeButtons(overlay.ViewModel, descriptor.OverlayModalProperty, descriptor.OverlayQuestion, overlay.MovieButtons, _log);
        }

        // ---- the keys that go to a button or read ----

        public void NextButton() => ReadOnTheNotice(buttons => buttons.Next());

        public void PreviousButton() => ReadOnTheNotice(buttons => buttons.Previous());

        public void LastButton() => ReadOnTheNotice(buttons => buttons.Last());

        public void ReadTheNotice() => ReadOnTheNotice(buttons => buttons.ReadTheNotice());

        public void ReadTheButtonsDetails() => ReadOnTheNotice(buttons => buttons.Details());

        /// <summary>What a key reads on a notice that waits for a button. Where there is nothing for it to read, it rests like the others and says so.</summary>
        private void ReadOnTheNotice(Func<StoryNoticeButtons, string?> read)
        {
            StoryNoticeButtons? buttons = ButtonsThatWait();
            string? text = buttons == null
                ? null
                : ReflectionAccess.Guard<string?>(_log, "a story notice's buttons", null, () => read(buttons));
            if (text == null)
            {
                SayAStoryNoticeIsUp();
            }
            else
            {
                _screenReader.Announce(text, AnnouncementPriority.Interrupt);
            }
        }

        private StoryNoticeButtons? ButtonsThatWait()
        {
            PurgeDeadContexts();
            StoryNoticeButtons? buttons = FindShowingModalOverlay()?.Buttons;
            return buttons?.AreWaiting == true ? buttons : null;
        }

        // ---- the keys that press ----
        // They act as they come up, as Enter does everywhere (round 96): the screens behind read
        // these keys' release, the conversation Space for its continue and most screens Escape for
        // their way out. A notice that was gone by then would leave that release to them.

        /// <summary>What Space does as it comes up on the notice it went down on; null while that is nothing to the mod.</summary>
        private Func<bool>? _spaceUpOnANotice;

        /// <summary>The same for Escape.</summary>
        private Func<bool>? _escapeUpOnANotice;

        public void NoteSpaceOnANotice()
        {
            StoryNoticeButtons? buttons = ButtonsThatWait();
            _spaceUpOnANotice = buttons == null ? null : PressOf(buttons, buttons.UnderTheCursor);
            if (buttons == null)
            {
                SayAStoryNoticeIsUp();
            }
        }

        /// <summary>Escape presses the button that calls the notice off. On any other notice it does nothing, as in the game.</summary>
        public void NoteEscapeOnANotice()
        {
            StoryNoticeButtons? buttons = ButtonsThatWait();
            _escapeUpOnANotice = buttons?.OfEscape is { } button ? PressOf(buttons, button) : null;
        }

        /// <summary>True where the release was something to a notice.</summary>
        public bool NoteSpaceReleasedOnANotice() => ComeUp(ref _spaceUpOnANotice);

        /// <summary>True where the release was something to a notice.</summary>
        public bool NoteEscapeReleasedOnANotice() => ComeUp(ref _escapeUpOnANotice);

        private static bool ComeUp(ref Func<bool>? up)
        {
            Func<bool>? act = up;
            up = null;
            return act?.Invoke() == true;
        }

        /// <summary>What Enter does as it comes up on the notice that is up as it goes down: it presses a button, or closes the notice where none waits.</summary>
        private Func<bool> EnterOnTheNotice()
        {
            StoryNoticeButtons? buttons = ButtonsThatWait();
            if (buttons != null)
            {
                return PressOf(buttons, buttons.OfEnter);
            }

            StoryNoticeButtons? asTheyAre = FindShowingModalOverlay()?.Buttons;
            return () => StillUpWith(asTheyAre) is { } notice && Close(notice);
        }

        /// <summary>A press of the button, or where none is chosen the line that says so, for when the key comes up on the same notice.</summary>
        private Func<bool> PressOf(StoryNoticeButtons buttons, StoryNoticeQuestion.Button? button) => () =>
        {
            if (StillUpWith(buttons) is not { } notice || !buttons.AreWaiting)
            {
                return false;
            }

            if (button == null)
            {
                _screenReader.Announce(buttons.NoneChosen, AnnouncementPriority.Interrupt);
            }
            else
            {
                Press(notice, buttons, button);
            }

            return true;
        };

        /// <summary>The notice that is up, where it is the one with these buttons; null where it is gone, or another one has come.</summary>
        private OverlayEntry? StillUpWith(StoryNoticeButtons? buttons)
        {
            PurgeDeadContexts();
            OverlayEntry? notice = FindShowingModalOverlay();
            return ReferenceEquals(notice?.Buttons, buttons) ? notice : null;
        }

        /// <summary>Presses the button. A notice that stays up then has something new to say, and where the button closed it the screen behind is back.</summary>
        private void Press(OverlayEntry notice, StoryNoticeButtons buttons, StoryNoticeQuestion.Button button)
        {
            NarrationContext? behind = Top;
            bool pressed = buttons.TryPress(button, out string refusal);
            if (pressed)
            {
                PlayPressSound(null);
            }
            else
            {
                _screenReader.Announce(refusal, AnnouncementPriority.Interrupt);
            }

            if (StillUpWith(buttons) == null)
            {
                SayWhatIsBehind(behind);
            }
            else if (pressed && LineOf(notice, notice.Descriptor.OverlayComposer) is { } text)
            {
                SayOf(notice, text, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>Closes the notice. What it asked is settled where it had buttons, and the player hears where they are then.</summary>
        private bool Close(OverlayEntry notice)
        {
            NarrationContext? behind = Top;
            StoryNoticeButtons? buttons = notice.Buttons;
            bool hadButtons = buttons?.HasAny == true; // asked now: its flags go with it
            bool closed = ReflectionAccess.InvokeParameterlessMethod(notice.ViewModel, notice.Descriptor.OverlayActivateMethod, _log);
            if (closed)
            {
                _log.Info($"Modal overlay '{notice.Descriptor.ScreenName}' dismissed via Enter.");
            }

            if (hadButtons && StillUpWith(buttons) == null)
            {
                SayWhatIsBehind(behind);
            }

            return closed;
        }

        /// <summary>
        /// The screen behind a notice that was answered has the keys again, and says its name. One
        /// that came up with the answer says its own. A player who had turned to the map is still
        /// there, and over the open map there is nothing to name.
        /// </summary>
        private void SayWhatIsBehind(NarrationContext? behind)
        {
            if (behind != null && ReferenceEquals(Top, behind) && behind.IsAvailable() && !IsTurnedToTheMap)
            {
                SayTheWayBackTo(behind);
            }
        }
    }
}
