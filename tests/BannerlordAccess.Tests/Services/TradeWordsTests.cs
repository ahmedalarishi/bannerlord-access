using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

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

        /// <summary>
        /// The item popup's "Trade Rumors" section in one line: each of the game's rumor texts
        /// ("Can sell at {SETTLEMENT_NAME} for: {SELL_PRICE}", v1.5.7) a sentence of its own, in
        /// the order given, without a period at its end; a blank one left out; none, nothing.
        /// </summary>
        [Fact]
        public void TheRumorsReadAsOneLine_EachASentenceWithoutItsPeriod()
        {
            Assert.Equal(
                "Trade rumors: Can sell at Sargot for: 120. Can buy at Sargot for: 80",
                TradeWords.Rumors(new[] { "Can sell at Sargot for: 120", "Can buy at Sargot for: 80" }));
            Assert.Equal(
                "Trade rumors: Can sell at Sargot for: 120",
                TradeWords.Rumors(new[] { "Can sell at Sargot for: 120. ", " ", null }));
            Assert.Null(TradeWords.Rumors(new string?[0]));
        }

        /// <summary>
        /// Period on an item of the inventory and trade screen (rounds 86 and 137): what its hover
        /// popup shows, the stats first and then the trade rumors, each alone where the other is
        /// missing, and nothing where both are.
        /// </summary>
        [Theory]
        [InlineData("Leather Cap. Head Armor: 9", "Trade rumors: Can sell at Sargot for: 120", "Leather Cap. Head Armor: 9. Trade rumors: Can sell at Sargot for: 120")]
        [InlineData("Leather Cap. Head Armor: 9", null, "Leather Cap. Head Armor: 9")]
        [InlineData(null, "Trade rumors: Can sell at Sargot for: 120", "Trade rumors: Can sell at Sargot for: 120")]
        [InlineData(null, null, null)]
        public void ThePopupReadsItsStatsThenItsRumors(string? stats, string? rumors, string? expected)
        {
            Assert.Equal(expected, TradeWords.ItemPopup(stats, rumors));
        }

        /// <summary>
        /// Round 132: the game's Japanese ends a rumor to sell in its own full stop, which goes as
        /// a period does before the next rumor; a rumor to buy has none.
        /// </summary>
        [Fact]
        public void ARumorInJapanese_LosesTheGamesOwnFullStop()
        {
            Assert.Equal(
                "Trade rumors: " + CanSellAtSargot + ". " + CanBuyAtSargot,
                TradeWords.Rumors(new[] { CanSellAtSargot + FullStop, CanBuyAtSargot }));
        }
    }
}
