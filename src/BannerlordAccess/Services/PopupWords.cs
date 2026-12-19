namespace BannerlordAccess.Services
{
    /// <summary>What the mod says of a popup by itself (round 154).</summary>
    internal static class PopupWords
    {
        /// <summary>A popup that the game shut before any key reached it: its name, and that it closed ("Governor closed.").</summary>
        internal static string ClosedByTheGame(string popup) => $"{popup} closed.";
    }
}
