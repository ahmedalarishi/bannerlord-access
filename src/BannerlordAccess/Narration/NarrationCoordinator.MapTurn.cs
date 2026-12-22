using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The turn from a screen to the map's own keys, and back (round 158, the owner's word), for
    /// every screen that declares one (<see cref="MapTurn"/>): a menu that waits. The screen stays
    /// as it is. While the player is turned its own keys rest and the map's act, as under a wait
    /// with nothing to choose (<see cref="MapKeysReach.TurnedTo"/>). Nothing of it is kept on
    /// trust: whether the turn still holds is judged at every question.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>What the player turned from.</summary>
        private sealed class Turned
        {
            public Turned(NarrationContext screen, string? shows, NarrationContext from)
            {
                Screen = screen;
                Shows = shows;
                From = from;
            }

            /// <summary>The screen over the map. It has the focus meanwhile, so nothing of a panel beside it is in reach, and what the screen says by itself is heard.</summary>
            public NarrationContext Screen { get; }

            /// <summary>What it showed then, by the game's name for it (MapTurn.Shows).</summary>
            public string? Shows { get; }

            /// <summary>What had the keys, and gets them back: the screen, or a panel beside it.</summary>
            public NarrationContext From { get; }
        }

        /// <summary>
        /// The game writes a menu's text a frame after the menu itself (GameMenuVM.Refresh and
        /// OnFrameTick, read from the game's code, v1.5.7). Until then the old text would be said
        /// for the new menu.
        /// </summary>
        private const int UpkeepsUntilAMenusTextStands = 3;

        private Turned? _turned;

        /// <summary>The count of the player's gestures as a turn was last offered, or was on; none yet before the first.</summary>
        private int? _turnAtGesture;

        /// <summary>A screen that a turn ended in with no key of the player's: it says its name in so many upkeeps, unless they press a key first, by the count of their gestures.</summary>
        private (NarrationContext Screen, int Upkeeps, int Gesture)? _backAt;

        /// <summary>
        /// Whether the player is turned to the map now. The turn ends by itself, with a line in
        /// the log, once its screen went or is covered, shows something else, or offers no turn
        /// any more. The player may not have taken that in yet, and Space is a time key on the
        /// map: so the cursor goes to the screen's text, where that Space chooses nothing.
        /// </summary>
        public bool IsTurnedToTheMap
        {
            get
            {
                if (_turned == null)
                {
                    return false;
                }

                PurgeDeadContexts();
                NarrationContext screen = _turned.Screen;
                string? why = WhyTheTurnIsOver(_turned);
                if (why == null)
                {
                    return true;
                }

                EndTheTurn(why);
                screen.Navigator?.MoveToHeader();
                if (ReferenceEquals(ScreenInCharge(), screen))
                {
                    _backAt = (screen, UpkeepsUntilAMenusTextStands, _gestures);
                }

                return false;
            }
        }

        /// <summary>
        /// Whether the key for the turn is asked for now: where a turn is offered or on, and for
        /// a moment longer. The wait ends on the game's schedule, and a press that was meant for
        /// the turn can come just after it: the game's own Tab would leave the menu that has come
        /// up. So the key stays the mod's there until the player's next one.
        /// </summary>
        public bool TakesTheMapTurn => _turnAtGesture == _gestures && ScreenInCharge()?.Descriptor.MapTurn != null;

        /// <summary>
        /// The key for the turn was pressed: to the map, or back to what the player was on. Where
        /// the turn was offered until just now, the screen that has come up is read, whose words
        /// this press may have cut off.
        /// </summary>
        public void TurnToTheMapOrBack()
        {
            if (IsTurnedToTheMap)
            {
                TurnBack(_turned!);
                return;
            }

            NarrationContext? screen = ScreenToTurnFrom();
            NarrationContext? front = AvailableTop();
            if (screen == null || front == null)
            {
                if (ScreenInCharge() is { } inCharge)
                {
                    ReadTheScreensText(inCharge);
                }

                return;
            }

            _turned = new Turned(screen, WhatItShows(screen), front);
            FocusOn(screen);
            _log.Info($"The map's keys are on: the player turned from '{screen.Descriptor.ScreenName}' ({_turned.Shows}).");
            _screenReader.Announce(screen.Descriptor.MapTurn!.OnTheMap, AnnouncementPriority.Interrupt);
        }

        /// <summary>Back to the row the player was on, and where that is gone or they were on none, to the name of what they were in. The panel they turned from can be gone too.</summary>
        private void TurnBack(Turned turned)
        {
            NarrationContext back = _contexts.Contains(turned.From) && StandsBesideTheScreen(turned.From) ? turned.From : turned.Screen;
            EndTheTurn("the player turned back");
            FocusOn(back);
            _gestures++; // as for every key of theirs
            if (ReflectionAccess.Guard(_log, "row under the cursor", -1, () => back.Navigator?.VisiblePosition ?? -1) >= 0)
            {
                AnnounceMoveResult(back, navigator => navigator.ReadCurrent());
                return;
            }

            back.Navigator?.MoveToHeader();
            _screenReader.Announce(Sentences.Finish(RestoredName(back) ?? back.Descriptor.ScreenName), AnnouncementPriority.Interrupt);
        }

        /// <summary>A key of the screen's own, which rests while the player is turned to the map: they may have forgotten where they are.</summary>
        public void SayTheScreenRests()
        {
            if (IsTurnedToTheMap)
            {
                _screenReader.Announce(_turned!.Screen.Descriptor.MapTurn!.AtRest, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>The upkeep's part: whether a turn is offered in this frame, and the name of a screen that one ended in.</summary>
        private void LookAtTheTurn()
        {
            if (IsTurnedToTheMap || ScreenToTurnFrom() != null)
            {
                _turnAtGesture = _gestures;
            }

            if (_backAt is not { } back)
            {
                return;
            }

            if (!ReferenceEquals(ScreenInCharge(), back.Screen) || _gestures != back.Gesture)
            {
                _backAt = null; // what came over it said itself, or a key of the player's was answered
            }
            else if (back.Upkeeps > 1)
            {
                _backAt = (back.Screen, back.Upkeeps - 1, back.Gesture);
            }
            else
            {
                _backAt = null;
                string? name = RestoredName(back.Screen);
                if (name != null)
                {
                    _screenReader.Announce(name, AnnouncementPriority.High);
                }
            }
        }

        /// <summary>The screen in front says its new words now. Where they are what ends a turn, nothing more has to be said of that.</summary>
        private void TheScreenSaysItself()
        {
            if (!IsTurnedToTheMap)
            {
                _backAt = null;
            }
        }

        private void EndTheTurn(string why)
        {
            _turned = null;
            _log.Info($"The map's keys are off: {why}.");
        }

        private string? WhyTheTurnIsOver(Turned turned)
        {
            NarrationContext screen = turned.Screen;
            string name = screen.Descriptor.ScreenName;
            if (!_contexts.Contains(screen))
            {
                return $"'{name}' closed";
            }

            if (!ReferenceEquals(ScreenInCharge(), screen))
            {
                return $"'{name}' is not in front any more";
            }

            string? shows = WhatItShows(screen);
            return shows != turned.Shows ? $"'{name}' shows {shows} now" : WhyNoTurnFrom(screen);
        }

        /// <summary>The screen that the player can turn from now; null where none offers it.</summary>
        private NarrationContext? ScreenToTurnFrom()
        {
            NarrationContext? screen = ScreenInCharge();
            NarrationContext? front = PeekAvailableTop();
            return screen?.Descriptor.MapTurn != null && front != null && IsSideBySide(front) && WhyNoTurnFrom(screen) == null ? screen : null;
        }

        /// <summary>Why the player cannot turn from a screen that declares it, as it is now; null where they can.</summary>
        private string? WhyNoTurnFrom(NarrationContext screen) => ReflectionAccess.Guard<string?>(
            _log, "turn to the map", "it cannot be read", () => screen.Descriptor.MapTurn!.WhyNot(screen.ViewModel, _log));

        private string? WhatItShows(NarrationContext screen) => ReflectionAccess.Guard<string?>(
            _log, "what the screen over the map shows", null, () => screen.Descriptor.MapTurn!.Shows(screen.ViewModel, _log));
    }
}
