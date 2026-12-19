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
