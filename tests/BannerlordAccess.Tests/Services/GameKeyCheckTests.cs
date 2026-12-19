using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The log's line for the key of the game's read at the main menu (round 153).</summary>
    public class GameKeyCheckTests
    {
        [Fact]
        public void A_key_read_says_where_the_game_binds_it_and_what_the_games_texts_call_it()
        {
            Assert.Equal(
                "The game's keys are read: CombatHotKeyCategory 22 is on G; the game's texts name it \"Drop Weapon\".",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: true, Key.G, name: "Drop Weapon"));
        }

        [Fact]
        public void A_key_bound_to_nothing_says_so()
        {
            Assert.Equal(
                "The game's keys are read: CombatHotKeyCategory 22 is on no key; the game's texts name it \"Drop Weapon\".",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: true, bound: null, name: "Drop Weapon"));
        }

        /// <summary>Round 153: the check start sees where the game's texts lost the name, as after an update that renamed one.</summary>
        [Fact]
        public void A_key_the_games_texts_do_not_name_says_so()
        {
            Assert.Equal(
                "The game's keys are read: CombatHotKeyCategory 22 is on G; the game's texts have no name for it.",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: true, Key.G, name: null));
        }

        [Fact]
        public void A_key_that_could_not_be_read_says_what_follows()
        {
            Assert.Equal(
                "The game's keys could not be read, CombatHotKeyCategory 22 the first: the mod's answers to them stay on the keys they start with.",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: false, bound: null, name: null));
        }
    }
}
