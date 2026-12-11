using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The player in the scene's words, in German (round 139, the translation's fifth family).
    /// The scene takes the short word "you" of a row, so the player's own seat and whom
    /// someone follows name the player by the game's German pronoun. The sentences around it
    /// stay the mod's English until a family takes them on.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class SceneObjectWordsInGermanTests
    {
        [Fact]
        public void YourOwnSeat_AndWhomSomeoneFollows_NameYouInGerman()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("Stuhl, occupied by Ihr", SceneObjectWords.DescribeChair("Stuhl", boardGameSeat: false, occupiedBy: SceneObjectWords.You(), reserved: false));
                Assert.Equal("following Ihr", AgentActivityWords.Following(SceneObjectWords.You()));
            }
        }

        /// <summary>The language is asked at every line: back in English, the seat is as before.</summary>
        [Fact]
        public void BackInEnglish_YourOwnSeatIsAsItWas()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("Chair, occupied by you", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupiedBy: SceneObjectWords.You(), reserved: false));
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level >= LogLevel.Warning);
            }
        }
    }
}
