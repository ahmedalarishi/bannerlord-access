using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The picture of influence in other languages (round 158): the game's own word for it, and
    /// where the game's sentence names influence itself, the word once. The words and the
    /// sentences are those of the game's language files, v1.5.7, with a number put in. Three
    /// languages stand for what differs: German makes one word of two, Japanese has no spaces
    /// between words, and Russian changes the ending.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class InfluenceWordInOtherLanguagesTests
    {
        private const string Id = "RVPidk5a";
        private const string Influence = "<img src=\"General\\Icons\\Influence@2x\" extend=\"5\">";

        private static void Says(SpokenLanguage spoken, string word, string text, string said)
        {
            using (spoken)
            {
                spoken.Language.Translations[spoken.Language.ActiveLanguage][Id] = word;

                Assert.Equal(said, TextSanitizer.Sanitize(text));
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level >= LogLevel.Warning);
            }
        }

        [Theory]
        [InlineData("Ihr gebt 40" + Influence + " aus.", "Ihr gebt 40 Einfluss aus.")]
        [InlineData("Jeder Einflussreich-Unterst\u00fctzer bringt 0.10" + Influence + " pro Tag.", "Jeder Einflussreich-Unterst\u00fctzer bringt 0.10 Einfluss pro Tag.")]
        [InlineData("Ihr habt zu wenig Einfluss f\u00fcr diese L\u00f6sung. (30" + Influence + ")", "Ihr habt zu wenig Einfluss f\u00fcr diese L\u00f6sung. (30)")]
        [InlineData("Einflusszuwachs: + 5 " + Influence, "Einflusszuwachs: + 5")]
        public void InGerman(string text, string said) => Says(SpokenLanguage.German(), "Einfluss", text, said);

        [Theory]
        [InlineData("\u305d\u308c\u305e\u308c\u306e\u5f71\u97ff\u529b\u304c\u3042\u308b\u652f\u63f4\u8005\u304c\u30011\u65e5\u3042\u305f\u308a0.10" + Influence + "\u3092\u4e0e\u3048\u308b\u3002",
            "\u305d\u308c\u305e\u308c\u306e\u5f71\u97ff\u529b\u304c\u3042\u308b\u652f\u63f4\u8005\u304c\u30011\u65e5\u3042\u305f\u308a0.10 \u5f71\u97ff\u529b \u3092\u4e0e\u3048\u308b\u3002")]
        [InlineData("\u3053\u306e\u89e3\u6c7a\u65b9\u6cd5\u3092\u5b9f\u65bd\u3059\u308b\u306b\u306f\u5f71\u97ff\u529b\u304c\u8db3\u308a\u307e\u305b\u3093\u3002\uff0830" + Influence + "\uff09",
            "\u3053\u306e\u89e3\u6c7a\u65b9\u6cd5\u3092\u5b9f\u65bd\u3059\u308b\u306b\u306f\u5f71\u97ff\u529b\u304c\u8db3\u308a\u307e\u305b\u3093\u3002\uff0830\uff09")]
        [InlineData("\u7372\u5f97\u3057\u305f\u5f71\u97ff\u529b\uff1a+ 5 " + Influence, "\u7372\u5f97\u3057\u305f\u5f71\u97ff\u529b\uff1a+ 5")]
        public void InJapanese(string text, string said) => Says(SpokenLanguage.Japanese(), "\u5f71\u97ff\u529b", text, said);

        [Theory]
        [InlineData("\u0412\u044b \u0441\u043e\u0431\u0438\u0440\u0430\u0435\u0442\u0435\u0441\u044c \u043f\u043e\u0442\u0440\u0430\u0442\u0438\u0442\u044c 40" + Influence,
            "\u0412\u044b \u0441\u043e\u0431\u0438\u0440\u0430\u0435\u0442\u0435\u0441\u044c \u043f\u043e\u0442\u0440\u0430\u0442\u0438\u0442\u044c 40 \u0412\u043b\u0438\u044f\u043d\u0438\u0435")]
        [InlineData("\u0423 \u0432\u0430\u0441 \u043d\u0435\u0434\u043e\u0441\u0442\u0430\u0442\u043e\u0447\u043d\u043e \u0432\u043b\u0438\u044f\u043d\u0438\u044f. (30" + Influence + ")",
            "\u0423 \u0432\u0430\u0441 \u043d\u0435\u0434\u043e\u0441\u0442\u0430\u0442\u043e\u0447\u043d\u043e \u0432\u043b\u0438\u044f\u043d\u0438\u044f. (30)")]
        public void InRussian(string text, string said) => Says(SpokenLanguage.Russian(), "\u0412\u043b\u0438\u044f\u043d\u0438\u0435", text, said);
    }
}
