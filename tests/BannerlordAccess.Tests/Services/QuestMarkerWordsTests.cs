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

        [Fact]
        public void EachMarkerSpeaksItsWordingWithItsQuestsTitle()
        {
            // Round 117: a person's popup lists each marker's quest by its title.
            var wordings = QuestMarkerWords.DescribeWithTitles(new (int, string?)[]
            {
                (2, " Rival Gang Moving In "), (4, "The Dragon Banner"), (8, "Escort the Caravan"), (0, "None at all"),
            });

            Assert.Equal(
                new[]
                {
                    "your quest giver: Rival Gang Moving In", "your quest giver: The Dragon Banner",
                    "part of your quest: Escort the Caravan",
                },
                wordings);
        }

        [Fact]
        public void AMarkerWithoutATitleSpeaksItsWordingAlone_AndALineIsSpokenOnce()
        {
            var wordings = QuestMarkerWords.DescribeWithTitles(new (int, string?)[]
            {
                (1, null), (1, " "), (2, "Army of Poachers"), (2, "Army of Poachers"),
            });

            Assert.Equal(new[] { "quest available", "your quest giver: Army of Poachers" }, wordings);
        }
    }
}
