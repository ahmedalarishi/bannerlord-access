namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words of the mod's own that say what a value of the game's is (round 142, the
    /// translation's sixth family). "Selected:" before what the game holds as chosen: the
    /// smithy's weapon to smelt or recipe to refine, and the formations the battle's orders
    /// go to. "you have" before the player's own count of a thing: a weapon to smelt, a
    /// material a recipe is short of, an item of the trade. Each is a text of the mod's own
    /// with its value in it, said in the language of the game's texts where a translation
    /// has it, and in English everywhere else; a translation puts the value where its
    /// language wants it. The count goes in as the number it is, so that a translation can
    /// decide by it.
    /// </summary>
    internal static class LabelWords
    {
        internal static readonly ModText SelectedText = new ModText("BannerlordAccess.Label.Selected", "Selected: {SELECTION}");

        internal static readonly ModText YouHaveText = new ModText("BannerlordAccess.Label.YouHave", "you have {COUNT}");

        /// <summary>What the game holds as chosen: "Selected: Rusty Falchion".</summary>
        public static string Selected(string selection) => Words.Say(SelectedText, TextValue.Of("SELECTION", selection));

        /// <summary>How many of a thing the player has: "you have 3".</summary>
        public static string YouHave(int count) => Words.Say(YouHaveText, TextValue.Of("COUNT", count));
    }
}
