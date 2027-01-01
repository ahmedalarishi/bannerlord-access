using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The mod's own options screen (round 110, the user's go, with care).
    /// Ctrl plus F11 opens it wherever the game is (Shift plus F11 in round 110; the user moved it). While it is open it has the
    /// keyboard to itself: it takes it from the game the way the game's own dialogs do,
    /// through a seam these tests script, and gives it back when it closes, whatever
    /// way it closes. It never opens without having the keyboard, because a screen of
    /// the mod over a game that still listens would act twice on every key.
    ///
    /// The rows come from the options table; a change holds at once, is spoken, and is
    /// written to the settings file by the store.
    ///
    /// Since round 146 the screen has tabs, as the game's own options have: the first row
    /// names the tab that shows, Left and Right on it turn the tab, and so do Tab and Shift
    /// plus Tab from any row. It opens on the tab that was open last in the session.
    /// </summary>
    public class ModOptionsScreenTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly List<string> _previews = new List<string>();
        private readonly FakeSoundOutput _output = new FakeSoundOutput();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly KeyBindings _bindings;
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly SettingsStore _store;
        private readonly ModOptionsScreen _screen;
        private readonly OwnScreenHotkeys _optionKeys;
        private string _file = string.Empty;
        private string? _refuseToOpen;

        public ModOptionsScreenTests()
            : this(new KeyBindings(KeyActions.All))
        {
        }

        /// <param name="bindings">The keys that the Controls tab shows, and changes where a player chooses one.</param>
        private ModOptionsScreenTests(KeyBindings bindings)
        {
            _bindings = bindings;
            var log = new LogService(_logSink);
            _registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());
            _coordinator = new NarrationCoordinator(_speech, _registry, log);
            _keys = KeyTables.Navigation(_coordinator, _input);
            _store = new SettingsStore(ModOptions.All, () => ModSettings.Parse(_file), settings => _file = settings.Serialize(), log);
            _screen = new ModOptionsScreen(
                _store,
                new ControlsTab(_bindings, new KeyModes(), _input, _speech, new LogService(_logSink)),
                _speech,
                log,
                _host,
                shown => _coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                _output.EnsureOpen,
                cue => _previews.Add(cue),
                () => _refuseToOpen,
                () => _coordinator.IsOnTop(_screen!));
            _optionKeys = KeyTables.ModOptions(_input, _screen);
        }

        /// <summary>One frame of the game: the screen keys, then the options screen's own.</summary>
        private void Frame()
        {
            _keys.Tick(1f / 60f);
            _optionKeys.Tick();
            _screen.Tick();
        }

        /// <summary>A key goes down in one frame and comes up in the next, with the modifiers held meanwhile.</summary>
        private void Press(Key key, params Key[] held)
        {
            _input.Hold(held);
            _input.Press(key);
            Frame();
            _input.Press(); // the key comes up
            Frame();
            _input.ReleaseAll();
        }

        private void Open() => Press(Key.F11, Key.LeftControl);

        private string LastSpoken => _speech.Announced.Last().Text;

        private List<string> SpokenSince(int count) => _speech.Announced.Skip(count).Select(line => line.Text).ToList();

        /// <summary>
        /// Down until the row that begins with these words is read. At a tab's last row,
        /// Tab turns to the next tab and the walk goes on from its top.
        /// </summary>
        private void GoTo(string rowBegins)
        {
            for (int tab = 0; tab < ModOptions.Tabs.Count; tab++)
            {
                for (int presses = 0; presses < 40; presses++)
                {
                    Press(Key.Down);
                    if (LastSpoken.StartsWith(rowBegins))
                    {
                        return;
                    }

                    if (LastSpoken.StartsWith("Close"))
                    {
                        break;
                    }
                }

                Press(Key.Tab);
            }

            Assert.Fail($"No row begins with '{rowBegins}'. The last one read: {LastSpoken}");
        }

        /// <summary>Every row of the tab that shows, from its top: Home, then Down until the last row is read again.</summary>
        private List<string> RowsOfTheTab()
        {
            Press(Key.Home);
            var read = new List<string>();
            for (int presses = 0; presses < 80; presses++)
            {
                Press(Key.Down);
                if (read.Count > 0 && read[read.Count - 1] == LastSpoken)
                {
                    return read;
                }

                read.Add(LastSpoken);
            }

            Assert.Fail("The tab's rows did not end. The last one read: " + LastSpoken);
            return read;
        }

        // ---- opening and closing ---------------------------------------------------------------------

        [Fact]
        public void ControlF11OpensIt_ItTakesTheKeyboard_AndSaysWhatItIsAndHowItWorks()
        {
            Open();

            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal(1, _host.Taken);
            Assert.Equal(
                "Bannerlord Access options. Sound tab, 1 of 5. Tab switches tabs. Up and Down move through the options, "
                + "H jumps to the next heading. Space switches an option on or off. Left and Right choose. "
                + "Period explains the option. Escape closes.",
                LastSpoken);
        }

        [Fact]
        public void AsItOpensItReadsTheSettingsFileAgain_SoItsRowsSayWhatTheFileSaysNow()
        {
            _file = "PathBeacon=false"; // written into the file by hand while the game runs

            Open();
            GoTo("Path beacon:");

            Assert.Equal("Path beacon: off", LastSpoken.Split(',')[0]);
        }

        [Fact]
        public void F11AloneOrWithShiftDoesNotOpenIt()
        {
            Press(Key.F11);                                  // the sound check
            Press(Key.F11, Key.LeftShift);                   // nothing since round 120
            Press(Key.F11, Key.LeftControl, Key.LeftShift);  // the hearing quiz

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
        }

        [Fact]
        public void WithoutTheKeyboardItDoesNotOpen_AndSaysWhy()
        {
            _host.Refuse = "A dialog of the game is open. Close it first.";

            Open();

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal("The options", _host.AskedFor); // the sentence is the game's side's, and names the screen
            Assert.Equal("A dialog of the game is open. Close it first.", LastSpoken);
            Assert.False(_coordinator.HasFocusedNavigation);
        }

        [Fact]
        public void IfItCannotBeShown_ItIsNotOpen_AndTheKeyboardIsGivenBack()
        {
            // A screen that failed on its way onto the stack must not keep the keys it took.
            var log = new LogService(_logSink);
            var screen = new ModOptionsScreen(
                _store,
                new ControlsTab(new KeyBindings(KeyActions.All), new KeyModes(), _input, _speech, new LogService(_logSink)),
                _speech,
                log,
                _host,
                shown => throw new System.InvalidOperationException("the stack refused it"),
                hidden => { });

            screen.Toggle();

            Assert.False(screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal(1, _host.Taken);
            Assert.Equal(1, _host.Released);
            Assert.Contains(_logSink.Entries, entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Error
                && entry.Message.Contains("could not be shown"));
        }

        /// <summary>Whatever fails as it closes, the game has its keyboard back, and it is not open any longer.</summary>
        [Fact]
        public void IfItCannotBeTakenOffTheStack_ItIsClosed_AndTheKeyboardIsGivenBack()
        {
            var log = new LogService(_logSink);
            var screen = new ModOptionsScreen(
                _store,
                new ControlsTab(_bindings, new KeyModes(), _input, _speech, log),
                _speech,
                log,
                _host,
                _ => { },
                _ => throw new System.InvalidOperationException("the stack is gone"));
            screen.Toggle();
            Assert.True(screen.IsOpen);

            screen.Close();

            Assert.False(screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal("Options closed.", LastSpoken);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error
                && entry.Message.Contains("Taking the options screen off the screen stack failed."));
        }

        [Fact]
        public void SomethingElseOfTheModsMayRefuseIt()
        {
            _refuseToOpen = "Close the hearing quiz first.";

            Open();

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
            Assert.Equal("Close the hearing quiz first.", LastSpoken);
        }

        [Fact]
        public void ControlF11AgainClosesIt_AndGivesTheKeyboardBack()
        {
            Open();

            Open();

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal(1, _host.Released);
            Assert.Contains("Options closed.", _speech.Announced.Select(line => line.Text));
            Assert.False(_coordinator.HasFocusedNavigation);
        }

        [Fact]
        public void ItsOwnKeyClosesItWhenTheKeyComesUp_NotWhenItGoesDown()
        {
            Open();

            _input.Hold(Key.LeftControl);
            _input.Press(Key.F11);
            Frame();
            Assert.True(_screen.IsOpen);

            _input.Press(); // F11 comes up
            Frame();
            Assert.False(_screen.IsOpen);
        }

        [Fact]
        public void UnderADialogOfTheGame_NeitherKeyClosesIt()
        {
            Open();
            _host.DialogOnTop = true;

            Press(Key.Escape);
            Assert.True(_screen.IsOpen);

            Press(Key.F11, Key.LeftControl);
            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal(1, _host.Taken);    // never closed and opened again
            Assert.Equal(0, _host.Released);

            // The dialog is gone: the keys are the screen's again.
            _host.DialogOnTop = false;
            Press(Key.Escape);
            Assert.False(_screen.IsOpen);
        }

        [Fact]
        public void EscapeClosesItWhenTheKeyComesUp_NotWhenItGoesDown()
        {
            // The game reads Escape as the key comes up: a screen that closed as the key
            // went down would hand that release to the game, which would open its pause menu.
            Open();

            _input.Press(Key.Escape);
            Frame();
            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);

            _input.Press(); // the key comes up
            Frame();
            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
        }

        [Fact]
        public void AnEscapeThatWentDownBeforeItOpened_DoesNotCloseIt()
        {
            _input.Press(Key.Escape);
            Frame(); // Escape goes down while the screen is not open
            _screen.Toggle();
            Assert.True(_screen.IsOpen);

            _input.Press(); // and comes up over the open screen
            Frame();

            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void TheLastRowClosesIt()
        {
            Open();
            Press(Key.End);
            Assert.StartsWith("Close", LastSpoken);

            Press(Key.Space);

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
        }

        [Theory]
        [InlineData(Key.Space)]
        [InlineData(Key.Enter)]
        public void TheLastRowClosesItOnceItsKeyIsUp_SoThatTheKeyDoesNotLandInTheGame(Key key)
        {
            // Closed while the key is still down, the game would have the keyboard back
            // with that key held: Space is a jump in a scene, Enter the game's event log.
            Open();
            Press(Key.End);

            _input.Hold(key); // a key stays down for several frames
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);

            _input.LetGo(key);
            _input.Press();
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal("Options closed.", LastSpoken);
        }

        [Fact]
        public void WhenTheGameBringsUpAScreenOfItsOwnOverIt_ItClosesAndLeavesTheKeysToTheGame()
        {
            // On the campaign map the game opens its pause menu by itself when its window
            // loses focus. A screen of the game's on top with the mod holding the keyboard
            // is a state nobody should have to find the way out of: the mod's screen goes.
            _registry.Register(typeof(GameScreen).FullName!, new ScreenDescriptor("Pause menu"));
            Open();
            int spoken = _speech.Announced.Count;
            Assert.True(_coordinator.IsOnTop(_screen));

            _coordinator.OnMovieLoaded("EscapeMenu", new GameScreen(), () => true, () => true);
            Assert.False(_coordinator.IsOnTop(_screen));
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.True(_coordinator.HasFocusedNavigation); // the game's screen is still there, alone

            // It says that it closed without cutting off what the game's screen says.
            (string Text, AnnouncementPriority Priority) closed =
                _speech.Announced.Skip(spoken).Single(line => line.Text == "Options closed.");
            Assert.Equal(AnnouncementPriority.Normal, closed.Priority);
        }

        [Fact]
        public void ClosedByItsOwnKeys_ItSaysSoAtOnce()
        {
            Open();

            Press(Key.Escape);

            Assert.Equal(AnnouncementPriority.Interrupt, _speech.Announced.Last().Priority);
        }

        private sealed class GameScreen
        {
        }

        [Fact]
        public void IfTheKeyboardIsLostItCloses_SoThatItNeverSitsOverAGameThatListens()
        {
            Open();
            _host.Lose = true;

            Frame();

            Assert.False(_screen.IsOpen);
            Assert.Contains(_logSink.Entries, entry => entry.Message.Contains("lost the keyboard"));
        }

        [Fact]
        public void WhileItIsOpenTheKeyboardIsKeptEveryFrame()
        {
            Open();
            int kept = _host.Kept;

            Frame();
            Frame();

            Assert.Equal(kept + 2, _host.Kept);
        }

        [Fact]
        public void ClosedItKeepsNothingAndHoldsNothing()
        {
            Frame();
            Frame();

            Assert.Equal(0, _host.Kept);
            Assert.Equal(0, _host.Taken);
        }

        // ---- the tabs and their rows -----------------------------------------------------------------

        [Fact]
        public void TheSoundTabsRowsAreTheTabRow_ItsOptionsUnderTheirHeadings_ThenClose()
        {
            Open();

            Assert.Equal(
                new[]
                {
                    "Sound tab, 1 of 5, 1 of 22",
                    "Path beacon, heading, 2 of 22",
                    "Path beacon: on, 3 of 22",
                    "On course sound: tick, 4 of 22",
                    "Off course sound: tick, 5 of 22",
                    "Behind sound: knock, 6 of 22",
                    "Sweep, heading, 7 of 22",
                    "Hostile in a sweep: growl, 8 of 22",
                    "Friendly in a sweep: chime, 9 of 22",
                    "Neutral in a sweep: coo, 10 of 22",
                    "Things in a sweep: ping, 11 of 22",
                    "Path beacon during a sweep: on, 12 of 22",
                    "Pulses, heading, 13 of 22",
                    "Pulses: on, 14 of 22",
                    "Hostile in pulses: on, 15 of 22",
                    "Friendly in pulses: on, 16 of 22",
                    "Neutral in pulses: on, 17 of 22",
                    "Things in pulses: off, 18 of 22",
                    "Calm pace in pulses: 1.5 seconds, 19 of 22",
                    "Output, heading, 20 of 22",
                    "Sound rendering: headphones, the sound library's ear data, 21 of 22",
                    "Close, 22 of 22",
                },
                RowsOfTheTab());
        }

        [Fact]
        public void TheOtherTabsHaveTheTabRow_TheirOptions_AndClose()
        {
            Open();

            Press(Key.Tab);
            Assert.Equal(
                new[]
                {
                    "Scenes tab, 2 of 5, 1 of 6",
                    "Start in first person: on, 2 of 6",
                    "Arrow turn, one press: 15 degrees, 3 of 6",
                    "Arrow turn, held: 180 degrees a second, 4 of 6",
                    "Fleet key message in scenes: off, 5 of 6",
                    "Close, 6 of 6",
                },
                RowsOfTheTab());

            Press(Key.Tab);
            Assert.Equal(
                new[]
                {
                    "Speech tab, 3 of 5, 1 of 9",
                    "Speaking console: on, 2 of 9",
                    "Board game repeats moves: off, 3 of 9",
                    "Enemies in sight: on, 4 of 9",
                    "Lords and armies in sight: off, 5 of 9",
                    "Caravans in sight: off, 6 of 9",
                    "Villagers in sight: off, 7 of 9",
                    "Other parties in sight: off, 8 of 9",
                    "Close, 9 of 9",
                },
                RowsOfTheTab());

            // The Controls tab: ModOptionsControlsTests.
            Press(Key.Tab);
            Press(Key.Tab);
            Assert.Equal(
                new[] { "Diagnostics tab, 5 of 5, 1 of 3", "Attack timing log: off, 2 of 3", "Close, 3 of 3" },
                RowsOfTheTab());
        }

        [Fact]
        public void EveryOptionHasItsRowOnExactlyOneTab()
        {
            Open();
            var read = new List<string>();
            int closes = 0;
            foreach (string tab in ModOptions.Tabs)
            {
                List<string> rows = RowsOfTheTab();
                Assert.StartsWith(tab + " tab, ", rows[0]);
                closes += rows.Count(row => row.StartsWith("Close, "));

                // The Controls tab has keys in place of options: ModOptionsControlsTests.
                if (tab != ModOptions.Controls)
                {
                    read.AddRange(rows);
                }

                Press(Key.Tab);
            }

            Assert.All(ModOptions.All, option => Assert.Single(read, row => row.StartsWith(option.Label + ": ")));
            Assert.Equal(ModOptions.Tabs.Count, closes);
        }

        [Fact]
        public void LeftAndRightOnTheTabRowTurnTheTab_AroundBothEnds_AndTheCursorStaysOnIt()
        {
            Open();
            Press(Key.Down);
            Assert.Equal("Sound tab, 1 of 5, 1 of 22", LastSpoken);

            Press(Key.Right);
            Assert.Equal("Scenes tab, 2 of 5", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Speech tab, 3 of 5", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Controls tab, 4 of 5. Enter or Space chooses a new key.", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Diagnostics tab, 5 of 5", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Sound tab, 1 of 5", LastSpoken);
            Press(Key.Left);
            Assert.Equal("Diagnostics tab, 5 of 5", LastSpoken);

            // Still on the tab row: the next row down is the tab's first.
            Press(Key.Down);
            Assert.Equal("Attack timing log: off, 2 of 3", LastSpoken);

            // A turn changes no option and plays no sound.
            Assert.Equal(string.Empty, _file);
            Assert.Empty(_previews);
        }

        [Fact]
        public void TabAndShiftTabTurnTheTabFromAnyRow_AndTheCursorThenStandsOnTheTabRow()
        {
            Open();
            GoTo("Behind sound");
            int spoken = _speech.Announced.Count;

            Press(Key.Tab);
            Assert.Equal(new[] { "Scenes tab, 2 of 5" }, SpokenSince(spoken));
            Press(Key.Down);
            Assert.Equal("Start in first person: on, 2 of 6", LastSpoken);

            Press(Key.Tab, Key.LeftShift);
            Assert.Equal("Sound tab, 1 of 5", LastSpoken);
            Press(Key.Down);
            Assert.Equal("Path beacon, heading, 2 of 22", LastSpoken);

            Press(Key.Tab, Key.LeftShift);
            Assert.Equal("Diagnostics tab, 5 of 5", LastSpoken);
        }

        [Fact]
        public void SpaceOnTheTabRow_SaysHowToTurnIt_AndTurnsNothing()
        {
            Open();
            Press(Key.Down);

            Press(Key.Space);

            Assert.Equal("Left and Right switch the tab.", LastSpoken);
            Press(Key.Up);
            Press(Key.Down);
            Assert.Equal("Sound tab, 1 of 5, 1 of 22", LastSpoken);
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void SpaceOnAHeading_SaysThatThereIsNothingToDo()
        {
            Open();
            Press(Key.H);
            Assert.StartsWith("Path beacon, heading", LastSpoken);

            Press(Key.Space);

            Assert.Equal("No action here.", LastSpoken);
            Assert.Equal(string.Empty, _file);
        }

        [Fact]
        public void AboveTheRows_TheScreenSaysItsNameAndTheTabThatShows()
        {
            Open();
            Press(Key.Tab);
            Press(Key.Tab);

            Press(Key.Home);

            Assert.Equal("Bannerlord Access options. Speech tab, 3 of 5", LastSpoken);
        }

        [Fact]
        public void ItOpensAgainOnTheTabThatWasOpenLast_FromItsTop()
        {
            Open();
            GoTo("Arrow turn, held");
            Press(Key.Escape);
            Assert.False(_screen.IsOpen);

            Open();

            // No word of the heading key: this tab has no headings.
            Assert.Equal(
                "Bannerlord Access options. Scenes tab, 2 of 5. Tab switches tabs. Up and Down move through the options. "
                + "Space switches an option on or off. Left and Right choose. Period explains the option. Escape closes.",
                LastSpoken);
            Press(Key.Down);
            Assert.Equal("Scenes tab, 2 of 5, 1 of 6", LastSpoken);
        }

        [Fact]
        public void CloseIsTheLastRowOfEveryTab_AndClosesItFromThere()
        {
            Open();
            foreach (string tab in ModOptions.Tabs)
            {
                Press(Key.End);
                Assert.StartsWith("Close, ", LastSpoken);
                Press(Key.Tab);
            }

            Press(Key.Tab); // around to Scenes
            Press(Key.End);
            Press(Key.Space);

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
        }

        [Fact]
        public void TheHeadingKeyStepsFromHeadingToHeading_InTheTabThatHasThem()
        {
            Open();

            Press(Key.H);
            Assert.Equal("Path beacon, heading, 2 of 22", LastSpoken);
            Press(Key.H);
            Assert.Equal("Sweep, heading, 7 of 22", LastSpoken);
            Press(Key.H);
            Assert.Equal("Pulses, heading, 13 of 22", LastSpoken);
            Press(Key.H);
            Assert.Equal("Output, heading, 20 of 22", LastSpoken);
            Press(Key.H);
            Assert.Equal(EngineWords.NoMoreHeadings, LastSpoken);

            Press(Key.H, Key.LeftShift);
            Assert.Equal("Pulses, heading, 13 of 22", LastSpoken);
        }

        [Fact]
        public void OnATabWithoutHeadings_TheHeadingKeySaysNothing_AsOnEveryListWithoutThem()
        {
            Open();
            Press(Key.Tab); // Scenes, and the cursor stands on its tab row
            int spoken = _speech.Announced.Count;

            Press(Key.H);
            Press(Key.H, Key.LeftShift);

            Assert.Empty(SpokenSince(spoken));
            Press(Key.Down);
            Assert.Equal("Start in first person: on, 2 of 6", LastSpoken); // and the cursor stayed where it was
        }

        // ---- the options ---------------------------------------------------------------------------

        [Fact]
        public void SpaceFlipsASwitch_SaysTheNewState_AndTheSettingsFileHasIt()
        {
            Open();
            GoTo("Fleet key message in scenes");

            Press(Key.Space);

            Assert.Equal("Fleet key message in scenes: on.", LastSpoken);
            Assert.True(_store.IsOn(ModOptions.FleetRefusalInScenes));
            Assert.Contains("SpeakFleetRefusalInScenes=true", _file);

            Press(Key.Space);
            Assert.Equal("Fleet key message in scenes: off.", LastSpoken);
            Assert.Contains("SpeakFleetRefusalInScenes=false", _file);
        }

        [Fact]
        public void RightSwitchesOnAndLeftSwitchesOff_AndAStateItAlreadyHasIsJustRead()
        {
            Open();
            GoTo("Path beacon:");

            Press(Key.Left);
            Assert.Equal("Path beacon: off.", LastSpoken);
            Press(Key.Left);
            Assert.Equal("Path beacon: off.", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Path beacon: on.", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Path beacon: on.", LastSpoken);
        }

        [Fact]
        public void AnOptionReadAtAStart_SaysWhenAChangeTakesHold_AfterAChange()
        {
            Open();
            GoTo("Attack timing log");
            Assert.StartsWith("Attack timing log: off, ", LastSpoken); // the row itself stays short

            Press(Key.Space);

            Assert.Equal("Attack timing log: on. It takes effect in the next scene.", LastSpoken);
        }

        [Fact]
        public void LeftAndRightChooseASound_ItIsNamedAndPlayed_AndTheChoiceGoesAround()
        {
            Open();
            GoTo("Off course sound");
            string[] around = ModOptions.BeaconOffCourseSound.Choices.Select(choice => choice.Value).ToArray();
            int start = ModOptions.BeaconOffCourseSound.IndexOf(CueSounds.TickName);

            Press(Key.Right);
            string next = around[(start + 1) % around.Length];
            Assert.Equal($"Off course sound: {CueSounds.SpokenWord(next)}.", LastSpoken);
            Assert.Equal(next, _store.Get(ModOptions.BeaconOffCourseSound));
            Assert.Equal(new[] { next }, _previews);

            Press(Key.Left);
            Press(Key.Left);
            string before = around[(start - 1 + around.Length) % around.Length];
            Assert.Equal(before, _store.Get(ModOptions.BeaconOffCourseSound));
            Assert.Equal(new[] { next, around[start], before }, _previews);
        }

        /// <summary>The screen open on the off course sound, one step to the right, with the sound output not there yet.</summary>
        private void ChooseASoundWhileTheOutputIsStillOpening()
        {
            _output.StillOpening = true;
            Open();
            GoTo("Off course sound");
            Press(Key.Right);
        }

        [Fact]
        public void WhileTheSoundOutputIsStillOpening_OnlyTheLatestChoiceIsPlayedOnceItIsThere()
        {
            // The first sound of a session opens the sound output, which can take seconds.
            // Three choices made meanwhile must not all sound at once when it is there.
            ChooseASoundWhileTheOutputIsStillOpening();
            Press(Key.Right);
            Press(Key.Left);
            Assert.Empty(_previews);

            _output.Ends(opened: true);

            Assert.Equal(new[] { _store.Get(ModOptions.BeaconOffCourseSound) }, _previews);
        }

        [Fact]
        public void AChosenSoundIsNotPlayedOnceTheScreenHasClosed()
        {
            ChooseASoundWhileTheOutputIsStillOpening();

            Press(Key.Escape);
            Assert.Single(_output.Waiting);
            _output.Ends(opened: true);

            Assert.False(_screen.IsOpen);
            Assert.Empty(_previews);
        }

        [Fact]
        public void ASoundOutputThatDidNotOpenPlaysNothing_AndTheChoiceStillHolds()
        {
            _output.Opens = false;
            Open();
            GoTo("Off course sound");

            Press(Key.Right);

            Assert.Empty(_previews);
            Assert.NotEqual(CueSounds.TickName, _store.Get(ModOptions.BeaconOffCourseSound));
        }

        [Fact]
        public void LeftAndRightChooseTheArrowTurn_InDegrees_AndNoSoundIsPlayed()
        {
            Open();
            GoTo("Arrow turn, one press");
            Assert.StartsWith("Arrow turn, one press: 15 degrees", LastSpoken);

            Press(Key.Right);

            Assert.Equal("Arrow turn, one press: 20 degrees.", LastSpoken);
            Assert.Equal("20", _store.Get(ModOptions.ArrowTurnStep));
            Assert.Empty(_previews);
        }

        [Fact]
        public void SpaceOnAChoice_SaysHowToChangeIt_AndChangesNothing()
        {
            Open();
            GoTo("Behind sound");

            Press(Key.Space);

            Assert.Equal("Left and Right change it.", LastSpoken);
            Assert.Equal(CueSounds.TockName, _store.Get(ModOptions.BeaconBehindSound));
            Assert.Empty(_previews);
        }

        [Fact]
        public void PeriodExplainsTheOption_WithItsDefault_AndWhenAChangeTakesHold()
        {
            Open();
            GoTo("Start in first person");

            Press(Key.Period);

            Assert.StartsWith(ModOptions.StartInFirstPerson.Explanation, LastSpoken);
            Assert.EndsWith("A change takes effect in the next scene. The default is on.", LastSpoken);
        }

        /// <summary>Round 153: an option whose explanation names a key names the player's; while it is the one it came with, the words are as before.</summary>
        [Fact]
        public void PeriodNamesThePlayersKey_WhereTheExplanationNamesOne()
        {
            Open();
            GoTo("Path beacon:");
            Press(Key.Period);

            Assert.Equal(
                "A sound that plays where the walking path to the tracked target leads. Ctrl plus M switches it in a scene as well. The default is on.",
                LastSpoken);

            _bindings.Choose(_bindings.Choices.With(SceneActions.ToggleBeacon.Slots[0], KeyChord.Ctrl(Key.F10)));
            Press(Key.Period);

            Assert.Equal(
                "A sound that plays where the walking path to the tracked target leads. Ctrl plus F10 switches it in a scene as well. The default is on.",
                LastSpoken);
        }

        /// <summary>Round 153: what a sweep plays is explained first, then the player's keys that start one.</summary>
        [Fact]
        public void PeriodOnASweepsSound_NamesThePlayersKeysForASweep()
        {
            _bindings.Choose(_bindings.Choices.With(SceneActions.SweepEnemies.Slots[0], Key.F10));
            Open();
            GoTo("Hostile in a sweep:");
            Press(Key.Period);

            Assert.StartsWith(
                "What a sweep plays for each enemy. A sweep plays first what is ahead of you and beside you, from left to right, "
                + "then after a pause what is behind you. A line with the counts follows. Sweep: Slash. Sweep of enemies: F10. The default is ",
                LastSpoken);

            GoTo("Friendly in a sweep:");
            Press(Key.Period);

            Assert.StartsWith("What a sweep plays for each person on your side. Slash in a scene starts a sweep. The default is ", LastSpoken);
        }

        [Fact]
        public void AChangeThatCouldNotBeSavedSaysSo()
        {
            var failing = new SettingsStore(
                ModOptions.All,
                () => new ModSettings(),
                _ => throw new System.UnauthorizedAccessException("held"),
                new LogService(_logSink));
            var screen = new ModOptionsScreen(
                failing, new ControlsTab(new KeyBindings(KeyActions.All), new KeyModes(), _input, _speech, new LogService(_logSink)), _speech, new LogService(_logSink), _host,
                shown => _coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden));
            screen.Toggle();
            GoTo("Path beacon:");

            Assert.StartsWith("Path beacon: on", LastSpoken);
            Press(Key.Space);

            Assert.Equal("Path beacon: off. It could not be saved and holds until the game closes.", LastSpoken);
        }

        [Fact]
        public void AValueChangedElsewhereIsReadAsItStandsNow()
        {
            // The beacon's own key switched it while the options were closed.
            Open();
            _store.Set(ModOptions.PathBeacon, "false");

            GoTo("Path beacon:");

            Assert.StartsWith("Path beacon: off, ", LastSpoken);
        }

        [Fact]
        public void ClosedItTakesNoKeys()
        {
            int spoken = _speech.Announced.Count;

            Press(Key.Down);
            Press(Key.Space);
            Press(Key.Escape);

            Assert.Empty(SpokenSince(spoken));
            Assert.Equal(string.Empty, _file);
        }

        // ---- every key of the screen's own table ----

        /// <summary>
        /// Holds what every key does, each at a screen of its own. All of these screens have the keys
        /// of this test: made anew for each press they would take longer than the press itself, and no
        /// press chooses one.
        /// </summary>
        private void AssertEveryKey(string[] expected, Func<ModOptionsScreenTests, Key, Key[], string> press)
        {
            KeySweep.AssertEveryKey(expected, (key, held) => press(new ModOptionsScreenTests(_bindings), key, held));
            Assert.Same(KeyChoices.None, _bindings.Choices);
        }

        [Fact]
        public void EveryKeyWhileClosed_OnlyF11WithCtrlOpensTheScreen()
        {
            AssertEveryKey(
                new[] { "F11: nothing; Ctrl: opens" },
                (options, key, held) =>
                {
                    options.Press(key, held);
                    return options._screen.IsOpen ? "opens" : string.Empty;
                });
        }

        [Fact]
        public void EveryKeyWhileOpen_EscapeAndF11WithCtrlCloseTheScreen()
        {
            AssertEveryKey(
                new[] { "Escape: closes", "F11: nothing; Ctrl: closes" },
                (options, key, held) =>
                {
                    options.Open();
                    options.Press(key, held);
                    return options._screen.IsOpen ? string.Empty : "closes";
                });
        }

        /// <summary>A hand lets go of the two in either order: what counts is that F11 went down with Ctrl.</summary>
        [Fact]
        public void CtrlLetGoBeforeF11_StillClosesTheScreen()
        {
            Open();
            _input.Hold(Key.LeftControl);
            _input.Press(Key.F11);
            Frame();
            _input.ReleaseAll();
            _input.Press(Key.F11);
            _input.Press(); // Ctrl is up already in the frame in which F11 comes up
            Frame();

            Assert.False(_screen.IsOpen);
        }

        /// <summary>The keys that press a row, Left among them since a siege's engines close with it (round 163).</summary>
        [Fact]
        public void EveryKeyHeldAfterTheCloseRow_TheKeysThatPressARowKeepTheScreenOpen()
        {
            AssertEveryKey(
                new[] { "Enter: keeps it open", "Space: keeps it open", "NumpadEnter: keeps it open", "Left: keeps it open" },
                (options, key, held) =>
                {
                    options.Open();
                    options.Press(Key.End);
                    options._input.Press(Key.Space);
                    options.Frame(); // the Close row asks; the screen waits until the keys are up
                    options._input.Press();
                    options._input.Hold(held);
                    options._input.Hold(key);
                    options.Frame();
                    return options._screen.IsOpen ? "keeps it open" : string.Empty;
                });
        }
    }
}
