using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>Round 68: one vocabulary for the game's quest marker flags, shared by panels and scene markers.</summary>
    public class QuestMarkerWordsTests
    {
        [Theory]
        [InlineData(1, "quest available")]
        [InlineData(2, "your quest giver")]
        [InlineData(4, "your quest giver")]
        [InlineData(8, "part of your quest")]
        [InlineData(16, "part of your quest")]
        [InlineData(0, null)]
        [InlineData(32, null)]
        public void EachFlagHasItsWording(int flag, string? expected)
        {
            Assert.Equal(expected, QuestMarkerWords.Describe(flag));
        }

        [Fact]
        public void ASetOfFlagsSpeaksEachWordingOnce()
        {
            var wordings = QuestMarkerWords.DescribeAll(new[] { 2, 4, 1, 8, 16, 0 });

            Assert.Equal(new[] { "your quest giver", "quest available", "part of your quest" }, wordings);
        }
    }
}
