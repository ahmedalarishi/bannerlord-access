using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game's own keys on the Controls tab (round 156, stage three of docs/INPUT-SYSTEM.md):
    /// after the mod's keys, a heading for each group of the game's tab and a row for each of its
    /// keys, in the game's words. A key chosen is changed as the game's own tab changes it, a
    /// key of the same group is swapped after a question, Backspace puts back the keyboard's
    /// default, and the row that puts every key back puts back the game's too. A Shift or a Ctrl
    /// alone is asked first, with the mod's keys held with it (round 157).
    /// </summary>
    public class ControlsTabGameKeysTests
    {
        private const string Action = "ActionCategory";

        /// <summary>The game's Backslash, a key the mod has no name for: the game's own text names it.</summary>
        private static readonly Key Backslash = Enumerable.Range(1, 200).Select(code => (Key)code).First(key => !Enum.IsDefined(typeof(Key), key));

        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();
        private readonly FakeGameKeyOptions _options;
        private readonly KeyBindings _bindings;
        private readonly KeyModes _modes = new KeyModes();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly ControlsTab _tab;
        private string? _saved;

        public ControlsTabGameKeysTests()
        {
            _options = new FakeGameKeyOptions(_game);
            _bindings = new KeyBindings(KeyActions.All, _game);
            _options.GroupNames[Action] = "Action";
            _game.KeyTexts[Key.G] = "G";
            _game.KeyTexts[Key.E] = "E";
            _game.KeyTexts[Key.V] = "V";
            _game.KeyTexts[Key.M] = "M";
            _game.KeyTexts[Key.Up] = "Up Arrow";
            _game.KeyTexts[Key.Space] = "Space";
            _game.KeyTexts[Backslash] = "\\";
            _game.KeyTexts[Key.LeftShift] = "Left Shift";
            _game.KeyTexts[Key.RightShift] = "Right Shift";
            _game.KeyTexts[Key.LeftControl] = "Left Control";
            _game.KeyTexts[Key.RightControl] = "Right Control";
            _game.KeyTexts[Key.LeftAlt] = "Left Alt";
            Listed(GameKeyId.DropWeapon, "Drop Weapon");
            Listed(GameKeyId.Kick, "Kick");
            Listed(GameKeyId.Jump, "Jump");
            _options.Add(Action, GameKeyId.SheathWeapon.Category, GameKeyId.SheathWeapon.Number, GameKeyId.SheathWeapon.Name, Backslash, "Sheath Weapon");
            _options.Descriptions[GameKeyId.DropWeapon] = "Drops the weapon in your hands.";
            _options.GroupNames["CampaignMapCategory"] = "Campaign Map";
            GameKeyId pause = GameKeyId.TimeTogglePause;
            _options.Add("CampaignMapCategory", pause.Category, pause.Number, pause.Name, pause.AtStart!.Value, "Pause");
            _input.Keyboard = _input.Keyboard.Concat(new[] { Backslash }).ToArray();
            _tab = new ControlsTab(
                _bindings, _modes, _input, _speech, new LogService(_sink), choices => _saved = KeyFile.Write(choices, KeyActions.All),
                theGames: _options, gameKeyName: id => _game.Names[id]);
        }

        private void Listed(GameKeyId id, string name) => _options.Add(Action, id.Category, id.Number, id.Name, id.AtStart!.Value, name);

        private List<string> Rows => _tab.Rows().Select(row => row.Text()).ToList();

        private PanelRow Row(string begins) => _tab.Rows().First(row => row.Text().StartsWith(begins, StringComparison.Ordinal));

        private string Activate(string begins) => Row(begins).ActivateForResult!()!;

        private string PutBack(string begins) => Row(begins).PutBack!()!;

        /// <summary>A key goes down and comes up again, with these held meanwhile: what the tab said then.</summary>
        private string Pressed(Key key, params Key[] held)
        {
            _input.Hold(held);
            _input.Press(key);
            _tab.Tick();
            _input.ReleaseAll();
            _input.Press();
            _tab.Tick();
            return _speech.Announced.Last().Text;
        }

        private string Logged => string.Join("\n", _sink.Entries.Select(entry => entry.Message));

        [Fact]
        public void TheGamesKeysComeAfterTheMods_UnderTheGamesGroups_InTheGamesWords()
        {
            List<string> rows = Rows;
            int heading = rows.IndexOf("Action, the game's keys");

            Assert.True(heading > rows.IndexOf("In a scene"), "The game's keys come after the mod's.");
            Assert.Equal(
                new[]
                {
                    "Action, the game's keys", "Drop Weapon: G", "Kick: E", "Jump: Space", "Sheath Weapon: backslash",
                    "Campaign Map, the game's keys", "Pause: Space", "Put all keys back",
                },
                rows.Skip(heading).ToArray());
        }

        /// <summary>A key that neither the game's texts nor the mod name is said by its number, and the log says so once.</summary>
        [Fact]
        public void AKeyNeitherTheGameNorTheModNames_IsSaidByItsNumber_AndLoggedOnce()
        {
            Key unnamed = Enumerable.Range(1, 200).Select(code => (Key)code).Where(key => !Enum.IsDefined(typeof(Key), key)).Skip(1).First();
            _game.Keys[GameKeyId.DropWeapon] = unnamed;

            Assert.Contains($"Drop Weapon: key {(int)unnamed}", Rows);
            Assert.Contains($"Drop Weapon: key {(int)unnamed}", Rows);
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains($"no name for the key {(int)unnamed}"));
        }

        [Fact]
        public void AGroupTheGamesTextsDoNotName_IsNamedAsTheGamesCodeNamesIt()
        {
            _options.GroupNames.Clear();

            Assert.Contains("Action Category, the game's keys", Rows);
        }

        [Fact]
        public void WithoutTheGame_TheTabHasTheModsKeysAlone()
        {
            var tab = new ControlsTab(new KeyBindings(KeyActions.All), new KeyModes(), _input, _speech, new LogService(_sink));

            Assert.DoesNotContain(tab.Rows(), row => row.Text().Contains("the game's keys"));
        }

        [Fact]
        public void AFreeKey_HoldsAtOnce_AsTheGamesOwnTabChangesIt()
        {
            Assert.Equal("Press the new key for Drop Weapon. Escape cancels.", Activate("Drop Weapon"));
            Assert.True(_modes.IsChoosingAKey);

            Assert.Equal("Drop Weapon: V.", Pressed(Key.V));
            Assert.Equal(new[] { "DropWeapon=V" }, _options.Changes);
            Assert.False(_modes.IsChoosingAKey);
            Assert.Contains("Key of the game's chosen on the Controls tab: " + GameKeyId.DropWeapon + "=V.", Logged);
        }

        [Fact]
        public void AKeyOfTheSameGroup_IsSwappedAfterAQuestion()
        {
            Activate("Drop Weapon");

            Assert.Equal("E is Kick's. Enter gives E to Drop Weapon, and Kick then has G. Escape cancels.", Pressed(Key.E));
            Assert.Empty(_options.Changes);

            Assert.Equal("Drop Weapon: E. Kick: G.", Pressed(Key.Enter));
            Assert.Equal(new[] { "DropWeapon=E", "Kick=G" }, _options.Changes);
            Assert.Contains("Drop Weapon: E", Rows);
            Assert.Contains("Kick: G", Rows);
        }

        [Fact]
        public void EscapeAtTheQuestion_ChangesNothing()
        {
            Activate("Drop Weapon");
            Pressed(Key.E);

            Assert.Equal("Cancelled. Drop Weapon: G.", Pressed(Key.Escape));
            Assert.Empty(_options.Changes);
            Assert.False(_modes.IsChoosingAKey);
        }

        [Fact]
        public void EscapeWhileItWaits_Cancels()
        {
            Activate("Drop Weapon");

            Assert.Equal("Cancelled. Drop Weapon: G.", Pressed(Key.Escape));
            Assert.Empty(_options.Changes);
        }

        [Fact]
        public void KeysOfTheModsThatWouldMeetIt_AreSaidFirst_AndThenHaveNoKey()
        {
            Activate("Drop Weapon");

            Assert.Equal(
                "M is Turn to the path's in a scene. Ctrl plus M is Path beacon's in a scene. "
                + "Enter gives M to Drop Weapon, and Turn to the path and Path beacon then have no key. Escape cancels.",
                Pressed(Key.M));
            Assert.Equal("Drop Weapon: M.", Pressed(Key.Enter));

            Assert.Empty(_bindings.Of(SceneActions.TurnToPath.Slots[0]));
            Assert.Empty(_bindings.Of(SceneActions.ToggleBeacon.Slots[0]));
            Assert.Contains("Scene.TurnToPath=", _saved);
            Assert.Contains(", which Scene.TurnToPath and Scene.ToggleBeacon lost.", Logged);
        }

        /// <summary>The key is said by the game's word for it, as the row says it, and not by the mod's beside it (round 164).</summary>
        [Fact]
        public void AFixedKeyOfTheMods_RefusesIt()
        {
            Activate("Drop Weapon");

            Assert.Equal("Up Arrow stays the key of Tilt up, in a scene.", Pressed(Key.Up));
            Assert.Empty(_options.Changes);
            Assert.False(_modes.IsChoosingAKey);
        }

        /// <summary>Round 164: where the game says "comma" for the key at M's place, as on a French keyboard, the whole question does.</summary>
        [Fact]
        public void KeysOfTheModsThatWouldMeetIt_AreSaidByTheGamesWordForTheKey()
        {
            _game.KeyTexts[Key.M] = ",";
            Activate("Drop Weapon");

            Assert.Equal(
                "Comma is Turn to the path's in a scene. Ctrl plus comma is Path beacon's in a scene. "
                + "Enter gives comma to Drop Weapon, and Turn to the path and Path beacon then have no key. Escape cancels.",
                Pressed(Key.M));
        }

        /// <summary>Round 164: the mod's keys can meet the swapped key instead of the chosen one, and then they are said with that one.</summary>
        [Fact]
        public void KeysOfTheModsThatWouldMeetTheSwappedKey_AreSaidWithThatKey()
        {
            _game.KeyTexts[Key.M] = ",";
            _game.Keys[GameKeyId.DropWeapon] = Key.M;
            Activate("Drop Weapon");

            Assert.Equal(
                "E is Kick's. Comma is Turn to the path's in a scene. Ctrl plus comma is Path beacon's in a scene. "
                + "Enter gives E to Drop Weapon, and Kick then has comma and Turn to the path and Path beacon then have no key. Escape cancels.",
                Pressed(Key.E));
        }

        [Fact]
        public void F11_IsRefused_ForTheModsOptions()
        {
            Activate("Drop Weapon");

            Assert.Equal("F11 cannot be chosen: Ctrl plus F11 stays the key of The mod's options, anywhere.", Pressed(Key.F11));
        }

        [Fact]
        public void ShiftAlone_AsksFirst_NamingTheModsKeysWithShiftThere_AndTheOtherSide()
        {
            Activate("Drop Weapon");

            Assert.Equal(
                "Left Shift is held for the mod's keys with Shift in a scene, such as Shift plus right bracket: Drop Weapon then acts with them, and Right Shift leaves it alone. Enter gives Left Shift to Drop Weapon. Escape cancels.",
                Pressed(Key.LeftShift));
            Assert.Empty(_options.Changes);

            Assert.Equal("Drop Weapon: Left Shift.", Pressed(Key.Enter));
            Assert.Equal(new[] { "DropWeapon=LeftShift" }, _options.Changes);
            Assert.Contains("Key of the game's chosen on the Controls tab: " + GameKeyId.DropWeapon + "=LeftShift, set off by Anywhere.HearingQuiz, Scene.NextCategory, ", Logged);
        }

        [Fact]
        public void RightShift_NamesLeftShiftAsTheWayAround()
        {
            Activate("Drop Weapon");

            Assert.Equal(
                "Right Shift is held for the mod's keys with Shift in a scene, such as Shift plus right bracket: Drop Weapon then acts with them, and Left Shift leaves it alone. Enter gives Right Shift to Drop Weapon. Escape cancels.",
                Pressed(Key.RightShift));
        }

        [Fact]
        public void CtrlAlone_AsksFirst_TheSameWay()
        {
            Activate("Drop Weapon");

            Assert.Equal(
                "Left Control is held for the mod's keys with Ctrl in a scene, such as Ctrl plus O: Drop Weapon then acts with them, and Right Control leaves it alone. Enter gives Left Control to Drop Weapon. Escape cancels.",
                Pressed(Key.LeftControl));
        }

        [Fact]
        public void AltAlone_HoldsAtOnce_NoKeyOfTheModsHoldsAlt()
        {
            Activate("Drop Weapon");

            Assert.Equal("Drop Weapon: Left Alt.", Pressed(Key.LeftAlt));
            Assert.Equal(new[] { "DropWeapon=LeftAlt" }, _options.Changes);
        }

        [Fact]
        public void AKeyTheGameReadsInTwoPlaces_NamesBoth()
        {
            Listed(GameKeyId.Leave, "Leave");
            Activate("Leave: ");

            Assert.Equal(
                "Left Shift is held for the mod's keys with Shift on the campaign map and in a scene, such as Shift plus right bracket: Leave then acts with them, and Right Shift leaves it alone. Enter gives Left Shift to Leave. Escape cancels.",
                Pressed(Key.LeftShift));
        }

        [Fact]
        public void AShiftAnotherOfTheGroupHas_IsSaidAsTheirs_AndThenWhatItSetsOff()
        {
            Listed(GameKeyId.Zoom, "Zoom");
            Activate("Drop Weapon");

            Assert.Equal(
                "Left Shift is Zoom's. Left Shift is held for the mod's keys with Shift in a scene, such as Shift plus right bracket: Drop Weapon then acts with them, and Right Shift leaves it alone. Enter gives Left Shift to Drop Weapon, and Zoom then has G. Escape cancels.",
                Pressed(Key.LeftShift));
        }

        [Fact]
        public void Backspace_PutsBackTheShiftAKeyStartsOn_WithoutAQuestion()
        {
            GameKeyId zoom = GameKeyId.Zoom;
            _options.GroupNames["CameraCategory"] = "Camera";
            _options.Add("CameraCategory", zoom.Category, zoom.Number, zoom.Name, zoom.AtStart!.Value, "Zoom");
            _game.Keys[zoom] = Key.V;

            Assert.Equal("Zoom: Left Shift.", PutBack("Zoom: "));
            Assert.Equal(new[] { "Zoom=LeftShift" }, _options.Changes);
        }

        [Fact]
        public void AKeyWithCtrlHeld_IsRefused()
        {
            Activate("Drop Weapon");

            Assert.Equal("Ctrl plus V cannot be chosen: the game's keys take no notice of Shift or Ctrl.", Pressed(Key.V, Key.LeftControl));
            Assert.Empty(_options.Changes);
        }

        [Fact]
        public void AKeyTheModHasNoNameFor_IsNamedByTheGame()
        {
            Activate("Kick");

            Assert.Equal("Backslash is Sheath Weapon's. Enter gives backslash to Kick, and Sheath Weapon then has E. Escape cancels.", Pressed(Backslash));
            Assert.Equal("Kick: backslash. Sheath Weapon: E.", Pressed(Key.Enter));
        }

        [Fact]
        public void AKeyNeitherNames_IsRefused()
        {
            Key nameless = Enumerable.Range(1, 200).Select(code => (Key)code).First(key => !Enum.IsDefined(typeof(Key), key) && key != Backslash);
            _input.Keyboard = _input.Keyboard.Concat(new[] { nameless }).ToArray();
            Activate("Kick");

            Assert.Equal(KeyChoiceWords.NoName, Pressed(nameless));
            Assert.Empty(_options.Changes);
        }

        [Fact]
        public void TheKeyItHasAlready_ChangesNothing()
        {
            Activate("Drop Weapon");

            Assert.Equal("Drop Weapon: G.", Pressed(Key.G));
            Assert.Empty(_options.Changes);
        }

        [Fact]
        public void TheGameRefusingTheChange_IsSaidAndLogged()
        {
            _options.RefusesChanges = true;
            Activate("Drop Weapon");

            Assert.Equal("The game did not take the key. Drop Weapon: G.", Pressed(Key.V));
            Assert.Contains(_sink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("did not take"));
        }

        [Fact]
        public void TheSwappedKeyRefused_PutsTheFirstBack()
        {
            Activate("Drop Weapon");
            Pressed(Key.E);
            _options.Refused.Add(GameKeyId.Kick);

            Assert.Equal("The game did not take the key. Drop Weapon: G.", Pressed(Key.Enter));
            Assert.Equal(new[] { "DropWeapon=E", "Kick=G", "DropWeapon=G" }, _options.Changes);
            Assert.Contains("Kick: E", Rows);
        }

        [Fact]
        public void WhileTheGamesOwnOptionsAreOpen_NoKeyOfTheGamesIsChanged()
        {
            _options.IsTheGamesScreenOpen = true;

            Assert.Equal("Close the game's own options first: their Done puts back every key they show.", Activate("Drop Weapon"));
            Assert.False(_modes.IsChoosingAKey);
            Assert.Equal("Close the game's own options first: their Done puts back every key they show.", PutBack("Drop Weapon"));
        }

        [Fact]
        public void Backspace_PutsTheKeyboardsDefaultBack()
        {
            _game.Keys[GameKeyId.DropWeapon] = Key.V;

            Assert.Equal("Drop Weapon: G.", PutBack("Drop Weapon"));
            Assert.Equal(new[] { "DropWeapon=G" }, _options.Changes);
            Assert.Equal("Drop Weapon has its default already.", PutBack("Drop Weapon"));
        }

        [Fact]
        public void Backspace_WhereAnotherOfTheGroupHasTheDefault_AsksFirst_AndSwaps()
        {
            _game.Keys[GameKeyId.DropWeapon] = Key.V;
            _game.Keys[GameKeyId.Kick] = Key.G;

            Assert.Equal("G is Kick's. Enter gives G back to Drop Weapon, and Kick then has V. Escape cancels.", PutBack("Drop Weapon"));
            Assert.True(_modes.IsChoosingAKey);
            Assert.Equal("Drop Weapon: G. Kick: V.", Pressed(Key.Enter));
        }

        [Fact]
        public void PeriodOnARowOfTheGames_ReadsTheGamesExplanation_AndTheDefault()
        {
            object? item = Row("Drop Weapon").Item?.Invoke();
            object? sheath = Row("Sheath Weapon").Item?.Invoke();
            ScreenDescriptor descriptor = ModOptionsScreen.CreateDescriptor();

            Assert.Equal("Drops the weapon in your hands. The default is G.", descriptor.ItemInspect!(item!, new LogService(_sink)));
            Assert.Equal("The default is backslash.", descriptor.ItemInspect!(sheath!, new LogService(_sink)));
        }

        /// <summary>The game's explanations often end without a period, such as Move Forward's "Up Double Press: Charge Forward" (round 156's check start).</summary>
        [Fact]
        public void PeriodOnARowOfTheGames_EndsTheGamesExplanationAsASentence()
        {
            _options.Descriptions[GameKeyId.Kick] = "Up Double Press: Charge Forward";
            object? item = Row("Kick").Item?.Invoke();

            Assert.Equal("Up Double Press: Charge Forward. The default is E.", ModOptionsScreen.CreateDescriptor().ItemInspect!(item!, new LogService(_sink)));
        }

        [Fact]
        public void PuttingEveryKeyBack_PutsTheGamesKeyboardKeysBackToo()
        {
            _game.Keys[GameKeyId.DropWeapon] = Key.V;
            _game.Keys[GameKeyId.Kick] = Key.G;

            Assert.Equal(KeyChoiceWords.PutAllQuestion, Activate("Put all keys back"));
            Assert.Equal(KeyChoiceWords.AllPutBack, Pressed(Key.Enter));

            Assert.Equal(new[] { "DropWeapon=G", "Kick=E" }, _options.Changes);
            Assert.Contains("Every key put back on the Controls tab: 0 choices dropped, 2 of the game's keys put back.", Logged);
            Assert.Equal(KeyChoiceWords.AllAtTheirDefaults, Activate("Put all keys back"));
        }

        [Fact]
        public void PuttingEveryKeyBack_WhileTheGamesOptionsAreOpen_LeavesTheGamesKeys()
        {
            _bindings.Choose(KeyChoices.None.With(SceneActions.NextTarget.Slots[0], Key.V));
            _game.Keys[GameKeyId.DropWeapon] = Key.N;
            _options.IsTheGamesScreenOpen = true;

            Activate("Put all keys back");

            Assert.Equal(GameKeyChoiceWords.TheGamesKeysStay, Pressed(Key.Enter));
            Assert.Empty(_options.Changes);
            Assert.Equal(0, _bindings.Choices.Count);
        }
    }
}
