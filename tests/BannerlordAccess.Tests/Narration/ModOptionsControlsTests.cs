using System;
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
    ///
    /// Enter or Space on a row waits for the new key, which counts once every key is up again,
    /// and no other key of the mod acts meanwhile. Escape cancels. A key that another action has,
    /// or that the game reads where the action works, is said before it holds, and Enter or
    /// Escape decides: the owner's word. Backspace puts a row's default back, with the same
    /// question where another action has that key now, and the row before Close puts every key
    /// back, once Enter says so. Every change is kept in keys.txt at once.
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
        private readonly OwnScreenHotkeys _optionKeys;
        private string _file = string.Empty;

        /// <summary>keys.txt as the tab last wrote it; null before it wrote it.</summary>
        private string? _saved;

        /// <summary>Whether the drive refuses keys.txt.</summary>
        private bool _saveFails;

        public ModOptionsControlsTests()
        {
            var log = new LogService(_logSink);
            _registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());
            _coordinator = new NarrationCoordinator(_speech, _registry, log);
            _keys = KeyTables.Navigation(_coordinator, _input, _bindings, _modes);
            var store = new SettingsStore(ModOptions.All, () => ModSettings.Parse(_file), settings => _file = settings.Serialize(), log);
            _screen = new ModOptionsScreen(
                store,
                new ControlsTab(_bindings, _modes, _input, _speech, log, Save),
                _speech,
                log,
                _host,
                shown => _coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                isOnTop: () => _coordinator.IsOnTop(_screen!));
            _optionKeys = KeyTables.ModOptions(_input, _screen, _bindings, _modes);
        }

        /// <summary>What the tab keeps in keys.txt, as the file would hold it; or the drive's refusal.</summary>
        private void Save(KeyChoices choices)
        {
            if (_saveFails)
            {
                throw new System.IO.IOException("The drive is gone.");
            }

            _saved = KeyFile.Write(choices, KeyActions.All);
        }

        /// <summary>One frame of the game: the screen keys, then the options screen's own.</summary>
        private void Frame()
        {
            _keys.Tick(1f / 60f);
            _optionKeys.Tick();
            _screen.Tick();
        }

        /// <summary>A key goes down in one frame and comes up in the next, with the modifiers held meanwhile, which are up in a frame after.</summary>
        private void Press(Key key, params Key[] held)
        {
            _input.Hold(held);
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
            _input.ReleaseAll();
            if (held.Length > 0)
            {
                Frame();
            }
        }

        private string LastSpoken => _speech.Announced.Last().Text;

        private List<string> SpokenSince(int count) => _speech.Announced.Skip(count).Select(line => line.Text).ToList();

        /// <summary>The keys of the slot now, as they are written down.</summary>
        private string KeysOf(KeySlot slot) => string.Join(", ", _bindings.Of(slot));

        /// <summary>The Controls tab open on the row that begins with these words, waiting for a key after Enter.</summary>
        private void ChooseFor(string rowBegins)
        {
            OpenTheControls();
            GoTo(rowBegins);
            Press(Key.Enter);
        }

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
                "Details: Period",
                "Encyclopedia page: Ctrl plus Period",
                "Zoom in: PageUp",
                "Zoom out: PageDown",
                "Notices: Slash",
                "Turn to the map: Shift plus Tab",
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
                "Put all keys back",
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
            Assert.Equal(slots.Length, rows.Count(row => !row.Contains(", heading, ") && !row.StartsWith("Controls tab") && !row.StartsWith("Put all keys back") && !row.StartsWith("Close")));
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
                + "H jumps to the next heading. Enter or Space chooses a new key. Backspace puts the default back. Period explains the key. "
                + "Escape closes.",
                LastSpoken);
        }

        [Fact]
        public void TurnedTo_TheTabSaysHowAKeyIsChosen()
        {
            Press(Key.F11, Key.LeftControl);
            Press(Key.Tab);
            Press(Key.Tab);
            int spoken = _speech.Announced.Count;

            Press(Key.Tab);

            Assert.Equal(new[] { "Controls tab, 4 of 5. Enter or Space chooses a new key." }, SpokenSince(spoken));
        }

        // ---- choosing a key ------------------------------------------------------------------------

        [Fact]
        public void EnterOnARow_AsksForTheNewKey_AndOneNobodyHasHoldsOnceEveryKeyIsUp()
        {
            ChooseFor("Next target");
            Assert.Equal("Press the new key for Next target. Escape cancels.", LastSpoken);
            int spoken = _speech.Announced.Count;

            _input.Press(Key.F10);
            Frame();
            Assert.Empty(SpokenSince(spoken));
            _input.Press();
            Frame();

            Assert.Equal(new[] { "Next target: F10." }, SpokenSince(spoken));
            Assert.Equal("F10", KeysOf(SceneActions.NextTarget.Slots[0]));
            Press(Key.Up);
            Press(Key.Down);
            Assert.StartsWith("Next target: F10, ", LastSpoken);
        }

        [Fact]
        public void SpaceOnARowAsksToo_AndTheSpaceThatAskedIsNoChoice()
        {
            OpenTheControls();
            GoTo("Next target");

            Press(Key.Space);
            Assert.Equal("Press the new key for Next target. Escape cancels.", LastSpoken);
            Press(Key.F10);

            Assert.Equal("Next target: F10.", LastSpoken);
        }

        [Fact]
        public void AKeyWithShiftOrCtrlHeld_IsChosenWithThem_AndCountsOnceAllAreUp()
        {
            ChooseFor("Next target");
            int spoken = _speech.Announced.Count;

            _input.Hold(Key.LeftControl);
            _input.Press(Key.LeftControl);
            Frame();
            _input.Press(Key.F10);
            Frame();
            _input.Press();
            Frame();
            Assert.Empty(SpokenSince(spoken));
            _input.LetGo(Key.LeftControl);
            _input.Press();
            Frame();

            Assert.Equal(new[] { "Next target: Ctrl plus F10." }, SpokenSince(spoken));
            Assert.Equal("Ctrl+F10", KeysOf(SceneActions.NextTarget.Slots[0]));
        }

        [Fact]
        public void WhileItWaits_NoOtherKeyOfTheModActs_NotEvenTheOnesThatCloseTheScreen()
        {
            ChooseFor("Next target");
            Assert.True(_modes.IsChoosingAKey);

            Press(Key.F11, Key.LeftControl);

            Assert.True(_screen.IsOpen);
            Assert.Equal("Ctrl plus F11 cannot be chosen: the mod never keeps it from the game.", LastSpoken);
            Assert.False(_modes.IsChoosingAKey);
            Press(Key.Period);
            Assert.StartsWith("Chooses the next thing to walk to", LastSpoken);
        }

        [Fact]
        public void EscapeCancels_TheScreenStaysOpen_AndTheKeyIsAsItWas()
        {
            ChooseFor("Next target");

            Press(Key.Escape);

            Assert.Equal("Cancelled. Next target: right bracket.", LastSpoken);
            Assert.True(_screen.IsOpen);
            Assert.False(_modes.IsChoosingAKey);
            Assert.Equal(0, _bindings.Choices.Count);
            Press(Key.Escape);
            Assert.False(_screen.IsOpen);
        }

        [Fact]
        public void AKeyThatStaysAsItIs_IsRefused_AndYouHearWhoseItIs()
        {
            ChooseFor("Next target");

            Press(Key.Down);

            Assert.Equal("Down stays the key of Tilt down, in a scene.", LastSpoken);
            Assert.Equal(0, _bindings.Choices.Count);
        }

        [Fact]
        public void AKeyOfTheMenusIsRefusedForTheMap_ForItsKeysWorkOverItsMenusToo()
        {
            ChooseFor("Travel");

            Press(Key.Enter);

            Assert.Equal("Enter stays the key of Confirm, on any menu or screen.", LastSpoken);
        }

        [Theory]
        [InlineData("F11", "F11")]
        [InlineData("LeftShift", "Shift")]
        [InlineData("RightControl", "Ctrl")]
        [InlineData("LeftAlt", "Alt")]
        public void AKeyTheModNeverKeepsFromTheGame_IsRefused(string pressed, string said)
        {
            ChooseFor("Next target");

            Press((Key)System.Enum.Parse(typeof(Key), pressed));

            Assert.Equal(said + " cannot be chosen: the mod never keeps it from the game.", LastSpoken);
            Assert.Equal(0, _bindings.Choices.Count);
        }

        [Fact]
        public void AKeyTheModHasNoNameFor_IsRefused()
        {
            var insert = (Key)210;
            _input.Keyboard = _input.Keyboard.Concat(new[] { insert }).ToArray();
            ChooseFor("Next target");

            Press(insert);

            Assert.Equal("The mod has no name for that key, and cannot take it.", LastSpoken);
            Assert.Equal(0, _bindings.Choices.Count);
        }

        [Fact]
        public void AKeyAnotherActionHas_IsSaidFirst_AndEnterGivesIt_SoThatTheOtherHasNone()
        {
            ChooseFor("Next target");

            Press(Key.M);
            Assert.Equal("M is Turn to the path's. Enter gives it to Next target, and Turn to the path then has no key. Escape cancels.", LastSpoken);
            Assert.True(_modes.IsChoosingAKey);
            Press(Key.Enter);

            Assert.Equal("Next target: M.", LastSpoken);
            Assert.False(_modes.IsChoosingAKey);
            Assert.Equal("M", KeysOf(SceneActions.NextTarget.Slots[0]));
            Assert.Equal(string.Empty, KeysOf(SceneActions.TurnToPath.Slots[0]));
            Assert.Contains(RowsOfTheTab(), row => row.StartsWith("Turn to the path: no key, "));
        }

        [Fact]
        public void AtTheQuestion_EscapeLeavesBothAsTheyWere()
        {
            ChooseFor("Next target");
            Press(Key.M);

            Press(Key.Escape);

            Assert.Equal("Cancelled. Next target: right bracket.", LastSpoken);
            Assert.Equal("M", KeysOf(SceneActions.TurnToPath.Slots[0]));
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void AtTheQuestion_AnotherKeySaysItAgain()
        {
            ChooseFor("Next target");
            Press(Key.M);
            string question = LastSpoken;

            Press(Key.Down);

            Assert.Equal(question, LastSpoken);
            Assert.True(_modes.IsChoosingAKey);
            Press(Key.Enter);
            Assert.Equal("Next target: M.", LastSpoken);
        }

        [Fact]
        public void AKeyTheGameReadsWhereTheActionWorks_IsSaidWithWhatTheGameLoses_AndEnterTakesItFromTheGame()
        {
            ChooseFor("Next target");

            Press(Key.G);
            Assert.Equal(
                "G is the game's in a scene, for Drop Weapon. Enter gives it to Next target, and the game's Drop Weapon then has no key there, "
                + "until the game's own options give it one. Escape cancels.",
                LastSpoken);
            Press(Key.Enter);

            Assert.Equal("Next target: G.", LastSpoken);
            Assert.Equal("G", KeysOf(SceneActions.NextTarget.Slots[0]));
        }

        [Fact]
        public void AKeyOfTheCombatMode_IsAskedForInItsMode_AndHoldsThereAlone()
        {
            OpenTheControls();
            GoTo("In the combat mode");
            GoTo("Thrust");

            Press(Key.Enter);
            Assert.Equal("Press the new key for Thrust, in the combat mode. Escape cancels.", LastSpoken);
            Press(Key.F10);

            Assert.Equal("Thrust: F10.", LastSpoken);
            KeyChord held = _bindings.Of(SceneActions.Thrust.Slots[0]).Single();
            Assert.Equal(Key.F10, held.Key);
            Assert.Equal(KeyMode.Combat, held.Mode);
            Assert.True(held.RestsOutsideItsMode);
        }

        [Fact]
        public void ItsOwnKeyAgain_PutsItBack()
        {
            ChooseFor("Next target");
            Press(Key.F10);
            Press(Key.Enter);

            Press(Key.CloseBraces);

            Assert.Equal("Next target: right bracket.", LastSpoken);
            Assert.Equal(0, _bindings.Choices.Count);
        }

        [Fact]
        public void TheScreenClosedWhileItWaits_EveryKeyActsAgain()
        {
            ChooseFor("Next target");

            _host.Lose = true;
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_modes.IsChoosingAKey);
        }

        [Fact]
        public void ASentenceThatBeginsWithASign_BeginsWithACapital()
        {
            ChooseFor("Turn to the path");

            Press(Key.CloseBraces);

            Assert.Equal(
                "Right bracket is Next target's. Enter gives it to Turn to the path, and Next target then has no key. Escape cancels.", LastSpoken);
        }

        // ---- putting keys back -----------------------------------------------------------------------

        [Fact]
        public void BackspaceOnAKeysRow_PutsItsDefaultBack()
        {
            ChooseFor("Next target");
            Press(Key.F10);

            Press(Key.BackSpace);

            Assert.Equal("Next target: right bracket.", LastSpoken);
            Assert.Equal(0, _bindings.Choices.Count);
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Key put back on the Controls tab: Scene.NextTarget.");
        }

        [Fact]
        public void BackspaceOnARowThatHasItsDefault_SaysSo()
        {
            OpenTheControls();
            GoTo("Next target");

            Press(Key.BackSpace);

            Assert.Equal("Next target has its default already.", LastSpoken);
            Assert.False(_modes.IsChoosingAKey);
        }

        [Fact]
        public void BackspaceWhereAnotherHasTheDefaultNow_AsksFirst_AndEnterTakesItBack()
        {
            ChooseFor("Turn to the path");
            Press(Key.CloseBraces);
            Press(Key.Enter);
            Press(Key.Home);
            GoTo("Next target: no key");

            Press(Key.BackSpace);
            Assert.Equal(
                "Right bracket is Turn to the path's. Enter gives it back to Next target, and Turn to the path then has no key. Escape cancels.",
                LastSpoken);
            Press(Key.Enter);

            Assert.Equal("Next target: right bracket.", LastSpoken);
            Assert.Equal("CloseBraces", KeysOf(SceneActions.NextTarget.Slots[0]));
            Assert.Equal(string.Empty, KeysOf(SceneActions.TurnToPath.Slots[0]));
        }

        [Fact]
        public void BackspaceWhereAnotherHasTheDefaultNow_EscapeLeavesBothAsTheyWere()
        {
            ChooseFor("Turn to the path");
            Press(Key.CloseBraces);
            Press(Key.Enter);
            Press(Key.Home);
            GoTo("Next target: no key");
            Press(Key.BackSpace);

            Press(Key.Escape);

            Assert.Equal("Cancelled. Next target: no key.", LastSpoken);
            Assert.Equal("CloseBraces", KeysOf(SceneActions.TurnToPath.Slots[0]));
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void BackspaceOnAHeadingOrOnTheLastRows_SaysNothing()
        {
            OpenTheControls();
            foreach (string row in new[] { "In a scene", "Put all keys back", "Close" })
            {
                GoTo(row);
                int spoken = _speech.Announced.Count;

                Press(Key.BackSpace);

                Assert.Equal(spoken, _speech.Announced.Count);
            }
        }

        [Fact]
        public void PutAllKeysBack_AsksFirst_AndEnterPutsEveryKeyBack()
        {
            ChooseFor("Next target");
            Press(Key.F10);
            GoTo("Put all keys back");

            Press(Key.Space);
            Assert.Equal("Enter puts every key back to its default. Escape cancels.", LastSpoken);
            Assert.True(_modes.IsChoosingAKey);
            Press(Key.Enter);

            Assert.Equal("Every key has its default again.", LastSpoken);
            Assert.Equal(0, _bindings.Choices.Count);
            Assert.False(_modes.IsChoosingAKey);
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void PutAllKeysBack_EscapeCancels()
        {
            ChooseFor("Next target");
            Press(Key.F10);
            GoTo("Put all keys back");
            Press(Key.Enter);

            Press(Key.Escape);

            Assert.Equal("Cancelled.", LastSpoken);
            Assert.Equal(1, _bindings.Choices.Count);
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void PutAllKeysBack_WithEveryKeyAtItsDefault_SaysSo()
        {
            OpenTheControls();
            GoTo("Put all keys back");

            Press(Key.Space);

            Assert.Equal("Every key has its default already.", LastSpoken);
            Assert.False(_modes.IsChoosingAKey);
        }

        // ---- keys.txt ----------------------------------------------------------------------------------

        [Fact]
        public void EveryChange_IsKeptInKeysTxt()
        {
            ChooseFor("Next target");
            Press(Key.F10);
            Assert.Contains("Scene.NextTarget=F10", _saved);

            Press(Key.BackSpace);
            Assert.DoesNotContain("Scene.NextTarget", _saved);
            Press(Key.Enter);
            Press(Key.F10);
            Assert.Contains("Scene.NextTarget=F10", _saved);
            GoTo("Put all keys back");
            Press(Key.Enter);
            Press(Key.Enter);

            Assert.DoesNotContain("Scene.", _saved);
        }

        [Fact]
        public void AKeyKeysTxtCannotKeep_HoldsTillTheGameCloses_AndTheAnswerSaysSo()
        {
            _saveFails = true;
            ChooseFor("Next target");

            Press(Key.F10);

            Assert.Equal("Next target: F10. keys.txt could not be saved; this holds until the game closes.", LastSpoken);
            Assert.Equal("F10", KeysOf(SceneActions.NextTarget.Slots[0]));
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.StartsWith("keys.txt could not be written", StringComparison.Ordinal));
        }

        [Fact]
        public void AtTheQuestion_Escape_GivesEveryKeyBack()
        {
            ChooseFor("Next target");
            Press(Key.M);
            Assert.True(_modes.IsChoosingAKey);

            Press(Key.Escape);

            Assert.Equal("Cancelled. Next target: right bracket.", LastSpoken);
            Assert.False(_modes.IsChoosingAKey);
            Press(Key.Period);
            Assert.StartsWith("Chooses the next thing to walk to", LastSpoken);
        }

        /// <summary>Enter and Escape answer whatever is held with them: they are the screens' own.</summary>
        [Fact]
        public void EnterAndEscape_AnswerWithShiftOrCtrlHeld()
        {
            ChooseFor("Next target");
            Press(Key.Escape, Key.LeftControl);
            Assert.Equal("Cancelled. Next target: right bracket.", LastSpoken);

            Press(Key.Enter);
            Press(Key.M);
            Press(Key.Enter, Key.LeftShift);

            Assert.Equal("Next target: M.", LastSpoken);
        }

        [Fact]
        public void AKeyThatAKeyOfTheCombatModeHas_IsSaidWithThatMode()
        {
            ChooseFor("Next target");

            Press(Key.H);

            Assert.Equal("H is Block's, in the combat mode. Enter gives it to Next target, and Block then has no key. Escape cancels.", LastSpoken);
        }

        [Fact]
        public void AKeyTheGameReadsInAScene_ChosenForAKeyOfTheCombatMode_IsTakenFromTheGameInThatModeAlone()
        {
            OpenTheControls();
            GoTo("In the combat mode");
            GoTo("Thrust");
            Press(Key.Enter);

            Press(Key.G);

            Assert.Equal(
                "G is the game's in a scene, for Drop Weapon. Enter gives it to Thrust, and the game's Drop Weapon then has no key "
                + "in the combat mode, until the game's own options give it one. Escape cancels.",
                LastSpoken);
        }

        [Fact]
        public void AKeyThatAnotherActionAndTheGameBothHave_NamesThemBoth()
        {
            _bindings.Choose(KeyChoices.None.With(SceneActions.TurnToPath.Slots[0], Key.G));
            ChooseFor("Next target");

            Press(Key.G);

            Assert.Equal(
                "G is Turn to the path's and the game's in a scene, for Drop Weapon. Enter gives it to Next target, and Turn to the path "
                + "and the game's Drop Weapon then have no key there, until the game's own options give it one. Escape cancels.",
                LastSpoken);
        }

        /// <summary>The keys never stay at rest: a fault while a key is judged is logged and said, and every key acts again.</summary>
        [Fact]
        public void AFaultWhileAKeyIsJudged_IsLoggedAndSaid_AndEveryKeyActsAgain()
        {
            var modes = new KeyModes();
            var input = new FakeInputSource();
            var speech = new FakeScreenReader();
            var sink = new FakeLogSink();
            var tab = new ControlsTab(
                new KeyBindings(KeyActions.All), modes, input, speech, new LogService(sink), gameName: read => throw new InvalidOperationException("planted"));
            PanelRow row = tab.Rows().First(each => ReferenceEquals(each.Item?.Invoke(), SceneActions.NextTarget.Slots[0]));
            row.ActivateForResult!();
            Assert.True(modes.IsChoosingAKey);

            input.Press(Key.G);
            tab.Tick();
            input.Press();
            tab.Tick();

            Assert.Equal("The key could not be chosen.", speech.Announced.Last().Text);
            Assert.False(modes.IsChoosingAKey);
            Assert.False(tab.IsChoosing);
            Assert.Contains(sink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.StartsWith("A key of the Controls tab could not be chosen", StringComparison.Ordinal));
        }
    }
}
