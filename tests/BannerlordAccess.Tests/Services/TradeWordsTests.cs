using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The trade screen's colour cues in words (round 86): the game's ProfitType on
    /// each side, and its rumor filter thresholds.
    /// </summary>
    public class TradeWordsTests
    {
        [Theory]
        [InlineData(2, true, "very cheap here")]
        [InlineData(1, true, "cheap here")]
        [InlineData(-1, true, "expensive here")]
        [InlineData(-2, true, "very expensive here")]
        [InlineData(2, false, "sells at a big profit")]
        [InlineData(1, false, "sells at a profit")]
        [InlineData(-1, false, "sells at a loss")]
        [InlineData(-2, false, "sells at a big loss")]
        public void EachColourHasItsWord(int profitType, bool theirSide, string expected)
        {
            Assert.Equal(expected, TradeWords.DescribeProfit(profitType, theirSide));
        }

        [Fact]
        public void TheUncolouredDefaultStaysSilent()
        {
            Assert.Null(TradeWords.DescribeProfit(0, theirSide: true));
            Assert.Null(TradeWords.DescribeProfit(0, theirSide: false));
            Assert.Null(TradeWords.DescribeProfit(7, theirSide: true));
        }

        [Fact]
        public void ARumorSpeaksOnlyWhenItBeatsThisMarketByATenth()
        {
            // Buying here costs 100: a rumor must offer under 90.
            Assert.True(TradeWords.IsCheaperToBuyThere(89, 100));
            Assert.False(TradeWords.IsCheaperToBuyThere(90, 100));
            // Selling here pays 100: a rumor must pay over 110.
            Assert.True(TradeWords.SellsHigherThere(111, 100));
            Assert.False(TradeWords.SellsHigherThere(110, 100));
        }
    }
}
