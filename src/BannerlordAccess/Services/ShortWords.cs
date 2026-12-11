namespace BannerlordAccess.Services
{
    /// <summary>
    /// Short words of the mod's own that a screen says beside the game's (round 137, the
    /// translation's fourth family). After a row's own words: "locked" and "unlocked", where
    /// the screen shows a lock, and "you", where it marks the player's own row. In place of a
    /// name the game does not give: "Category", "Unknown" and "Unnamed". Each is a text of the
    /// mod's own, said in the language of the game's texts where a translation has it, and in
    /// English everywhere else. A row glues them after the mod's own comma, so a row keeps the
    /// mod's order in every language: the row's own words first.
    /// </summary>
    internal static class ShortWords
    {
        internal static readonly ModText LockedText = new ModText("BannerlordAccess.Row.Locked", "locked");

        internal static readonly ModText UnlockedText = new ModText("BannerlordAccess.Row.Unlocked", "unlocked");

        internal static readonly ModText YouText = new ModText("BannerlordAccess.Row.You", "you");

        internal static readonly ModText CategoryText = new ModText("BannerlordAccess.Name.Category", "Category");

        internal static readonly ModText UnknownText = new ModText("BannerlordAccess.Name.Unknown", "Unknown");

        internal static readonly ModText UnnamedText = new ModText("BannerlordAccess.Name.Unnamed", "Unnamed");

        /// <summary>A thing behind a lock: one the player cannot take yet, or one they locked.</summary>
        public static string Locked() => Words.Say(LockedText);

        /// <summary>Whether a lock the player can turn is on: "locked" or "unlocked".</summary>
        public static string LockedOrUnlocked(bool locked) => Words.Say(locked ? LockedText : UnlockedText);

        /// <summary>The row of the player's own character.</summary>
        public static string You() => Words.Say(YouText);

        /// <summary>A category whose name the screen does not give.</summary>
        public static string Category() => Words.Say(CategoryText);

        /// <summary>Where a name should stand, and the game gives nothing to name.</summary>
        public static string Unknown() => Words.Say(UnknownText);

        /// <summary>A thing the game gives no name, or an empty one.</summary>
        public static string Unnamed() => Words.Say(UnnamedText);
    }
}
