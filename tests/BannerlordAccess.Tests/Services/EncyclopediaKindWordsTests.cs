using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a search result is, in the words of the encyclopedia's own pages (round 150). The game
    /// names a result's kind by the prefix its object manager registers for the kind
    /// (EncyclopediaPage.GetIdentifier, v1.5.7), and the owner's log had "NPCCharacter" 12 times.
    /// </summary>
    public class EncyclopediaKindWordsTests
    {
        [Theory]
        [InlineData("Hero", "hero")]
        [InlineData("Faction", "clan")]
        [InlineData("Kingdom", "kingdom")]
        [InlineData("Settlement", "settlement")]
        [InlineData("NPCCharacter", "troop")]
        [InlineData("Concept", "article")]
        [InlineData("ShipHull", "ship")]
        public void EachKindOfTheGame_IsSaidAsItsPageIsNamed(string typeName, string word)
        {
            Assert.Equal(word, EncyclopediaKindWords.Of(typeName));
        }

        [Theory]
        [InlineData("Galleon")]
        [InlineData("")]
        [InlineData("hero")]
        public void AKindWithoutAWord_SaysNothing(string typeName)
        {
            Assert.Null(EncyclopediaKindWords.Of(typeName));
        }
    }
}
