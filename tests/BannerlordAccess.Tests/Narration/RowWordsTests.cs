using BannerlordAccess.Narration;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The words a row is built from, in English (round 129). A reason that holds nothing is
    /// no reason: the row is plainly disabled, never "disabled:" with nothing after the colon.
    /// </summary>
    public class RowWordsTests
    {
        [Theory]
        [InlineData(null, "disabled")]
        [InlineData("", "disabled")]
        [InlineData("   ", "disabled")]
        [InlineData("No save yet.", "disabled: No save yet")]
        [InlineData("No save yet. ", "disabled: No save yet")]
        public void Disabled_SaysTheGameReason_WhereItGivesOne(string? reason, string expected)
        {
            Assert.Equal(expected, RowWords.Disabled(reason));
        }

        /// <summary>
        /// Round 132: the game's Japanese and Chinese end the reason in their own full stop,
        /// which goes as a period does. One inside the reason stays.
        /// </summary>
        [Theory]
        [InlineData(NoSavedGames + FullStop, "disabled: " + NoSavedGames)]
        [InlineData(NoSavedGames + FullStop + " ", "disabled: " + NoSavedGames)]
        [InlineData(NotStrongEnough + FullStop, "disabled: " + NotStrongEnough)]
        public void Disabled_TakesTheGamesOwnFullStopOffItsReason(string reason, string expected)
        {
            Assert.Equal(expected, RowWords.Disabled(reason));
        }

        [Fact]
        public void APlace_IsItsNumber_OfTheTotal()
        {
            Assert.Equal("3 of 7", RowWords.Position(3, 7));
        }
    }
}
