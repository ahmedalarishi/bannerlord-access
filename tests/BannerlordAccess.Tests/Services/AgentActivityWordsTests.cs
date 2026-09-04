using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A busy NPC's activity in words (round 78): the game's own agent behavior class
    /// names become what the sighted player sees the character doing; unknown ones
    /// fall back to a plain "busy".
    /// </summary>
    public class AgentActivityWordsTests
    {
        [Theory]
        [InlineData("BoardGameAgentBehavior", "playing a board game")]
        [InlineData("TalkBehavior", "talking")]
        [InlineData("WalkingBehavior", "walking")]
        [InlineData("PatrolAgentBehavior", "patrolling")]
        [InlineData("StandGuardBehavior", "standing guard")]
        [InlineData("FightBehavior", "fighting")]
        [InlineData("IdleAgentBehavior", "idle")]
        public void KnownBehaviorsHaveWords(string behavior, string words)
        {
            Assert.Equal(words, AgentActivityWords.Describe(behavior));
        }

        [Fact]
        public void UnknownBehaviorsHaveNone()
        {
            Assert.Null(AgentActivityWords.Describe("ScriptBehavior"));
            Assert.Null(AgentActivityWords.Describe(null));
        }

        [Fact]
        public void TheRefusalNamesTheActivityWhenKnown()
        {
            Assert.Equal("Sarkan is busy, playing a board game.", AgentActivityWords.DescribeBusy("Sarkan", "playing a board game"));
            Assert.Equal("Townsman is busy.", AgentActivityWords.DescribeBusy("Townsman", null));
        }
    }
}
