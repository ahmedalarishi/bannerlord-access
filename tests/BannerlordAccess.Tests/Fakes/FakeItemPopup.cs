using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The item popup of the inventory, trade and barter screens as the tests set it: each row's stats and trade rumors.</summary>
    public sealed class FakeItemPopup : IItemPopup
    {
        /// <summary>The stats of each row; a row not in it has none.</summary>
        public readonly Dictionary<object, string> StatsOf = new Dictionary<object, string>();

        /// <summary>What was asked for its stats, in order.</summary>
        public readonly List<object> Asked = new List<object>();

        /// <summary>The trade rumors of each row; a row not in it has none.</summary>
        public readonly Dictionary<object, string> RumorsOf = new Dictionary<object, string>();

        public string? Stats(object itemRow)
        {
            Asked.Add(itemRow);
            return StatsOf.TryGetValue(itemRow, out string? stats) ? stats : null;
        }

        public string? TradeRumors(object itemRow) => RumorsOf.TryGetValue(itemRow, out string? rumors) ? rumors : null;
    }
}
