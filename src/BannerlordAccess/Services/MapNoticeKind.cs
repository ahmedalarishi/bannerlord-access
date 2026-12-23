namespace BannerlordAccess.Services
{
    /// <summary>
    /// One kind of notice of the campaign map (round 158), as an entry of
    /// <see cref="MapNoticeKinds"/>: what the mod does with it, and why.
    /// </summary>
    internal sealed class MapNoticeKind
    {
        /// <param name="name">The name of the game's type for it; behind a comma, which of its notices, where they differ.</param>
        /// <param name="isSaid">Whether it is said as it comes. Where not, it stands in the list only.</param>
        /// <param name="reason">Why: which other line tells it, or that none does. For the log.</param>
        internal MapNoticeKind(string name, bool isSaid, string reason)
        {
            Name = name;
            IsSaid = isSaid;
            Reason = reason;
        }

        internal string Name { get; }

        internal bool IsSaid { get; }

        internal string Reason { get; }

        /// <summary>Whether the table has it. A kind it does not know is said, and the log names it.</summary>
        internal bool IsKnown { get; set; } = true;

        /// <summary>The game's word for the kind, where its title is no name of the kind but the subject, which its text says as well.</summary>
        internal GameText? Label { get; set; }

        /// <summary>What the game's click on it does.</summary>
        internal MapNoticeClick Click { get; set; }

        /// <summary>
        /// The heading of what it is about on the screen that the click opens, where the cursor
        /// begins (round 162, the owner's wish). Null where it begins at the top, as when the player
        /// opens that screen.
        /// </summary>
        internal string? BeginsAt { get; set; }

        /// <summary>
        /// What putting it away does beyond taking the picture off the map, as the middle of a
        /// sentence: "declines the offer". Null where nothing is lost.
        /// </summary>
        internal string? PuttingItAway { get; set; }
    }

    /// <summary>What the game's click on a notice does, read from the game's code, v1.5.7.</summary>
    internal enum MapNoticeClick
    {
        /// <summary>It opens a screen, a dialog or a scene.</summary>
        Opens,

        /// <summary>It turns the map's camera to a place, and does nothing under a menu, where the camera stays.</summary>
        TurnsTheCamera,

        /// <summary>It opens the kingdom screen, and does nothing for a player who belongs to no kingdom (KingdomNavigationElement).</summary>
        OpensTheKingdom,

        /// <summary>Nothing: the text is all there is.</summary>
        Nothing,
    }
}
