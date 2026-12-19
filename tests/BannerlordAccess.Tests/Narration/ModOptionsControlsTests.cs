using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The Controls tab of the mod's options screen (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): a row for each key a player can change, under the place where it
    /// works, and the keys that act only in a mode under that mode. A row says the key it has
    /// now, and Period what it does and which key it starts with.
    /// </summary>
    public class ModOptionsControlsTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly KeyBindings _bindings = new KeyBindings(KeyActions.All);
        private readonly KeyModes _modes = new KeyModes();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly ModOptionsScreen _screen;
        private readonly ModOptionsHotkeys _optionKeys;
        private string _file = string.Empty;

        public ModOptionsControlsTests()
        {
            var log = new LogService(_logSink);
            _registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());
            _coordinator = new NarrationCoordinator(_speech, _registry, log);
            _keys = KeyTables.Navigation(_coordinator, _input, _bindings, _modes);
            var store = new SettingsStore(ModOptions.All, () => ModSettings.Parse(_file), settings => _file = settings.Serialize(), log);
            _screen = new ModOptionsScreen(
                store,
                new ControlsTab(_bindings),
                _speech,
                log,
                _host,
                shown => _coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                isOnTop: () => _coordinator.IsOnTop(_screen!));
            _optionKeys = KeyTables.ModOptions(_input, _screen, _bindings, _modes);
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
            _input.Press();
            Frame();
            _input.ReleaseAll();
        }

        private string LastSpoken => _speech.Announced.Last().Text;

        /// <summary>The options screen, turned to its Controls tab.</summary>
        private void OpenTheControls()
        {
            Press(Key.F11, Key.LeftControl);
            for (int presses = 0; !LastSpoken.StartsWith("Controls tab"); presses++)
            {
                Assert.True(presses < ModOptions.Tabs.Count, "No Controls tab. The last line: " + LastSpoken);
                Press(Key.Tab);
            }
        }

        /// <summary>Down from where the cursor stands until the row that begins with these words is read.</summary>
        private void GoTo(string rowBegins)
        {
            for (int presses = 0; presses < 80; presses++)
            {
                Press(Key.Down);
                if (LastSpoken.StartsWith(rowBegins))
                {
                    return;
                }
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

        [Fact]
        public void TheControlsTabComesAfterSpeech_ItsRowsAreTheKeysAPlayerCanChange_UnderTheirPlacesAndTheCombatMode()
        {
            OpenTheControls();

            string[] rows =
            {
                "Controls tab, 4 of 5",
                "Anywhere, heading",
                "Objectives and hints: Ctrl plus O",
                "Sound check: F11",
                "Hearing quiz: Ctrl plus Shift plus F11",
                "In the smithy, heading",
                "Forge, smelt or refine: Shift plus Enter or Shift plus Numpad Enter",
                "On the campaign map, heading",
                "Date and time: F1",
                "Gold, party and speed: F2",
                "Where you are: F3",
                "Your character: F4",
                "Next destination: right bracket",
                "Previous destination: left bracket",
                "Next category: Shift plus right bracket",
                "Previous category: Shift plus left bracket",
                "Repeat the destination: M",
                "Travel: G",
                "Click under the camera: Shift plus G",
                "Camera to your party: Home",
                "Details of the spot: Period",
                "Zoom in: PageUp",
                "Zoom out: PageDown",
                "In a scene, heading",
                "Next target: right bracket",
                "Previous target: left bracket",
                "Next category: Shift plus right bracket",
                "Previous category: Shift plus left bracket",
                "Turn to the path: M",
                "Path beacon: Ctrl plus M",
                "Face the target: Comma",
                "Repeat the directions: Period",
                "Track the target: Equals",
                "Choose the tracked target: Shift plus Equals",
                "Sweep: Slash",
                "Sweep of enemies: Shift plus Slash",
                "Next thing in reach: Apostrophe",
                "Previous thing in reach: Semicolon",
                "Pick up: P",
                "Next weapon: B",
                "What you hold: Q",
                "Swing left: Numpad 7",
                "Swing right: Numpad 9",
                "Overhead strike: Numpad 8",
                "Thrust: Numpad 5",
                "Block: Numpad 0",
                "Combat mode: Ctrl plus Tilde",
                "In the combat mode, heading",
                "Swing left: J",
                "Swing right: L",
                "Overhead strike: I",
                "Thrust: K",
                "Block: H",
                "Close",
            };
            Assert.Equal(rows.Select((row, index) => $"{row}, {index + 1} of {rows.Length}"), RowsOfTheTab());
        }

        [Fact]
        public void EveryKeyAPlayerCanChangeHasItsRow_AndNoOtherKeyHasOne()
        {
            OpenTheControls();
            List<string> rows = RowsOfTheTab();

            KeySlot[] slots = KeyActions.All.SelectMany(action => action.Slots).ToArray();
            Assert.All(slots, slot => Assert.Equal(
                slots.Count(other => other.Action.Name == slot.Action.Name),
                rows.Count(row => row.StartsWith(slot.Action.Name + ": "))));
            Assert.Equal(slots.Length, rows.Count(row => !row.Contains(", heading, ") && !row.StartsWith("Controls tab") && !row.StartsWith("Close")));
        }

        [Fact]
        public void PeriodOnAKeysRow_SaysWhatItDoes_AndTheKeyItStartsWith()
        {
            OpenTheControls();
            GoTo("Next target");

            Press(Key.Period);

            Assert.Equal("Chooses the next thing to walk to in the category, the nearest first. The default is right bracket.", LastSpoken);
        }

        [Fact]
        public void PeriodOnAKeyOfTheCombatMode_SaysItsOwnDefault()
        {
            OpenTheControls();
            GoTo("In the combat mode");
            GoTo("Thrust");

            Press(Key.Period);

            Assert.Equal("Thrusts. Held, the key winds it up, and letting go strikes. A ranged weapon is drawn and shot the same way. The default is K.", LastSpoken);
        }

        [Fact]
        public void ARowSaysTheKeyAPlayerChose_OrThatItHasNone()
        {
            _bindings.Choose(KeyChoices.None
                .With(SceneActions.NextTarget.Slots[0], Key.K)
                .WithNoKey(SceneActions.TurnToPath.Slots[0])
                .With(SceneActions.Thrust.Slots[0], new KeyChord(Key.U, KeyModifiers.Shift)));
            OpenTheControls();
            List<string> rows = RowsOfTheTab();

            Assert.Contains(rows, row => row.StartsWith("Next target: K, "));
            Assert.Contains(rows, row => row.StartsWith("Turn to the path: no key, "));
            Assert.Contains(rows, row => row.StartsWith("Thrust: Shift plus U, "));
            Assert.Contains(rows, row => row.StartsWith("Thrust: Numpad 5, "));
        }

        [Fact]
        public void OpenedOnTheControlsTab_ItsKeysAreSaid()
        {
            OpenTheControls();
            Press(Key.F11, Key.LeftControl);

            Press(Key.F11, Key.LeftControl);

            Assert.Equal(
                "Bannerlord Access options. Controls tab, 4 of 5. Tab switches tabs. Up and Down move through the keys, "
                + "H jumps to the next heading. Period explains the key. Escape closes.",
                LastSpoken);
        }
    }
}
