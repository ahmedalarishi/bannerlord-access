using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The popup of a troop as the tests set it, and the game's English for a notable who likes the player too little (module_strings.xml, v1.5.7).</summary>
    public sealed class FakeTroopPopup : ITroopPopup
    {
        /// <summary>What the popup of each troop says; a troop not in it has none.</summary>
        public readonly Dictionary<object, string> StatsOf = new Dictionary<object, string>();

        public string? Stats(object? troop) => troop != null && StatsOf.TryGetValue(troop, out string? stats) ? stats : null;

        public string? TooLittleRelation(int have, int need) =>
            $"You don't have a high enough relation to acquire this troop. \nYou have {have}. You need {need}.";
    }
}
