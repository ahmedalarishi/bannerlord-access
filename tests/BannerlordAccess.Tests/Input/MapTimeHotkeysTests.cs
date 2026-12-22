using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The game's own time keys (a table of their own since round 158), through the input,
    /// location, sentry and wait-menu seams, over the real navigator. On the map and in a menu
    /// that waits the mod says what time does after each. On a row of such a menu Space is the
    /// row's, and the filter keeps it from the game: nothing is said of time then. Where nothing
    /// can be kept from the game, Space flips time as well, and that is said behind the row's own
    /// words. The log gets a line for each press while such a menu is up. On the map that the
    /// player turned to from a menu that does not wait the game takes none of these keys, and the
    /// mod says so (round 159).
    /// </summary>
    public class MapTimeHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeStuckLockSentry _sentry = new FakeStuckLockSentry();
        private readonly FakeMapTravelProvider _provider = new FakeMapTravelProvider();
        private readonly FakeWaitMenu _menu = new FakeWaitMenu();
        private readonly FakeGameScreens _screens = new FakeGameScreens { KeyboardOwner = "SceneLayer" };
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly KeyModes _modes = new KeyModes();
        private readonly MapTimeHotkeys _hotkeys;
        private TimeKeysReach _reach = TimeKeysReach.Alone;

        public MapTimeHotkeysTests()
        {
            var log = new LogService(_sink);
            var navigator = new MapTravelNavigator(_reader, _provider, log);
            _hotkeys = KeyTables.MapTime(navigator, () => _reach, _input, _location, _sentry, _menu, _screens, log, modes: _modes);
        }

        private void Tick(params Key[] keys)
        {
            _input.Press(keys);
            _hotkeys.Tick();
        }

        /// <summary>Frames in which no key goes down: as many as a press that was also a row's is answered after, and more.</summary>
        private void AWhileGoesBy()
        {
            for (int frame = 0; frame < 3 * MapTimeHotkeys.AMoment; frame++)
            {
                Tick();
            }
        }

        private void TimeStands() => _provider.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true);

        private string[] Said => _reader.Announced.Select(line => line.Text).ToArray();

        private string[] Logged => _sink.Entries.Select(entry => entry.Message).ToArray();

        [Fact]
        public void EachTimeKey_IsAnsweredATickLater_WithWhatTimeDoesThen()
        {
            Tick(Key.Space);
            Assert.Equal(1, _sentry.ClearAttempts);
            Assert.Empty(Said);

            Tick();
            Assert.Equal(new[] { ("Playing.", AnnouncementPriority.Interrupt) }, _reader.Announced);

            TimeStands();
            Tick(Key.D1);
            Tick();
            Assert.Equal(new[] { "Playing.", "Paused." }, Said);
        }

        [Fact]
        public void AStuckLock_IsHealedAndSaidAtTheTimeKey()
        {
            _sentry.ClearsLock = true;

            Tick(Key.Space);

            Assert.Equal(new[] { "Cleared a stuck game popup." }, Said);
        }

        [Fact]
        public void AwayFromTheMap_OrWhileAnotherScreenOwnsTheKeys_NothingIsSaid()
        {
            _location.IsOnCampaignMap = false;
            Tick(Key.Space);
            AWhileGoesBy();

            _location.IsOnCampaignMap = true;
            _reach = TimeKeysReach.Nothing;
            Tick(Key.Space);
            AWhileGoesBy();

            Assert.Empty(Said);
            Assert.Equal(0, _sentry.Subscriptions);
            Assert.Equal(0, _sentry.ClearAttempts);
        }

        [Fact]
        public void AScreenThatComesUpAfterThePress_TakesTheAnswerWithIt()
        {
            Tick(Key.Space);
            _reach = TimeKeysReach.Nothing;
            Tick();
            _reach = TimeKeysReach.Alone;
            AWhileGoesBy();

            Assert.Empty(Said);
        }

        [Fact]
        public void TheSentry_SubscribesOnEveryLiveMapTick()
        {
            Tick();
            Tick();

            Assert.Equal(2, _sentry.Subscriptions);
        }

        // ---- a wait with something to choose (round 158) ----

        /// <summary>The siege's menu with a row in focus, and time as it stood a frame before the press.</summary>
        private void OnARowOfASiege(string timeMode)
        {
            _reach = TimeKeysReach.BesideARow;
            _menu.IsASiege(timeMode);
            Tick();
        }

        /// <summary>The owner's choice: Space on a row only chooses. The filter keeps it from the game, time stays as it is, and there is nothing to say of it.</summary>
        [Fact]
        public void SpaceOnARow_ThatLeavesTimeAsItIs_IsNotAnswered()
        {
            OnARowOfASiege("Stop");

            Tick(Key.Space);
            AWhileGoesBy();

            Assert.Empty(Said);
        }

        /// <summary>The press is the row's, so it looks for no stuck lock either; and where the menu cannot be read, nothing tells whether time changed.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void SpaceOnARow_LooksForNoStuckLock_AndSaysNothingWhereTheMenuCannotBeRead(bool canBeRead)
        {
            OnARowOfASiege("Stop");
            _sentry.ClearsLock = true;
            _menu.Now = canBeRead ? _menu.Now : null;
            Tick();

            Tick(Key.Space);
            AWhileGoesBy();

            Assert.Equal(0, _sentry.ClearAttempts);
            Assert.Empty(Said);
        }

        /// <summary>
        /// Where no key can be kept from the game, Space flips time as it chooses. The owner's
        /// report was of that: time stood, and nothing had said so. The row's own words come
        /// first, and the answer waits behind them.
        /// </summary>
        [Fact]
        public void SpaceOnARow_ThatFlippedTimeAsWell_IsAnsweredBehindTheRowsOwnWords()
        {
            OnARowOfASiege("Stop");
            _menu.IsASiege("UnstoppablePlay");

            Tick(Key.Space);
            for (int frame = 1; frame < MapTimeHotkeys.AMoment; frame++)
            {
                Tick();
                Assert.Empty(Said);
            }

            Tick();
            Assert.Equal(new[] { ("Playing.", AnnouncementPriority.Again) }, _reader.Announced);
            AWhileGoesBy();
            Assert.Single(Said);
        }

        /// <summary>The other time keys are no row's: they are answered at once, as on the map.</summary>
        [Theory]
        [InlineData("D1")]
        [InlineData("D2")]
        [InlineData("D3")]
        public void OnARow_ADigitIsTheTimeKeyAlone(string key)
        {
            OnARowOfASiege("Stop");
            TimeStands();

            Tick((Key)System.Enum.Parse(typeof(Key), key));
            Tick();

            Assert.Equal(new[] { ("Paused.", AnnouncementPriority.Interrupt) }, _reader.Announced);
        }

        /// <summary>On the menu's own text no row takes Space.</summary>
        [Fact]
        public void SpaceOnTheTextOfAWait_IsAnsweredAtOnce()
        {
            _menu.IsASiege("UnstoppablePlay");

            Tick(Key.Space);
            Tick();

            Assert.Equal(new[] { ("Playing.", AnnouncementPriority.Interrupt) }, _reader.Announced);
        }

        /// <summary>
        /// The game's time key takes no notice of a Ctrl, and neither does the claim on Space: the
        /// press for a row's second action is the row's too. So nothing is said of time for a
        /// press that the game never saw.
        /// </summary>
        [Theory]
        [InlineData("Stop", "")]
        [InlineData("UnstoppablePlay", "Playing.")]
        public void CtrlPlusSpaceOnARow_IsTheRowsKeyAsWell(string timeAfterThePress, string said)
        {
            OnARowOfASiege("Stop");
            _menu.IsASiege(timeAfterThePress);

            _input.Hold(Key.LeftControl);
            Tick(Key.Space);
            Tick();
            Assert.Empty(Said);

            AWhileGoesBy();
            Assert.Equal(said, string.Join(" ", Said));
        }

        [Theory]
        [InlineData("the wait is over")]
        [InlineData("another wait")]
        [InlineData("its wait has not started")]
        [InlineData("a screen over it")]
        public void AChoiceThatLedOutOfTheWait_IsNotAnsweredWithTheTime(string outcome)
        {
            OnARowOfASiege("UnstoppablePlay");

            Tick(Key.Space);
            switch (outcome)
            {
                case "the wait is over":
                    _menu.Now = null;
                    break;
                case "another wait":
                    _menu.Now = new WaitMenuState("town_wait_menus", isWaiting: true, "UnstoppableFastForward");
                    break;
                case "its wait has not started":
                    _menu.Now = new WaitMenuState(FakeWaitMenu.Siege, isWaiting: false, "Stop");
                    break;
                default:
                    _reach = TimeKeysReach.Nothing;
                    break;
            }

            AWhileGoesBy();
            Assert.Empty(Said);
        }

        /// <summary>The last press counts: it is answered, and once.</summary>
        [Fact]
        public void APressBeforeTheAnswerIsDue_TakesItsPlace()
        {
            OnARowOfASiege("UnstoppablePlay");
            _menu.IsASiege("Stop");
            TimeStands();

            Tick(Key.Space);
            Tick();
            Tick(Key.D1);
            Tick();
            Assert.Equal(new[] { ("Paused.", AnnouncementPriority.Interrupt) }, _reader.Announced);

            AWhileGoesBy();
            Assert.Single(Said);
        }

        // ---- on the map, from a menu in which the game runs no time (round 159) ----

        /// <summary>
        /// The game takes none of its time keys there, and a key without a word would seem broken.
        /// What time does is not the answer: "Paused." would tell of a change, and "Playing." be
        /// wrong. Nothing is stuck either, so no lock is healed, and it is no press in a wait that
        /// the log would have to explain.
        /// </summary>
        [Theory]
        [InlineData("Space")]
        [InlineData("D1")]
        [InlineData("D2")]
        [InlineData("D3")]
        public void WhereTheMenuRunsNoTime_EachTimeKeySaysThat(string key)
        {
            _reach = TimeKeysReach.TimeStands;
            _sentry.ClearsLock = true;

            Tick((Key)System.Enum.Parse(typeof(Key), key));
            Assert.Empty(Said);
            AWhileGoesBy();

            Assert.Equal(new[] { ("Time stands still in this menu.", AnnouncementPriority.Interrupt) }, _reader.Announced);
            Assert.Equal((0, 0), (_sentry.Subscriptions, _sentry.ClearAttempts));
            Assert.Empty(Logged);
        }

        /// <summary>The game can end the wait, or begin one, right behind the press. What is said is true as it is said.</summary>
        [Theory]
        [InlineData(TimeKeysReach.Alone, TimeKeysReach.TimeStands, "Time stands still in this menu.")]
        [InlineData(TimeKeysReach.TimeStands, TimeKeysReach.Alone, "Playing.")]
        [InlineData(TimeKeysReach.TimeStands, TimeKeysReach.Nothing, "")]
        public void TheAnswer_IsOfTheMenuAsItIsBySpeaking(TimeKeysReach atThePress, TimeKeysReach then, string said)
        {
            _reach = atThePress;
            Tick(Key.Space);
            _reach = then;
            AWhileGoesBy();

            Assert.Equal(said, string.Join(" ", Said));
        }

        /// <summary>A press that was a row's is answered only where its wait goes on, and the map behind a menu without one is no such place.</summary>
        [Fact]
        public void WhereTheChoiceEndedTheWaitInPlace_TheRowsPressIsNotAnswered()
        {
            OnARowOfASiege("UnstoppablePlay");

            Tick(Key.Space);
            _menu.Now = new WaitMenuState(FakeWaitMenu.Siege, isWaiting: false, "Stop");
            _reach = TimeKeysReach.TimeStands;
            AWhileGoesBy();

            Assert.Empty(Said);
        }

        // ---- the log ----

        /// <summary>The game acts on the key before the mod's turn in that frame: what was before is what stood there a frame earlier.</summary>
        [Fact]
        public void APressInAWait_GetsALineInTheLog_WithWhatWasBeforeAndAfter()
        {
            _menu.IsASiege("Stop");
            Tick();
            _menu.IsASiege("UnstoppablePlay");
            Tick(Key.Space);
            Assert.Empty(Logged);

            _screens.KeyboardOwner = "another by now";
            Tick();
            Assert.Equal(
                new[] { "Time key Space (MapTimeTogglePause) in menu 'menu_siege_strategies': mode Stop -> UnstoppablePlay, time locked: no, waiting: yes, game state off: no, keyboard with SceneLayer." },
                Logged);

            AWhileGoesBy();
            Assert.Single(Logged);
        }

        [Theory]
        [InlineData("D1", "Time key 1 (MapTimeStop) in menu")]
        [InlineData("D2", "Time key 2 (MapTimeNormal) in menu")]
        [InlineData("D3", "Time key 3 (MapTimeFastForward) in menu")]
        public void TheLine_NamesTheKeyAndWhatTheGameHasItFor(string key, string start)
        {
            _menu.IsASiege("Stop");

            Tick((Key)System.Enum.Parse(typeof(Key), key));
            Tick();

            Assert.StartsWith(start, Assert.Single(Logged));
        }

        /// <summary>Space on a row is kept from the game, and the line says so: else it would read as a time key that did nothing.</summary>
        [Fact]
        public void SpaceThatIsKeptForTheRow_IsLoggedAsKept()
        {
            _modes.Use = KeyModeUse.InUse;
            _modes.Set(KeyMode.WaitRow, on: true);
            OnARowOfASiege("Stop");

            Tick(Key.Space);
            Tick(Key.D1);
            Tick();

            Assert.Equal(
                new[]
                {
                    "Time key Space (MapTimeTogglePause) in menu 'menu_siege_strategies', kept from the game for the row in focus: "
                        + "mode Stop -> Stop, time locked: no, waiting: yes, game state off: no, keyboard with SceneLayer.",
                    "Time key 1 (MapTimeStop) in menu 'menu_siege_strategies': mode Stop -> Stop, time locked: no, waiting: yes, game state off: no, keyboard with SceneLayer.",
                },
                Logged);
        }

        /// <summary>A press that the mod does not answer is the one the log has to explain.</summary>
        [Fact]
        public void UnderAnotherScreen_ThePressIsLoggedAndNotAnswered()
        {
            _menu.IsASiege("Stop");
            _reach = TimeKeysReach.Nothing;
            _screens.KeyboardOwner = "MapEscapeMenu";

            Tick(Key.Space);
            AWhileGoesBy();

            Assert.Empty(Said);
            Assert.Equal(0, _sentry.ClearAttempts);
            Assert.EndsWith("keyboard with MapEscapeMenu.", Assert.Single(Logged));
        }

        [Fact]
        public void APressThatEndsTheWait_IsLoggedAsSuch()
        {
            _menu.IsASiege("Stop");

            Tick(Key.Space);
            _location.IsOnCampaignMap = false;
            Tick();

            Assert.Contains("mode Stop, and then no menu that waits", Assert.Single(Logged));
        }

        [Fact]
        public void OnTheOpenMap_TheLogGetsNoSuchLine()
        {
            Tick(Key.Space);
            AWhileGoesBy();

            Assert.Single(Said);
            Assert.Empty(Logged);
        }

        // ---- every key ----

        private static string Pressed(TimeKeysReach reach, Key[] held, params Key[] keys)
        {
            var map = new MapTimeHotkeysTests { _reach = reach };
            map._input.Hold(held);
            map.Tick(keys);
            map.Tick();
            return string.Join(" | ", map.Said.Concat(Enumerable.Repeat("a stuck lock is looked for", map._sentry.ClearAttempts)));
        }

        [Fact]
        public void EveryKey_AloneWithShiftWithCtrlAndWithBoth()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "D1: Playing. | a stuck lock is looked for",
                    "D2: Playing. | a stuck lock is looked for",
                    "D3: Playing. | a stuck lock is looked for",
                    "Space: Playing. | a stuck lock is looked for",
                },
                (key, held) => Pressed(TimeKeysReach.Alone, held, key));
        }

        [Fact]
        public void WhereTheMenuRunsNoTime_EveryKey_AloneWithShiftWithCtrlAndWithBoth()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "D1: Time stands still in this menu.",
                    "D2: Time stands still in this menu.",
                    "D3: Time stands still in this menu.",
                    "Space: Time stands still in this menu.",
                },
                (key, held) => Pressed(TimeKeysReach.TimeStands, held, key));
        }
    }
}
