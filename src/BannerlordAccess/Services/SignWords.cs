namespace BannerlordAccess.Services
{
    /// <summary>
    /// The word for a sign said alone, as a typed or deleted character or where the cursor
    /// lands. Round 150 gave every sign of the keyboard a name of the mod's, since NVDA keeps
    /// many signs quiet at its default level. By the owner's answer of round 152 a sign goes to
    /// the screen reader as itself, for the screen reader's own word for it, as in any other
    /// text field. Only the space keeps its word: a lone space is blank to a screen reader,
    /// and the speech pipeline takes white space off a line's ends.
    /// </summary>
    internal static class SignWords
    {
        /// <summary>The sign's word, or null for any character that goes to the screen reader as itself.</summary>
        internal static string? Of(char sign) => sign == ' ' ? "space" : null;
    }
}
