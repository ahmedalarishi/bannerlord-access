using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What the game reads where a player can change the mod's keys (round 153), read from the
    /// game's code, v1.5.7: where each read stands, whether the game acts on a press with what
    /// is held, whether a key the mod takes takes the game's press, and the key the game binds
    /// at each question.
    /// </summary>
    public class GameKeyReadsTests
    {
        [Theory]
        [InlineData("Map", "MapTimeTogglePause MapTimeStop MapRotateLeft MapMoveUp PartyMoveUp QuickSave InventoryWindow FacegenWindow Leave InitiateAllChat")]
        [InlineData("Scene", "Up DropWeapon Cheer Kick EquipWeapon1 MissionScreenHotkeyCameraZoomIn ViewOrders SelectOrder1 SelectOrderReturn EveryoneHear Group7Hear PartyWindow ManageFleetWindow EquipmentSwitch")]
        [InlineData("Smithy", "Copy Paste SwitchToPreviousTab SwitchToNextTab Confirm")]
        [InlineData("Screen", "Confirm SwitchToPreviousTab SwitchToNextTab TakeAll GiveAll CharacterWindow PartyWindow")]
        public void Each_place_has_what_the_game_reads_there(string place, string names)
        {
            string[] read = GameKeyReads.Where(Place(place)).Select(each => each.Name).ToArray();

            Assert.All(names.Split(' '), name => Assert.Contains(name, read));
        }

        [Fact]
        public void The_map_reads_no_key_for_the_fleet_and_a_scene_none_for_the_face_generator()
        {
            Assert.DoesNotContain(GameKeyReads.Where(KeyPlace.Map), read => read.Name == "ManageFleetWindow");
            Assert.DoesNotContain(GameKeyReads.Where(KeyPlace.Scene), read => read.Name == "FacegenWindow");
        }

        [Fact]
        public void A_key_that_works_anywhere_meets_what_the_game_reads_in_every_place_and_on_its_screens()
        {
            var anywhere = GameKeyReads.Where(KeyPlace.Anywhere);

            foreach (KeyPlace place in new[] { KeyPlace.Map, KeyPlace.Scene, KeyPlace.Smithy, KeyPlace.Screen })
            {
                Assert.NotEmpty(GameKeyReads.Where(place));
                Assert.All(GameKeyReads.Where(place), read => Assert.Contains(read, anywhere));
            }

            var bindings = new KeyBindings(KeyActions.All);
            Assert.Equal(anywhere.Count, anywhere.Select(read => read + " " + read.KeyNow(bindings)).Distinct().Count());
        }

        [Theory]
        [InlineData("Scene", "DropWeapon", "", true)]
        [InlineData("Scene", "DropWeapon", "Shift", true)]
        [InlineData("Scene", "DropWeapon", "Ctrl Shift", true)]
        [InlineData("Map", "InventoryWindow", "", true)]
        [InlineData("Map", "InventoryWindow", "Shift", false)]
        [InlineData("Map", "InventoryWindow", "Ctrl", false)]
        [InlineData("Scene", "PartyWindow", "Shift", true)]
        [InlineData("Scene", "PartyWindow", "Ctrl", false)]
        [InlineData("Smithy", "Copy", "", false)]
        [InlineData("Smithy", "Copy", "Ctrl", true)]
        [InlineData("Smithy", "Copy", "Ctrl Shift", true)]
        public void The_game_acts_on_its_key_whatever_is_held_unless_its_read_looks_at_Shift_or_Ctrl(string place, string name, string held, bool acts)
        {
            Assert.Equal(acts, Read(place, name).ActsWith(Modifiers(held)));
        }

        [Theory]
        [InlineData("Scene", "DropWeapon", "G", true)]
        [InlineData("Scene", "DropWeapon", "Only G", true)]
        [InlineData("Scene", "DropWeapon", "Ctrl+G", false)]
        [InlineData("Scene", "DropWeapon", "Shift+G", false)]
        [InlineData("Scene", "DropWeapon", "H", false)]
        [InlineData("Smithy", "Copy", "C", true)]
        [InlineData("Smithy", "Copy", "Ctrl+C", true)]
        [InlineData("Smithy", "Copy", "Only C", false)]
        [InlineData("Smithy", "Copy", "Shift+C", false)]
        public void A_key_the_mod_takes_takes_the_games_press_where_it_is_met_by_what_the_game_wants_held(string place, string name, string claimed, bool takes)
        {
            var bindings = new KeyBindings(KeyActions.All);
            GameKeyRead read = Read(place, name);

            Assert.Equal(takes, read.IsTakenBy(KeyChord.TakenIn(KeyMode.Always, Chord(claimed)), bindings));
        }

        [Fact]
        public void A_game_key_is_read_on_the_key_the_game_binds_at_each_question_and_a_hot_key_on_its_own()
        {
            var game = new FakeGameKeyBindings();
            var bindings = new KeyBindings(KeyActions.All, game);
            GameKeyRead drop = Read("Scene", "DropWeapon");

            Assert.Equal(Key.G, drop.KeyNow(bindings));
            game.Keys[GameKeyId.DropWeapon] = Key.H;
            Assert.Equal(Key.H, drop.KeyNow(bindings));
            Assert.True(drop.IsTakenBy(KeyChord.TakenIn(KeyMode.Always, Key.H), bindings));
            game.Keys[GameKeyId.DropWeapon] = null;
            Assert.Null(drop.KeyNow(bindings));
            Assert.Equal(Key.Q, Read("Smithy", "SwitchToPreviousTab").KeyNow(bindings));
        }

        [Fact]
        public void Every_key_of_the_games_in_the_catalog_is_one_the_game_reads_where_its_action_works()
        {
            var keysOfTheGames = KeyActions.All
                .SelectMany(action => action.Defaults.Where(chord => chord.GameKey != null).Select(chord => (action.Place, GameKey: chord.GameKey!.Value)))
                .ToList();

            Assert.NotEmpty(keysOfTheGames);
            Assert.All(keysOfTheGames, each => Assert.Contains(GameKeyReads.Where(each.Place), read => read.GameKey == each.GameKey));
        }

        /// <summary>
        /// The catalog's own keys against the table, with the game's keys where they start:
        /// each meeting known stands here, with why, and a new one fails.
        /// </summary>
        [Fact]
        public void The_catalogs_own_keys_meet_the_games_only_where_known()
        {
            Assert.Equal(Known, GameKeyClashes.Of(new KeyBindings(KeyActions.All)).Select(clash => clash.ToString()));
        }

        /// <summary>Where the catalog's own keys meet the game's, in the catalog's order.</summary>
        private static readonly string[] Known =
        {
            // Found in round 153: in a scene the game's taunt wheel reads O whatever is held, so
            // it opens while Ctrl plus O is down. Q82 asks the owner whether the mod takes it.
            "Anywhere.Objectives on Ctrl+O and CombatHotKeyCategory Cheer in Scene both answer",

            // Q97, round 157: the map camera's speed and the camera's zoom start on Left Shift,
            // which the mod never takes from the game. They act while Left Shift is held for
            // these keys, the camera alone, and Right Shift leaves them alone.
            "Anywhere.HearingQuiz on Ctrl+Shift+F11 holds LeftShift, which sets off MapHotKeyCategory MapFastMove in Map",
            "Anywhere.HearingQuiz on Ctrl+Shift+F11 holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",

            // The game's Enter does nothing in the smithy the mod narrates: SmithyEnterPatch, by
            // the owner's answer of round 122.
            "Smithy.MainRow on Shift+Enter and GenericPanelGameKeyCategory Confirm in Smithy both answer",
            "Smithy.MainRow on Shift+NumpadEnter and GenericPanelGameKeyCategory Confirm in Smithy both answer",

            // Q97: the map camera's speed on Left Shift.
            "Map.NextCategory on Shift+CloseBraces holds LeftShift, which sets off MapHotKeyCategory MapFastMove in Map",
            "Map.PreviousCategory on Shift+OpenBraces holds LeftShift, which sets off MapHotKeyCategory MapFastMove in Map",
            "Map.ClickUnderTheCamera on Shift+G holds LeftShift, which sets off MapHotKeyCategory MapFastMove in Map",

            // Q97: the camera's zoom on Left Shift.
            "Scene.NextCategory on Shift+CloseBraces holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",
            "Scene.PreviousCategory on Shift+OpenBraces holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",
            "Scene.ChooseTracked on Shift+EqualsSign holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",
            "Scene.SweepEnemies on Shift+Slash holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",

            // Ruling 148: in the combat mode P and B are the mod's alone; outside it they do what
            // they did before, and the game may act on them too.
            "Scene.PickUp on P takes GenericCampaignPanelsGameKeyCategory PartyWindow in Scene, in the Combat mode",
            "Scene.PickUp on P and GenericCampaignPanelsGameKeyCategory PartyWindow in Scene both answer, outside the Combat mode",
            "Scene.NextWeapon on B takes GenericCampaignPanelsGameKeyCategory BannerWindow in Scene, in the Combat mode",
            "Scene.NextWeapon on B and GenericCampaignPanelsGameKeyCategory BannerWindow in Scene both answer, outside the Combat mode",

            // Q97: the camera's zoom on Left Shift.
            "Scene.FinerView on Shift+Left holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",
            "Scene.FinerView on Shift+Right holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",
            "Scene.FinerView on Shift+Up holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",
            "Scene.FinerView on Shift+Down holds LeftShift, which sets off CombatHotKeyCategory Zoom in Scene",

            // Ruling 148: in the combat mode J, K, L and I are the fight's alone, and outside it
            // the game's alone.
            "Scene.SwingLeft on J takes GenericCampaignPanelsGameKeyCategory QuestsWindow in Scene, in the Combat mode",
            "Scene.SwingRight on L takes GenericCampaignPanelsGameKeyCategory ClanWindow in Scene, in the Combat mode",
            "Scene.Overhead on I takes GenericCampaignPanelsGameKeyCategory InventoryWindow in Scene, in the Combat mode",
            "Scene.Thrust on K takes GenericCampaignPanelsGameKeyCategory KingdomWindow in Scene, in the Combat mode",
        };

        private static KeyPlace Place(string id) => KeyPlace.All.Single(place => place.Id == id);

        private static GameKeyRead Read(string place, string name) =>
            GameKeyReads.Where(Place(place)).First(read => read.Place == Place(place) && read.Name == name);

        private static KeyModifiers Modifiers(string held) =>
            (held.Contains("Ctrl") ? KeyModifiers.Ctrl : KeyModifiers.None) | (held.Contains("Shift") ? KeyModifiers.Shift : KeyModifiers.None);

        /// <summary>A chord as it is written down: "Ctrl+G", or "Only G" for G with nothing held.</summary>
        private static KeyChord Chord(string written)
        {
            if (written.StartsWith("Only ", StringComparison.Ordinal))
            {
                return KeyChord.Only((Key)Enum.Parse(typeof(Key), written.Substring(5)));
            }

            string[] parts = written.Split('+');
            return new KeyChord((Key)Enum.Parse(typeof(Key), parts.Last()), Modifiers(written));
        }
    }
}
