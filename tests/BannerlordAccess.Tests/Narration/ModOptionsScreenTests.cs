using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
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
    /// </summary>
    public class ModOptionsScreenTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly List<string> _previews = new List<string>();
        private readonly List<System.Action<bool>> _outputWaiting = new List<System.Action<bool>>();
        private bool _outputOpensLater;
        private bool _outputOpens = true;
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly SettingsStore _store;
        private readonly ModOptionsScreen _screen;
        private readonly ModOptionsHotkeys _optionKeys;
        private string _file = string.Empty;
        private string? _refuseToOpen;

        public ModOptionsScreenTests()
        {
            var log = new LogService(_logSink);
            _registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());
            _coordinator = new NarrationCoordinator(_speech, _registry, log);
            _keys = new NavigationHotkeys(_coordinator, _input);
            _store = new SettingsStore(() => ModSettings.Parse(_file), settings => _file = settings.Serialize(), log);
            _screen = new ModOptionsScreen(
                _store,
                _speech,
                log,
                _host,
                shown => _coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                whenEnded =>
                {
                    // The sound output: open already, or still opening (the tests end the opening themselves).
                    if (_outputOpensLater)
                    {
                        _outputWaiting.Add(whenEnded);
                    }
                    else
                    {
                        whenEnded(_outputOpens);
                    }
                },
                cue => _previews.Add(cue),
                () => _refuseToOpen,
                () => _coordinator.IsOnTop(_screen!));
            _optionKeys = new ModOptionsHotkeys(_input, _screen);
        }

        /// <summary>One frame of the game: the screen keys, then the options screen's own.</summary>
        private void Frame()
        {
            _keys.Tick();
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

        /// <summary>Down until the row that begins with these words is read.</summary>
        private void GoTo(string rowBegins)
        {
            for (int presses = 0; presses < 40; presses++)
            {
                Press(Key.Down);
                if (LastSpoken.StartsWith(rowBegins))
                {
                    return;
                }
            }

            Assert.Fail($"No row begins with '{rowBegins}'. The last one read: {LastSpoken}");
        }

        // ---- opening and closing ---------------------------------------------------------------------

        [Fact]
        public void ControlF11OpensIt_ItTakesTheKeyboard_AndSaysWhatItIsAndHowItWorks()
        {
            Open();

            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal(1, _host.Taken);
            Assert.StartsWith("Bannerlord Access options. ", LastSpoken);
            Assert.Contains("Escape closes", LastSpoken);
        }

        [Fact]
        public void AsItOpensItReadsTheSettingsFileAgain_SoItsRowsSayWhatTheFileSaysNow()
        {
            _file = "PathBeacon=true"; // written into the file by hand while the game runs

            Open();
            GoTo("Path beacon");

            Assert.Equal("Path beacon: on", LastSpoken.Split(',')[0]);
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

            _input.ReleaseAll();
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

        // ---- the rows --------------------------------------------------------------------------------

        [Fact]
        public void TheRowsAreTheOptionsUnderTheirSections_ThenClose()
        {
            Open();
            var read = new List<string>();
            for (int i = 0; i < ModOptions.All.Count + ModOptions.Sections.Count + 1; i++)
            {
                Press(Key.Down);
                read.Add(LastSpoken);
            }

            int total = ModOptions.All.Count + ModOptions.Sections.Count + 1;
            Assert.Equal($"Sound, heading, 1 of {total}", read[0]);
            Assert.Equal($"Path beacon: off, 2 of {total}", read[1]);
            Assert.Equal($"On course sound: tick, 3 of {total}", read[2]);
            Assert.Equal($"Off course sound: tick, 4 of {total}", read[3]);
            Assert.Equal($"Behind sound: knock, 5 of {total}", read[4]);
            Assert.Equal($"Hostile in a sweep: growl, 6 of {total}", read[5]);
            Assert.Equal($"Friendly in a sweep: chime, 7 of {total}", read[6]);
            Assert.Equal($"Neutral in a sweep: coo, 8 of {total}", read[7]);
            Assert.Equal($"Things in a sweep: ping, 9 of {total}", read[8]);
            Assert.Equal($"Path beacon during a sweep: off, 10 of {total}", read[9]);
            Assert.Equal($"Sound rendering: headphones, the sound library's ear data, 11 of {total}", read[10]);
            Assert.Equal($"Scenes, heading, 12 of {total}", read[11]);
            Assert.Equal($"Close, {total} of {total}", read.Last());
            Assert.Equal(ModOptions.Sections.Count, read.Count(line => line.Contains(", heading,")));
        }

        [Fact]
        public void TheHeadingKeyStepsFromSectionToSection()
        {
            Open();

            Press(Key.H);
            Assert.StartsWith("Sound, heading", LastSpoken);
            Press(Key.H);
            Assert.StartsWith("Scenes, heading", LastSpoken);
            Press(Key.H);
            Assert.StartsWith("Speech, heading", LastSpoken);
        }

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
            GoTo("Path beacon");

            Press(Key.Right);
            Assert.Equal("Path beacon: on.", LastSpoken);
            Press(Key.Right);
            Assert.Equal("Path beacon: on.", LastSpoken);
            Press(Key.Left);
            Assert.Equal("Path beacon: off.", LastSpoken);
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
            _outputOpensLater = true;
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

            foreach (System.Action<bool> whenEnded in _outputWaiting)
            {
                whenEnded(true);
            }

            Assert.Equal(new[] { _store.Get(ModOptions.BeaconOffCourseSound) }, _previews);
        }

        [Fact]
        public void AChosenSoundIsNotPlayedOnceTheScreenHasClosed()
        {
            ChooseASoundWhileTheOutputIsStillOpening();

            Press(Key.Escape);
            _outputWaiting.Single()(true);

            Assert.False(_screen.IsOpen);
            Assert.Empty(_previews);
        }

        [Fact]
        public void ASoundOutputThatDidNotOpenPlaysNothing_AndTheChoiceStillHolds()
        {
            _outputOpens = false;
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
            Assert.EndsWith("A change takes effect in the next scene. The default is off.", LastSpoken);
        }

        [Fact]
        public void AChangeThatCouldNotBeSavedSaysSo()
        {
            var failing = new SettingsStore(
                () => new ModSettings(),
                _ => throw new System.UnauthorizedAccessException("held"),
                new LogService(_logSink));
            var screen = new ModOptionsScreen(
                failing, _speech, new LogService(_logSink), _host,
                shown => _coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden));
            screen.Toggle();
            for (int i = 0; i < 2; i++)
            {
                Press(Key.Down);
            }

            Assert.StartsWith("Path beacon: off", LastSpoken);
            Press(Key.Space);

            Assert.Equal("Path beacon: on. It could not be saved and holds until the game closes.", LastSpoken);
        }

        [Fact]
        public void AValueChangedElsewhereIsReadAsItStandsNow()
        {
            // The beacon's own key switched it while the options were closed.
            Open();
            _store.Set(ModOptions.PathBeacon, "true");

            GoTo("Path beacon");

            Assert.StartsWith("Path beacon: on, ", LastSpoken);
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
    }
}
