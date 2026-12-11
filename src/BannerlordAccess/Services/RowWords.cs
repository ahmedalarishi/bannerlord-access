namespace BannerlordAccess.Services
{
    /// <summary>
    /// The words a row is built from, heard on every screen (round 129, the translation's
    /// trial): its place, and what kind of row it is. Each is a text of the mod's own, said
    /// in the language of the game's texts where a translation has it, and in English
    /// everywhere else. A row glues them in the mod's own order, the row's own words first.
    /// They stand in Services since round 137: the sentence builders here put rows together
    /// too, such as a square of a board game, and a folder uses only the folders before it.
    /// </summary>
    internal static class RowWords
    {
        internal static readonly ModText PositionText = new ModText("BannerlordAccess.Row.Position", "{POSITION} of {TOTAL}");

        internal static readonly ModText DisabledText = new ModText("BannerlordAccess.Row.Disabled", "disabled");

        internal static readonly ModText DisabledBecauseText = new ModText("BannerlordAccess.Row.DisabledBecause", "disabled: {REASON}");

        internal static readonly ModText HeadingText = new ModText("BannerlordAccess.Row.Heading", "heading");

        internal static readonly ModText SubmenuText = new ModText("BannerlordAccess.Row.Submenu", "submenu");

        internal static readonly ModText SelectedText = new ModText("BannerlordAccess.Row.Selected", "selected");

        internal static readonly ModText UnnamedChoiceText = new ModText("BannerlordAccess.Row.UnnamedChoice", "Unnamed choice");

        internal static readonly ModText EmptyListText = new ModText("BannerlordAccess.List.Empty", "Menu is empty");

        internal static readonly ModText NothingFocusedText = new ModText("BannerlordAccess.List.NothingFocused", "Nothing focused");

        /// <summary>A row's place among the rows that show: "3 of 7".</summary>
        public static string Position(int position, int total) =>
            Words.Say(PositionText, TextValue.Of("POSITION", position), TextValue.Of("TOTAL", total));

        /// <summary>
        /// What follows a thing that cannot be used: "disabled", and the game's reason where it
        /// gives one (a blind player cannot rest the pointer on it for the tooltip). The reason's
        /// last full stop goes, the game's own too (round 132), so that the place can follow.
        /// </summary>
        public static string Disabled(string? reason) =>
            string.IsNullOrWhiteSpace(reason)
                ? Words.Say(DisabledText)
                : Words.Say(DisabledBecauseText, TextValue.Of("REASON", SentenceMarks.TrimFullStops(reason!, ' ')));

        /// <summary>A heading over the rows that follow.</summary>
        public static string Heading() => Words.Say(HeadingText);

        /// <summary>A row that opens rows of its own.</summary>
        public static string Submenu() => Words.Say(SubmenuText);

        /// <summary>The row the game has chosen.</summary>
        public static string Selected() => Words.Say(SelectedText);

        /// <summary>A choice the game gives no name.</summary>
        public static string UnnamedChoice() => Words.Say(UnnamedChoiceText);

        /// <summary>A list with no row that shows.</summary>
        public static string EmptyList() => Words.Say(EmptyListText);

        /// <summary>The cursor stands on no row that shows.</summary>
        public static string NothingFocused() => Words.Say(NothingFocusedText);
    }
}
