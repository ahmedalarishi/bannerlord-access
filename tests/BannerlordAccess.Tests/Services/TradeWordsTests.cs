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
        /// Period on an item of the inventory and trade screen (rounds 86, 137 and 167): what its card
        /// shows, the numbers first, then the words of its small pictures, then the trade rumors, each
        /// alone where the others are missing, and nothing where all are.
        /// </summary>
        [Theory]
        [InlineData("Armwraps. Arm Armor: 3", "Civillian|Stealth", null, "Armwraps. Arm Armor: 3. Civillian, Stealth")]
        [InlineData("Cheese. Food", "Civillian|Consumable", CanBuyCheese, "Cheese. Food. Civillian, Consumable. " + CanBuyCheese)]
        [InlineData("Cheese. Food", "", CanBuyCheese, "Cheese. Food. " + CanBuyCheese)]
        [InlineData("Armwraps. Arm Armor: 3", "", null, "Armwraps. Arm Armor: 3")]
        [InlineData(null, "Civillian|Consumable", CanBuyCheese, "Civillian, Consumable. " + CanBuyCheese)]
        [InlineData(null, "Civillian", null, "Civillian")]
        [InlineData(null, "", CanBuyCheese, CanBuyCheese)]
        [InlineData(null, "", null, null)]
        public void ThePopupReadsItsNumbers_ThenItsPictures_ThenItsRumors(string? stats, string pictures, string? rumors, string? expected)
        {
            Assert.Equal(expected, TradeWords.ItemPopup(stats, Pictures(pictures), rumors));
        }

        /// <summary>
        /// What the numbers have said in the same words is not said again as a picture (round 167).
        /// The words are the game's own, v1.5.7: a lance's kind is the whole value, a sword's hand a
        /// part of one, and in Spanish that part has a small letter. An arrow's numbers do not name
        /// the bow, nor a cheese's "Food" the word on its picture.
        /// </summary>
        [Theory]
        [InlineData("Courser Lance. Type: Polearm. Handling: 48. Braceable", "Polearm|Can't be used with Shields|Braceable", "Can't be used with Shields")]
        [InlineData("Spatha. Type: One Handed Weapon. Class: One Handed Sword", "Civillian|One Handed", "Civillian")]
        [InlineData("Luxury Kaftan. Item Properties: Female Only. Armor Tier: 1", "Civillian|Female Only", "Civillian")]
        [InlineData("Espada. Tipo: Arma a una mano. Clase: Espada a una mano", "Civil|Una mano", "Civil")]
        [InlineData("Bodkin Arrows. Type: Arrows. Class: Arrow", "Bow", "Bow")]
        [InlineData("Cheese. Type: Goods. Food", "Civillian|Consumable", "Civillian, Consumable")]
        public void WhatTheNumbersHaveSaid_IsNotSaidAgainAsAPicture(string stats, string pictures, string left)
        {
            Assert.Equal($"{stats}. {left}", TradeWords.ItemPopup(stats, Pictures(pictures), rumors: null));
        }

        /// <summary>Where the numbers have said every one of them, the line goes on without a gap.</summary>
        [Fact]
        public void WhereNoPictureIsLeft_TheLineGoesOnWithTheRumors()
        {
            Assert.Equal(
                "Spatha. Type: One Handed Weapon. " + CanBuyCheese,
                TradeWords.ItemPopup("Spatha. Type: One Handed Weapon", new[] { "One Handed" }, CanBuyCheese));
        }

        /// <summary>
        /// A word inside a longer one is not that word: "Female Only" does not say "Male Only". And a
        /// name says nothing of the thing: a player gives a weapon of their own any name they like.
        /// </summary>
        [Theory]
        [InlineData("Kaftan. Item Properties: Female Only", "Male Only")]
        [InlineData("Stealth. Type: One Handed Weapon", "Stealth")]
        [InlineData("Stealth", "Stealth")]
        public void OnlyTheNumbersOwnWholeWords_Count(string stats, string picture)
        {
            Assert.Equal($"{stats}. {picture}", TradeWords.ItemPopup(stats, new[] { picture }, rumors: null));
        }

        /// <summary>
        /// Some languages of the game's end such a text in a full stop, Japanese in its own and
        /// German in a plain one (v1.5.7). It goes, since the line goes on. An empty text adds nothing.
        /// </summary>
        [Fact]
        public void APicturesWordsLoseTheirFullStop_AndABlankOneIsLeftOut()
        {
            Assert.Equal(
                $"{CantReloadOnHorseback}, Zum Transport von Waren, {GermanSlaughter}. {CanBuyCheese}",
                TradeWords.ItemPopup(
                    stats: null,
                    new[] { CantReloadOnHorseback + FullStop, " ", "Zum Transport von Waren", null, GermanSlaughter + "." },
                    CanBuyCheese));
        }

        private const string CanBuyCheese = "Trade rumors: Can buy at Sargot for: 35";

        /// <summary>"Can be slaughtered for meat and hide", in German; the game ends it in a period.</summary>
        private const string GermanSlaughter = "Kann geschlachtet werden, um Fleisch und Felle zu erhalten";

        private static string[] Pictures(string words) => words.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries);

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
