using BannerlordAccess.Narration;
using Xunit;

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

        [Fact]
        public void APlace_IsItsNumber_OfTheTotal()
        {
            Assert.Equal("3 of 7", RowWords.Position(3, 7));
        }
    }
}
