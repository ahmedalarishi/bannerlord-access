using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The one camel-case splitter behind every spoken identifier: skill and trait ids
    /// on the clan, character-sheet and encyclopedia screens, troop classes on the
    /// deployment screen, formation names in battle readouts. Two copies used to exist
    /// with slightly different rules; this pins the rule that all of them now share.
    /// </summary>
    public class CamelCaseTests
    {
        [Theory]
        [InlineData("OneHanded", "One Handed")]
        [InlineData("HorseArcher", "Horse Archer")]
        [InlineData("HeavyCavalry", "Heavy Cavalry")]
        [InlineData("Bow", "Bow")]
        [InlineData("Charm", "Charm")]
        [InlineData("", "")]
        public void ASpaceGoesBeforeEachNewWord(string identifier, string spoken)
        {
            Assert.Equal(spoken, CamelCase.Split(identifier));
        }

        [Fact]
        public void RunsOfCapitalsStayTogether()
        {
            Assert.Equal("UIAccess", CamelCase.Split("UIAccess"));
        }
    }
}
