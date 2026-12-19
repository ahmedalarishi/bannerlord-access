using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The log's line for the key of the game's read at the main menu (round 153).</summary>
    public class GameKeyCheckTests
    {
        [Fact]
        public void A_key_read_says_where_the_game_binds_it()
        {
            Assert.Equal(
                "The game's keys are read: CombatHotKeyCategory 22 is on G.",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: true, Key.G));
        }

        [Fact]
        public void A_key_bound_to_nothing_says_so()
        {
            Assert.Equal(
                "The game's keys are read: CombatHotKeyCategory 22 is on no key.",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: true, bound: null));
        }

        [Fact]
        public void A_key_that_could_not_be_read_says_what_follows()
        {
            Assert.Equal(
                "The game's keys could not be read, CombatHotKeyCategory 22 the first: the mod's answers to them stay on the keys they start with.",
                GameKeyCheck.Line(GameKeyId.DropWeapon, read: false, bound: null));
        }
    }
}
