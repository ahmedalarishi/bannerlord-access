using System;

namespace BannerlordAccess.Services
{
    /// <summary>What the mod says of the player's siege (round 158).</summary>
    internal static class SiegeWords
    {
        /// <summary>
        /// How far the camp is, behind the game's own title for it: "Building Siege Camp: 40%.".
        /// The screen draws a bar without a number. Nothing says 100 while it is being built.
        /// </summary>
        internal static string CampBeingBuilt(string title, float progress) =>
            $"{title}: {Math.Max(0, Math.Min(99, (int)Math.Round(progress * 100, MidpointRounding.AwayFromZero)))}%.";
    }
}
