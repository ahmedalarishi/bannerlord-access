using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The turn from a screen to the map's own keys, and back (round 158, the owner's word), for
    /// every screen that declares one (<see cref="MapTurn"/>): the menus over the map, also one
    /// that does not wait (round 159, the owner's answer to Q101). The screen stays as it is.
    /// While the player is turned its own keys rest and the map's act, as under a wait with
    /// nothing to choose (<see cref="MapKeysReach.TurnedTo"/>). Nothing of it is kept on trust:
    /// whether the turn still holds is judged at every question.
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

        /// <summary>
        /// The screen with a turn that was in charge as the mod looked last: what it showed, the
        /// count of the player's gestures then, and whether it had come there by itself
        /// (<see cref="CameByItself"/>). None where no such screen was in charge.
        /// </summary>
        private (NarrationContext Screen, string? Shows, int Gesture, bool CameByItself)? _seen;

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
                    _seen = (screen, WhatItShows(screen), _gestures, true);
                }

                return false;
            }
        }

        /// <summary>
        /// Whether the key for the turn is asked for now, which is its claim: on every screen that
        /// declares a turn, and on the panels beside it, also while it offers none. The game's own
        /// Tab takes no notice of Shift and leaves a menu, and one menu follows another: the
        /// question behind a siege's "Leave" has a way out of its own, which ends the siege
        /// (SiegeEventCampaignBehavior, read from the game's code, v1.5.7). So the key that a
        /// player knows from the camp leaves no menu.
        /// </summary>
        public bool TakesTheMapTurn => ScreenWithATurn() != null;

        /// <summary>The screen in charge where it declares a turn, whether or not it offers one now; null for any other and for none.</summary>
        private NarrationContext? ScreenWithATurn() => ScreenInCharge() is { } screen && screen.Descriptor.MapTurn != null ? screen : null;

        /// <summary>
        /// The key for the turn was pressed: to the map, or back to what the player was on. The
        /// game changes a menu on its own schedule too, and a press can come right behind that. On
        /// the map it was meant for the way back, and in the menu it has cut off the new words: so
        /// what came by itself is read first, and the next press turns. Where the screen offers no
        /// turn the key says why.
        /// </summary>
        public void TurnToTheMapOrBack()
        {
            if (IsTurnedToTheMap)
            {
                TurnBack(_turned!);
                return;
            }

            if (ScreenWithATurn() is not { } screen)
            {
                return;
            }

            string? shows = WhatItShows(screen);
            bool cameByItself = CameByItself(screen, shows); // asked before this press counts as a gesture
            NarrationContext? front = AvailableTop();
            _seen = (screen, shows, _gestures, false); // this key puts no menu there: what comes behind it comes by itself
            if (cameByItself)
            {
                _log.Info($"The key for the map read '{screen.Descriptor.ScreenName}' ({shows}): the game had put the player there with no key of theirs.");
                ReadTheScreensText(screen);
            }
            else if (front != null && IsSideBySide(front) && WhyNoTurnFrom(screen) == null)
            {
                TurnToTheMap(screen, shows, front);
            }
            else
            {
                SayWhyNothingTurns(screen);
            }
        }

        private void TurnToTheMap(NarrationContext screen, string? shows, NarrationContext from)
        {
            _turned = new Turned(screen, shows, from);
            FocusOn(screen);
            _log.Info($"The map's keys are on: the player turned from '{screen.Descriptor.ScreenName}' ({shows}).");
            _screenReader.Announce(screen.Descriptor.MapTurn!.OnTheMap(RunsTheGamesTime(screen)), AnnouncementPriority.Interrupt);
        }

        private void SayWhyNothingTurns(NarrationContext screen)
        {
            string? why = ReflectionAccess.Guard<string?>(
                _log, "no turn to the map", null, () => screen.Descriptor.MapTurn!.NoTurn(screen.ViewModel, _log));
            _screenReader.Announce(why ?? ListNavigator.NoActionHere, AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Whether what the screen shows now came by itself, or a turn ended in it, and the player
        /// has pressed no key since: they may not have taken it in. What they choose is there in the
        /// frame of their key, and that key counts by then. A screen that has just come up, or that
        /// something else was over, is none of these: its opening said where they are, or its name.
        /// </summary>
        private bool CameByItself(NarrationContext screen, string? shows) =>
            _seen is { } seen && ReferenceEquals(seen.Screen, screen) && seen.Gesture == _gestures && (seen.CameByItself || seen.Shows != shows);

        /// <summary>Back to the row the player was on, and where that is gone or they were on none, to the name of what they were in. The panel they turned from can be gone too.</summary>
        private void TurnBack(Turned turned)
        {
            NarrationContext back = _contexts.Contains(turned.From) && StandsBesideTheScreen(turned.From) ? turned.From : turned.Screen;
            EndTheTurn("the player turned back");
            FocusOn(back);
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

        /// <summary>The upkeep's part: what stands there in this frame, and the name of a screen that a turn ended in.</summary>
        private void LookAtTheTurn()
        {
            _ = IsTurnedToTheMap; // a turn that is over ends here at the latest
            if (ScreenWithATurn() is { } screen)
            {
                string? shows = WhatItShows(screen);
                _seen = (screen, shows, _gestures, CameByItself(screen, shows));
            }
            else
            {
                _seen = null;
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

        /// <summary>Why the player cannot turn from a screen that declares it, as it is now; null where they can.</summary>
        private string? WhyNoTurnFrom(NarrationContext screen) => ReflectionAccess.Guard<string?>(
            _log, "turn to the map", "it cannot be read", () => screen.Descriptor.MapTurn!.WhyNot(screen.ViewModel, _log));

        private string? WhatItShows(NarrationContext screen) => ReflectionAccess.Guard<string?>(
            _log, "what the screen over the map shows", null, () => screen.Descriptor.MapTurn!.Shows(screen.ViewModel, _log));
    }
}
