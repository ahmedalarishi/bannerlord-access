using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod says about parties that come into sight on the campaign map (round 158, the
    /// owner's word). Short, the distinguishing word first: the brackets have the troops and the way
    /// there. "Hostile" is the word a party's row has for an enemy.
    /// </summary>
    internal static class SightWords
    {
        /// <param name="names">Those that came at the same time. One is said by its name, more by their number.</param>
        public static string InSight(IReadOnlyList<string> names, bool hostile)
        {
            if (names.Count == 1)
            {
                return hostile ? $"Hostile {names[0]} in sight." : $"{names[0]} in sight.";
            }

            return hostile ? $"{names.Count} hostile parties in sight." : $"{names.Count} parties in sight.";
        }

        /// <summary>The party the player follows, lost: "Temion's Party out of sight."</summary>
        public static string OutOfSight(string name) => $"{name} out of sight.";
    }
}
