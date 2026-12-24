namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the engine says by itself, on any screen, where a key has nowhere to go or nothing
    /// to open (round 169). Each sentence stands here once, as it is spoken. A sentence of one
    /// screen's own does not belong here: that screen's description hands it in.
    /// </summary>
    internal static class EngineWords
    {
        /// <summary>The encyclopedia's key where what is focused has no page.</summary>
        internal const string NoEncyclopediaEntry = "No encyclopedia entry here.";

        /// <summary>The game took the link to a page, and no page came.</summary>
        internal const string TheEncyclopediaDidNotOpen = "The encyclopedia did not open.";

        /// <summary>The heading key at the first and at the last heading, where it has nowhere further to go.</summary>
        internal const string NoMoreHeadings = "No more headings.";

        /// <summary>The key that goes back, on a screen that has a page before it, where there is none now.</summary>
        internal const string NothingToGoBackTo = "Nothing to go back to.";

        /// <summary>A key on a grid that could not be read. The one grid there is, is a board.</summary>
        internal const string TheBoardCouldNotBeRead = "The board could not be read.";

        /// <summary>The objectives' key where no panel has anything to say: the key always gets an answer.</summary>
        internal const string NoObjectives = "No objectives.";
    }
}
