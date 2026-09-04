using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A character's activity and the game's talk refusals in words (rounds 78 and
    /// 79): the game's own agent behavior class names become what the sighted player
    /// sees the character doing; idle and unknown ones get no words; the refusals
    /// follow the game's talk rule — two meters, and from the front while the
    /// character sits or works.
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
        [InlineData("FollowAgentBehavior", "following")]
        public void KnownBehaviorsHaveWords(string behavior, string words)
        {
            Assert.Equal(words, AgentActivityWords.Describe(behavior));
        }

        [Fact]
        public void IdleAndUnknownBehaviorsHaveNone()
        {
            Assert.Null(AgentActivityWords.Describe("IdleAgentBehavior"));
            Assert.Null(AgentActivityWords.Describe("ScriptBehavior"));
            Assert.Null(AgentActivityWords.Describe(null));
        }

        [Fact]
        public void TheRefusalsFollowTheGamesTalkRule()
        {
            Assert.Equal("Sarkan is busy, playing a board game.", AgentActivityWords.DescribeBusy("Sarkan", "playing a board game"));
            Assert.Equal("Townsman is busy.", AgentActivityWords.DescribeBusy("Townsman", null));
            Assert.Equal("Tavern Keeper is too far to talk to, 4 meters.", AgentActivityWords.TooFar("Tavern Keeper", 3.6f));
            Assert.Equal("Tavern Keeper is too far to talk to, 1 meter.", AgentActivityWords.TooFar("Tavern Keeper", 0.4f));
            Assert.Equal("Tavern Keeper is busy. Come around to face them.", AgentActivityWords.BusyFromBehind("Tavern Keeper", null));
            Assert.Equal("Sarkan is busy, sitting. Come around to face them.", AgentActivityWords.BusyFromBehind("Sarkan", "sitting"));
            Assert.Equal("Dancer cannot be talked to right now.", AgentActivityWords.Unavailable("Dancer"));
        }

        [Fact]
        public void TheNavigationListCarriesTheStatusAsASuffix()
        {
            Assert.Equal("Game Host, sitting", AgentActivityWords.WithStatus("Game Host", "sitting"));
            Assert.Equal("Townsman", AgentActivityWords.WithStatus("Townsman", null));
            Assert.Equal("Townsman", AgentActivityWords.WithStatus("Townsman", " "));
        }
    }
}
