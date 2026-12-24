using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The trade screen's colour cues in words (round 86). The game colours a price
    /// by SPItemVM.ProfitType (decompile-verified v1.4.8): on the merchant's side it
    /// compares this town's price factor for the item's category with the average the
    /// player has seen (green = cheaper than usual here), on the player's side the
    /// sale price with what the player paid (green = a profit). Both need Trade perks
    /// (Appraiser or Whole Seller for your items, Caravan Master or Market Dealer for
    /// theirs); without them the game shows no colour and ProfitType stays zero, so
    /// nothing is spoken either — parity holds by construction.
    /// </summary>
    public static class TradeWords
    {
        /// <summary>The spoken cue for a ProfitType value; null for the uncoloured default.</summary>
        public static string? DescribeProfit(int profitType, bool theirSide)
        {
            switch (profitType)
            {
                case 2:
                    return theirSide ? "very cheap here" : "sells at a big profit";
                case 1:
                    return theirSide ? "cheap here" : "sells at a profit";
                case -1:
                    return theirSide ? "expensive here" : "sells at a loss";
                case -2:
                    return theirSide ? "very expensive here" : "sells at a big loss";
                default:
                    return null;
            }
        }

        /// <summary>
        /// The game's trade-rumor filter (ItemMenuVM.SetMerchandiseComponentTooltip): a
        /// rumor is worth telling when buying there is at least a tenth cheaper than
        /// buying here.
        /// </summary>
        public static bool IsCheaperToBuyThere(int rumorBuyPrice, int buyPriceHere)
        {
            return rumorBuyPrice < 0.9f * buyPriceHere;
        }

        /// <summary>...or when selling there pays at least a tenth more than selling here.</summary>
        public static bool SellsHigherThere(int rumorSellPrice, int sellPriceHere)
        {
            return rumorSellPrice > 1.1f * sellPriceHere;
        }

        /// <summary>
        /// What Period says on an item of the inventory and trade screen (rounds 86, 137 and 167):
        /// what its hover popup shows, the stats first, then the words of the small pictures on its
        /// card, and then the trade rumors. Each may be missing; null when all are.
        /// </summary>
        public static string? ItemPopup(string? stats, IEnumerable<string?> pictures, string? rumors)
        {
            string line = Sentences.Join(new[] { stats ?? string.Empty, Pictures(pictures, stats), rumors ?? string.Empty });
            return line.Length == 0 ? null : line;
        }

        /// <summary>
        /// The pictures' words in the card's order, without those that the numbers have said already,
        /// such as "Polearm" after "Type: Polearm" (round 167). The words themselves are compared, so
        /// that no list of ours has to follow the game's. A picture begins with a large letter where a
        /// number may have a small one: "Una mano" and "Arma a una mano", in Spanish.
        /// </summary>
        private static string Pictures(IEnumerable<string?> pictures, string? stats)
        {
            string numbers = WithoutTheName(stats ?? string.Empty);
            var left = new List<string>();
            foreach (string? picture in pictures)
            {
                string words = SentenceMarks.TrimFullStops(picture ?? string.Empty, ' ');
                if (words.Length > 0 && !NameMention.IsIn(numbers, words, StringComparison.OrdinalIgnoreCase))
                {
                    left.Add(words);
                }
            }

            return string.Join(", ", left);
        }

        /// <summary>An item's numbers alone. Its name stands before them, and a player may name a weapon of their own as they like.</summary>
        private static string WithoutTheName(string stats)
        {
            int end = stats.IndexOf(". ", StringComparison.Ordinal);
            return end < 0 ? string.Empty : stats.Substring(end);
        }

        /// <summary>
        /// The item popup's "Trade Rumors" in one line: each of the game's rumor texts a
        /// sentence of its own, without a full stop at its end, the game's own in Japanese too
        /// (round 132), in the order given. A blank one is left out; null when none is left.
        /// </summary>
        public static string? Rumors(IEnumerable<string?> texts)
        {
            var lines = new List<string>();
            foreach (string? text in texts)
            {
                if (!string.IsNullOrWhiteSpace(text))
                {
                    lines.Add(SentenceMarks.TrimFullStops(text!, ' '));
                }
            }

            return lines.Count == 0 ? null : "Trade rumors: " + string.Join(". ", lines);
        }
    }
}
