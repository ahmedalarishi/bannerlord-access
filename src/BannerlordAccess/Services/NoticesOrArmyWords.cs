namespace BannerlordAccess.Services
{
    /// <summary>
    /// The words for the short list that Slash opens while the player is in an army (round 160, the
    /// owner's choice): the map's notices, and the army's panel. Pure, with tests.
    /// </summary>
    internal static class NoticesOrArmyWords
    {
        /// <summary>The list's name.</summary>
        internal const string List = "Notices or army";

        internal const string Hint = "Up and Down browse, Space opens. Escape closes.";

        /// <summary>The row that opens the army's panel.</summary>
        internal const string Army = "Army";

        internal const string Closed = "Closed.";

        /// <summary>The row that opens the notices, with how many there are: "Notices, 3".</summary>
        /// <param name="count">Null where the game's notices could not be read.</param>
        internal static string Notices(int? count) =>
            MapNoticeWords.List + ", " + (count == null ? "not available" : count < 1 ? "none" : count.ToString());

        /// <summary>
        /// What Slash opens, as a hint names it after "the": "Slash opens the notices." In an army
        /// it is the short list, whose two rows stand there without a notice too. Null where there
        /// is nothing to open.
        /// </summary>
        internal static string? InAHint(int notices, bool isInAnArmy) => isInAnArmy ? "notices or the army" : notices > 0 ? "notices" : null;
    }
}
