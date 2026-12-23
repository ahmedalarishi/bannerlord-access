using System;

namespace BannerlordAccess.Services
{
    /// <summary>What the mod says of the player's siege (round 158).</summary>
    internal static class SiegeWords
    {
        /// <summary>By itself, once the camp is built.</summary>
        internal const string CampReady = "Siege camp ready.";

        /// <summary>The same where the player commands and has put no engine on a place (round 163).</summary>
        internal const string CampReadyWithoutAnEngine = CampReady + " No siege engine chosen.";

        /// <summary>By itself, once an engine of the player's side is built, by the game's name of its kind: "Battering Ram ready.".</summary>
        internal static string EngineReady(string name) => $"{name} ready.";

        /// <summary>
        /// How far the camp is, behind the game's own title for it: "Building Siege Camp: 40%.".
        /// The screen draws a bar without a number. Nothing says 100 while it is being built.
        /// </summary>
        internal static string CampBeingBuilt(string title, float progress) =>
            $"{title}: {Math.Max(0, Math.Min(99, (int)Math.Round(progress * 100, MidpointRounding.AwayFromZero)))}%.";
    }
}
