namespace BannerlordAccess.Services
{
    /// <summary>
    /// The game's own words for the small pictures it draws beside a number: a coin, influence,
    /// morale, a horse. Where such a picture stands inside a text of the game's,
    /// <see cref="TextSanitizer"/> puts the word in; where it stands beside the number on the
    /// screen, the row says it (round 165). The mod says them in the language of the game's texts.
    /// Each is read from the game's code and its text file, v1.5.7.
    /// </summary>
    internal static class PictureWords
    {
        /// <summary>The coin, the game's GOLD_ICON. The word is its str_gold.</summary>
        internal static readonly GameText Denars = new GameText("hYgmzZJX", "Denars");

        /// <summary>INFLUENCE_ICON. The word is the game's name for influence on the map bar.</summary>
        internal static readonly GameText Influence = new GameText("RVPidk5a", "Influence");

        /// <summary>The picture of morale, on the party screen alone. The word is str_morale.</summary>
        internal static readonly GameText Morale = new GameText("UjL7jVYF", "Morale");

        /// <summary>A horse, in one line of the party screen's list of upgrades. The word is str_item_category.horse.</summary>
        internal static readonly GameText Mount = new GameText("mountnoun", "Mount");
    }
}
