namespace BannerlordAccess.Services
{
    /// <summary>
    /// Names of the mod's own that stand where the game gives none (round 139, the
    /// translation's fifth family). "Unnamed item" and "Unnamed option", for a row that a
    /// list no longer has when the mod asks for it; "Character", for a person the game gives
    /// no name; and the kingdom screen's five tabs, by the game's own words for them, for a
    /// tab whose label is not read. Each is a text of the mod's own, said in the language of
    /// the game's texts where a translation has it, and in English everywhere else. The
    /// fourth family's names of this kind, "Category", "Unknown" and "Unnamed", stand in
    /// ShortWords: a home that every language has whole takes no word that a language does
    /// not have yet, so a family that comes later has a home of its own.
    /// </summary>
    internal static class FallbackNames
    {
        internal static readonly ModText UnnamedItemText = new ModText("BannerlordAccess.Name.UnnamedItem", "Unnamed item");

        internal static readonly ModText UnnamedOptionText = new ModText("BannerlordAccess.Name.UnnamedOption", "Unnamed option");

        internal static readonly ModText PersonText = new ModText("BannerlordAccess.Person.Unnamed", "Character");

        internal static readonly ModText ClansText = new ModText("BannerlordAccess.KingdomTab.Clans", "Clans");

        internal static readonly ModText FiefsText = new ModText("BannerlordAccess.KingdomTab.Fiefs", "Fiefs");

        internal static readonly ModText PoliciesText = new ModText("BannerlordAccess.KingdomTab.Policies", "Policies");

        internal static readonly ModText ArmiesText = new ModText("BannerlordAccess.KingdomTab.Armies", "Armies");

        internal static readonly ModText DiplomacyText = new ModText("BannerlordAccess.KingdomTab.Diplomacy", "Diplomacy");

        /// <summary>A row asked for past the end of a list, or before its start.</summary>
        public static string UnnamedItem() => Words.Say(UnnamedItemText);

        /// <summary>A row of the campaign start screen's options asked for past their end.</summary>
        public static string UnnamedOption() => Words.Say(UnnamedOptionText);

        /// <summary>A person of a scene the game gives no name.</summary>
        public static string Person() => Words.Say(PersonText);

        /// <summary>The kingdom screen's first tab.</summary>
        public static string Clans() => Words.Say(ClansText);

        /// <summary>The kingdom screen's second tab.</summary>
        public static string Fiefs() => Words.Say(FiefsText);

        /// <summary>The kingdom screen's third tab.</summary>
        public static string Policies() => Words.Say(PoliciesText);

        /// <summary>The kingdom screen's fourth tab.</summary>
        public static string Armies() => Words.Say(ArmiesText);

        /// <summary>The kingdom screen's fifth tab.</summary>
        public static string Diplomacy() => Words.Say(DiplomacyText);
    }
}
