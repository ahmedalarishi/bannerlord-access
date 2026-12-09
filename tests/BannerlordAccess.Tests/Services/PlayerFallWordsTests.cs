using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What the player hears when their own character leaves a scene (round 129). The game
    /// reports every agent that leaves with a state, and only two of them are a fall. A
    /// session's log showed "You are struck down." at each start of an arena's practice
    /// round, where the game only swaps the player's character for a new one.
    /// </summary>
    public class PlayerFallWordsTests
    {
        [Fact]
        public void A_character_the_game_takes_out_without_a_fall_is_not_spoken_of()
        {
            Assert.Null(PlayerFallWords.Line(PlayerRemoval.NoFall, null));
        }

        [Fact]
        public void No_fall_stays_unspoken_even_when_the_game_names_someone_with_it()
        {
            Assert.Null(PlayerFallWords.Line(PlayerRemoval.NoFall, "Vlandian Crossbowman"));
        }

        [Theory]
        [InlineData(PlayerRemoval.Unconscious, "You are knocked unconscious.")]
        [InlineData(PlayerRemoval.Killed, "You are struck down.")]
        public void A_fall_is_said_in_its_own_words(PlayerRemoval removal, string expected)
        {
            Assert.Equal(expected, PlayerFallWords.Line(removal, null));
        }

        [Theory]
        [InlineData(PlayerRemoval.Unconscious, "You are knocked unconscious. By Vlandian Crossbowman.")]
        [InlineData(PlayerRemoval.Killed, "You are struck down. By Vlandian Crossbowman.")]
        public void A_fall_names_who_did_it(PlayerRemoval removal, string expected)
        {
            Assert.Equal(expected, PlayerFallWords.Line(removal, "Vlandian Crossbowman"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void A_name_that_is_empty_is_left_out(string by)
        {
            Assert.Equal("You are struck down.", PlayerFallWords.Line(PlayerRemoval.Killed, by));
        }
    }
}
