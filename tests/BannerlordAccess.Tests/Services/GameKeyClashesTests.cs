using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Where the mod's keys as they are now meet what the game reads (round 153): a key the
    /// mod takes there takes the game's press with it, and a key it leaves to the game is
    /// answered by both. A key of the game's on a Shift or a Ctrl alone is set off by the mod's
    /// keys held with it (round 157). The log names those beyond the catalog's own.
    /// </summary>
    public class GameKeyClashesTests
    {
        /// <summary>One of the meetings of the catalog's own keys, which the log leaves out.</summary>
        private const string KnownMeeting = "Smithy.MainRow on Shift+Enter and GenericPanelGameKeyCategory Confirm in Smithy both answer";

        [Fact]
        public void A_key_a_player_chose_where_the_game_reads_it_takes_the_games_press()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(SceneActions.NextTarget.Slots[0], Key.G));

            Assert.Contains("Scene.NextTarget on G takes CombatHotKeyCategory DropWeapon in Scene", Clashes(bindings));
        }

        [Fact]
        public void A_key_the_mod_leaves_to_the_game_is_answered_by_both()
        {
            Assert.Contains(KnownMeeting, Clashes(new KeyBindings(KeyActions.All)));
        }

        /// <summary>Round 155, the owner's answer to Q82: the taunt wheel, on O, opened with the mod's Ctrl plus O.</summary>
        [Fact]
        public void A_key_the_mod_takes_with_Ctrl_meets_the_games_plain_key_no_more()
        {
            Assert.DoesNotContain(
                Clashes(new KeyBindings(KeyActions.All)),
                clash => clash.StartsWith("Anywhere.Objectives on", StringComparison.Ordinal));
        }

        [Fact]
        public void A_key_taken_in_a_mode_takes_the_games_press_there_and_is_answered_by_both_outside_it()
        {
            string[] clashes = Clashes(new KeyBindings(KeyActions.All));

            Assert.Contains("Scene.PickUp on P takes GenericCampaignPanelsGameKeyCategory PartyWindow in Scene, in the Combat mode", clashes);
            Assert.Contains("Scene.PickUp on P and GenericCampaignPanelsGameKeyCategory PartyWindow in Scene both answer, outside the Combat mode", clashes);
        }

        [Fact]
        public void A_key_the_mod_leaves_to_the_game_takes_nothing_from_it_whatever_is_held()
        {
            // A plain key of the mod's that names no mode: the filter never takes it, so the
            // game hears every press of it, also while nothing is held that the game needs.
            KeyAction plain = new KeyActionList(KeyPlace.Scene).Mod("Plain", "Plain", "A plain key on the game's G.", Key.G);

            string[] clashes = Clashes(new KeyBindings(new[] { plain }));

            Assert.Equal(new[] { "Scene.Plain on G and CombatHotKeyCategory DropWeapon in Scene both answer" }, clashes);
        }

        [Fact]
        public void A_key_held_with_what_keeps_the_game_from_acting_is_answered_by_the_mod_alone()
        {
            // On the map the game leaves its panel keys while Shift or Ctrl is down
            // (MapScreen.TickNavigationInput, read from the game's code, v1.5.7): Ctrl plus I
            // opens no inventory there. Without Ctrl, I is answered by both.
            var map = new KeyActionList(KeyPlace.Map);
            KeyAction withCtrl = map.Mod("WithCtrl", "With Ctrl", "Ctrl plus the game's I.", KeyChord.Ctrl(Key.I));
            KeyAction plain = map.Mod("Plain", "Plain", "The game's I alone.", Key.I);

            Assert.Empty(Clashes(new KeyBindings(new[] { withCtrl })));
            Assert.Equal(
                new[] { "Map.Plain on I and GenericCampaignPanelsGameKeyCategory InventoryWindow in Map both answer" },
                Clashes(new KeyBindings(new[] { plain })));
        }

        [Fact]
        public void The_log_names_only_the_meetings_beyond_the_catalogs_own_with_the_games_keys_read_live()
        {
            var game = new FakeGameKeyBindings();
            var bindings = new KeyBindings(KeyActions.All, game);

            Assert.Equal(GameKeyClashes.Opening + " none.", GameKeyClashes.Line(bindings));

            game.Keys[GameKeyId.Cheer] = Key.M;
            string line = GameKeyClashes.Line(bindings);

            Assert.StartsWith(GameKeyClashes.Opening + " Scene.", line);
            Assert.Contains("on M and CombatHotKeyCategory Cheer in Scene both answer", line);
            Assert.Contains(KnownMeeting, Clashes(bindings));
            Assert.DoesNotContain(KnownMeeting, line);
            Assert.EndsWith(".", line);
        }

        [Fact]
        public void A_game_key_on_a_Shift_alone_is_set_off_by_the_mods_keys_with_Shift_where_the_game_reads_it()
        {
            // The game's keys take no notice of what is held, and the mod never takes a Shift
            // from the game: a key of the game's on Left Shift acts whenever Left Shift goes
            // down, also for a key of the mod's (Q97, round 157).
            var game = new FakeGameKeyBindings();
            game.Keys[GameKeyId.DropWeapon] = Key.LeftShift;

            string[] clashes = ClashesOf("DropWeapon", new KeyBindings(KeyActions.All, game));

            Assert.Contains("Scene.SweepEnemies on Shift+Slash holds LeftShift, which sets off CombatHotKeyCategory DropWeapon in Scene", clashes);
            Assert.Contains("Anywhere.HearingQuiz on Ctrl+Shift+F11 holds LeftShift, which sets off CombatHotKeyCategory DropWeapon in Scene", clashes);
            Assert.DoesNotContain(clashes, clash => clash.StartsWith("Scene.ToggleBeacon", StringComparison.Ordinal));
            Assert.DoesNotContain(clashes, clash => clash.StartsWith("Map.", StringComparison.Ordinal));
        }

        [Fact]
        public void A_game_key_on_a_Ctrl_alone_is_set_off_by_the_mods_keys_with_Ctrl_on_the_side_it_is()
        {
            var game = new FakeGameKeyBindings();
            game.Keys[GameKeyId.DropWeapon] = Key.RightControl;

            string[] clashes = ClashesOf("DropWeapon", new KeyBindings(KeyActions.All, game));

            Assert.Contains("Scene.ToggleBeacon on Ctrl+M holds RightControl, which sets off CombatHotKeyCategory DropWeapon in Scene", clashes);
            Assert.DoesNotContain(clashes, clash => clash.StartsWith("Scene.SweepEnemies", StringComparison.Ordinal));
        }

        [Fact]
        public void A_game_key_on_an_Alt_alone_is_set_off_by_nothing_No_key_of_the_mods_holds_Alt()
        {
            var game = new FakeGameKeyBindings();
            game.Keys[GameKeyId.DropWeapon] = Key.LeftAlt;

            Assert.Empty(ClashesOf("DropWeapon", new KeyBindings(KeyActions.All, game)));
        }

        [Fact]
        public void A_game_key_that_rests_while_its_Shift_is_held_is_set_off_by_nothing()
        {
            // On the map the game leaves its panel keys while Shift or Ctrl is down
            // (MapScreen.TickNavigationInput, read from the game's code, v1.5.7): on Left Shift
            // the inventory opens there at no time. The map camera's speed, on Left Shift as it
            // starts, rests under nothing.
            var game = new FakeGameKeyBindings();
            game.Keys[GameKeyId.InventoryWindow] = Key.LeftShift;
            KeyAction withShift = new KeyActionList(KeyPlace.Map).Mod("WithShift", "With Shift", "Shift plus K.", KeyChord.Shift(Key.K));

            Assert.Equal(
                new[] { "Map.WithShift on Shift+K holds LeftShift, which sets off MapHotKeyCategory MapFastMove in Map" },
                Clashes(new KeyBindings(new[] { withShift }, game)));
        }

        [Fact]
        public void The_log_names_a_key_of_the_games_moved_onto_a_Shift()
        {
            var game = new FakeGameKeyBindings();
            var bindings = new KeyBindings(KeyActions.All, game);
            game.Keys[GameKeyId.DropWeapon] = Key.LeftShift;

            string line = GameKeyClashes.Line(bindings);

            Assert.Contains("Scene.SweepEnemies on Shift+Slash holds LeftShift, which sets off CombatHotKeyCategory DropWeapon in Scene", line);
            Assert.DoesNotContain("CombatHotKeyCategory Zoom", line);
        }

        /// <summary>The meetings with one key of the game's.</summary>
        private static string[] ClashesOf(string gameKey, KeyBindings bindings) =>
            Clashes(bindings).Where(clash => clash.Contains("Category " + gameKey + " in ")).ToArray();

        private static string[] Clashes(KeyBindings bindings) => GameKeyClashes.Of(bindings).Select(clash => clash.ToString()).ToArray();
    }
}
