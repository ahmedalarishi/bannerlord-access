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
    /// answered by both. The log names those beyond the catalog's own.
    /// </summary>
    public class GameKeyClashesTests
    {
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
            Assert.Contains(
                "Anywhere.Objectives on Ctrl+O and CombatHotKeyCategory Cheer in Scene both answer",
                Clashes(new KeyBindings(KeyActions.All)));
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
            Assert.DoesNotContain("Ctrl+O", line);
            Assert.EndsWith(".", line);
        }

        private static string[] Clashes(KeyBindings bindings) => GameKeyClashes.Of(bindings).Select(clash => clash.ToString()).ToArray();
    }
}
