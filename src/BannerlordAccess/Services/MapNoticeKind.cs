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
    }
}
