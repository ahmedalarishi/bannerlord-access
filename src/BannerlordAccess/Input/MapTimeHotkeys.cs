using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The game's own time keys on the campaign map, a table of their own since round 158: the
    /// game acts on them, and the mod says what time does then. The game takes them on the open
    /// map and in every menu that waits (MapScreen.BeforeTick, read from the game's code,
    /// v1.5.7), so they are answered in both.
    ///
    /// On a row of such a menu Space is the row's, by the owner's choice, and the filter in
    /// front of the game's keys keeps it from the game (<see cref="KeyMode.WaitRow"/>). Where
    /// nothing can be kept from the game, the same press stops time or runs it: then that is
    /// said, behind the row's own words, unless the choice led out of the wait.
    ///
    /// On the map that the player turned to from a menu without a wait the game takes none of
    /// them, and the mod says that time stands still (round 159).
    ///
    /// While a menu that waits is up, each press gets a line in the log (<see cref="TimeKeyLine"/>),
    /// also where another screen has the keyboard and nothing is said.
    /// </summary>
    internal sealed class MapTimeHotkeys
    {
        /// <summary>
        /// The frames after which a press that was a row's is looked at again. By then the row has
        /// said its own words, and a choice has led out of the wait where it leads out of it: the
        /// game changes the menu in the frame of the choice, and a talk on the map comes up in it
        /// (MenuContext.InvokeConsequence, GauntletMapConversationView, read from the game's code,
        /// v1.5.7).
        /// </summary>
        internal const int AMoment = 10;

        private readonly MapTravelNavigator _navigator;
        private readonly Func<TimeKeysReach> _reach;
        private readonly KeyReader _keys;
        private readonly IGameLocation _location;
        private readonly IStuckLockSentry _sentry;
        private readonly IWaitMenu _waitMenu;
        private readonly IGameScreens _screens;
        private readonly LogService _log;

        /// <summary>The menu that waits as it stood a frame ago: the game acts on a key before the mod's turn in that frame comes.</summary>
        private WaitMenuState? _menuAFrameAgo;

        /// <summary>The line of the press in the frame before, which lacks only what stands there now.</summary>
        private Func<WaitMenuState?, string>? _lineOfThePress;

        /// <summary>The frames until the answer that is owed; 0 while none is.</summary>
        private int _answerIn;

        /// <summary>Where the press was a row's: the menu as it stood before it. The answer is given only where that one still waits, with its time changed.</summary>
        private WaitMenuState? _rowsMenuBefore;

        internal MapTimeHotkeys(
            MapTravelNavigator navigator, Func<TimeKeysReach> reach, KeyReader keys, IGameLocation location, IStuckLockSentry sentry,
            IWaitMenu waitMenu, IGameScreens screens, LogService log)
        {
            _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            _reach = reach ?? throw new ArgumentNullException(nameof(reach));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _sentry = sentry ?? throw new ArgumentNullException(nameof(sentry));
            _waitMenu = waitMenu ?? throw new ArgumentNullException(nameof(waitMenu));
            _screens = screens ?? throw new ArgumentNullException(nameof(screens));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>
        /// One frame, before the screens' own keys are acted on: a key is for the screen and the
        /// row that were in front as it went down.
        /// </summary>
        public void Tick()
        {
            bool isOnTheMap = _location.IsOnCampaignMap;
            WaitMenuState? menu = isOnTheMap ? _waitMenu.Read() : null;
            if (_lineOfThePress != null)
            {
                _log.Debug(_lineOfThePress(menu));
                _lineOfThePress = null;
            }

            TimeKeysReach reach = isOnTheMap ? _reach() : TimeKeysReach.Nothing;
            if (reach.TheGameTakesThem())
            {
                // The sentry tracks the portrait popup's events, one of the writers of the
                // campaign's time lock, and heals a lock that one of them left behind through
                // the game's own Closed event, the moment a time key finds it.
                _sentry.EnsureSubscribed();
            }

            if (reach == TimeKeysReach.Nothing)
            {
                // Another screen owns the keyboard: Space there is no time key, and an answer
                // that is still owed would be about something the player has left.
                _answerIn = 0;
            }
            else
            {
                Answer(reach, menu);
            }

            if ((reach != TimeKeysReach.Nothing || menu != null) && Pressed() is KeyChord pressed)
            {
                Take(pressed, reach, menu);
            }

            _menuAFrameAgo = menu;
        }

        /// <summary>Which of the game's time keys went down in this frame, on the key the game binds to it now.</summary>
        private KeyChord? Pressed()
        {
            int which = _keys.WhichWentDown(MapActions.Time);
            return which < 0 ? null : _keys.Bindings.Of(MapActions.Time)[which].Chord;
        }

        private void Take(KeyChord pressed, TimeKeysReach reach, WaitMenuState? menu)
        {
            WaitMenuState? before = _menuAFrameAgo ?? menu;
            bool isTheRows = reach == TimeKeysReach.BesideARow && IsTheKeyOfARow(pressed.Key);
            if (menu != null && before is WaitMenuState stood)
            {
                string key = TheGamesKeys.SaidOrItsNumber(_keys.Bindings.Game, pressed.Key);
                string gameKey = pressed.GameKey?.Name ?? "no key of the game's";
                string keyboard = _screens.KeyboardOwner;
                bool isKept = isTheRows && _keys.IsTheModsAlone(ScreenActions.Activate);
                _lineOfThePress = after => TimeKeyLine.Of(key, gameKey, stood, after, keyboard, isKept);
            }

            if (reach == TimeKeysReach.Nothing)
            {
                return;
            }

            // Where time stands because of the menu, nothing is stuck.
            if (reach.TheGameTakesThem() && !isTheRows && _sentry.TryClearStuckLock())
            {
                _navigator.AnnounceStuckLockCleared();
            }

            // Space on a row where the menu could not be read is owed no answer: nothing would tell whether time changed.
            _rowsMenuBefore = isTheRows ? before : null;
            _answerIn = !isTheRows ? 1 : before == null ? 0 : AMoment;
        }

        /// <summary>Whether a row is activated with this key. What is held with it says nothing here: the game's keys take no notice of it, and the claim on the key takes none either.</summary>
        private bool IsTheKeyOfARow(Key key) => _keys.Bindings.Of(ScreenActions.Activate).Any(bound => bound.Chord.Key == key);

        /// <summary>
        /// What time does, once it is due: a frame after the press, with the honest "locked" where
        /// the game refuses a change (Campaign.TimeControlMode is gated by its lock). After a
        /// press that was a row's, only where the same menu still waits and time is not what it was.
        /// Where the menu runs no time, that is the answer: the game took no key.
        /// </summary>
        private void Answer(TimeKeysReach reach, WaitMenuState? menu)
        {
            if (_answerIn == 0 || --_answerIn > 0)
            {
                return;
            }

            if (!(_rowsMenuBefore is WaitMenuState before))
            {
                if (reach == TimeKeysReach.TimeStands)
                {
                    _navigator.AnnounceTimeStandsInTheMenu();
                }
                else
                {
                    _navigator.AnnounceTimeState();
                }
            }
            else if (menu is WaitMenuState now && now.IsWaiting && now.MenuId == before.MenuId && now.TimeMode != before.TimeMode)
            {
                _navigator.AnnounceTimeState(AnnouncementPriority.Again);
            }
        }
    }
}
