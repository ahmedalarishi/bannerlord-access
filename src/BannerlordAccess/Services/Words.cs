namespace BannerlordAccess.Services
{
    /// <summary>
    /// Where the mod's own words are said from (round 129, docs/TRANSLATION.md). The mod's
    /// start sets the language to the game's, once; until then, and in the tests, the mod
    /// speaks its English. The language is one for the whole mod, as in the game, so a test
    /// that sets another one runs alone, after the others.
    /// </summary>
    public static class Words
    {
        private static volatile Translator _translator = Translator.InEnglish;

        /// <summary>The text in the language of the game's texts, with its values put in.</summary>
        public static string Say(ModText text, params TextValue[] values) => _translator.Say(text, values);

        /// <summary>A text of the game's own in the language of the game's texts.</summary>
        public static string Say(GameText text) => _translator.Say(text);

        /// <summary>Sets what puts the mod's words into a language: the game's at the start, a test's own in a test.</summary>
        public static void Use(Translator translator) => _translator = translator;
    }
}
