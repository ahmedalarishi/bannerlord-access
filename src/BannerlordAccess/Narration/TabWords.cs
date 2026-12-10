using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The words a screen's tab adds to the game's name for it (round 132, the translation's
    /// third family): that it is a tab, and that the mod does not read a tab's rows yet. Each
    /// is a text of the mod's own, said in the language of the game's texts where a
    /// translation has it, and in English everywhere else. The options screen, the kingdom
    /// screen and the smithy take them from here. A tab's place among the screen's tabs is a
    /// row's place, from RowWords, after the mod's own comma, so a tab keeps the mod's order
    /// in every language: the game's name first.
    /// </summary>
    internal static class TabWords
    {
        internal static readonly ModText TabText = new ModText("BannerlordAccess.Tab.Name", "{TAB} tab");

        internal static readonly ModText NotNarratedText = new ModText("BannerlordAccess.Tab.NotNarrated", "Not narrated yet");

        /// <summary>The tab that shows, by the game's name for it: "Audio tab".</summary>
        public static string Tab(string name) => Words.Say(TabText, TextValue.Of("TAB", name));

        /// <summary>The tab that shows, with its place among the screen's tabs: "Fiefs tab, 2 of 5".</summary>
        public static string Tab(string name, int position, int total) => $"{Tab(name)}, {RowWords.Position(position, total)}";

        /// <summary>A tab whose rows the mod does not read yet.</summary>
        public static string NotNarrated() => Words.Say(NotNarratedText);
    }
}
