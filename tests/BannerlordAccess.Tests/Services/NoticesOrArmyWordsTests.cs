using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What Slash opens on the campaign map and behind a menu's panel, as a hint names it (round 160).</summary>
    public class NoticesOrArmyWordsTests
    {
        /// <summary>In an army both rows stand in the short list always, so there it is something to open without a notice too.</summary>
        [Theory]
        [InlineData(0, false, null)]
        [InlineData(2, false, "notices")]
        [InlineData(0, true, "notices or the army")]
        [InlineData(2, true, "notices or the army")]
        public void AHint_NamesWhatThereIsToOpen(int notices, bool isInAnArmy, string? name)
        {
            Assert.Equal(name, NoticesOrArmyWords.InAHint(notices, isInAnArmy));
        }
    }
}
