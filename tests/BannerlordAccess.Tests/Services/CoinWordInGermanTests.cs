using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The coin's picture in German (round 152): the game's own word for its money, in the
    /// language of the game's texts, asked of the game's engine by the game's own id. The
    /// German word is the one the game's German file has for that id, "Denar", read from the
    /// game's files, v1.5.7. The sentences around it are made up for the test.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class CoinWordInGermanTests
    {
        private const string Coin = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";

        [Fact]
        public void TheCoinsPicture_IsTheGamesGermanWord()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.Translations[spoken.Language.ActiveLanguage]["hYgmzZJX"] = "Denar";

                Assert.Equal("Verdient: 5 Denar", TextSanitizer.Sanitize("Verdient: 5" + Coin));
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level >= LogLevel.Warning);
            }
        }

        /// <summary>A German sentence that says the word after the picture in another ending says it once.</summary>
        [Fact]
        public void WhereTheSentenceSaysTheWordInAnotherEnding_ThePictureAddsNothing()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.Translations[spoken.Language.ActiveLanguage]["hYgmzZJX"] = "Denar";

                Assert.Equal("Ihr zahlt 500 Denare.", TextSanitizer.Sanitize("Ihr zahlt 500" + Coin + " Denare."));
            }
        }
    }
}
