using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What the mod says of the player's siege (round 158).</summary>
    public class SiegeWordsTests
    {
        /// <summary>The screen draws a bar without a number, and it goes only as the camp is ready: so no number says that it is before.</summary>
        [Theory]
        [InlineData(0f, "Building Siege Camp: 0%.")]
        [InlineData(0.004f, "Building Siege Camp: 0%.")]
        [InlineData(0.4f, "Building Siege Camp: 40%.")]
        [InlineData(0.555f, "Building Siege Camp: 56%.")]
        [InlineData(0.996f, "Building Siege Camp: 99%.")]
        [InlineData(-0.1f, "Building Siege Camp: 0%.")]
        public void TheCampThatIsBeingBuilt_IsSaidInPercent_AndNeverAHundred(float progress, string said)
        {
            Assert.Equal(said, SiegeWords.CampBeingBuilt("Building Siege Camp", progress));
        }
    }
}
