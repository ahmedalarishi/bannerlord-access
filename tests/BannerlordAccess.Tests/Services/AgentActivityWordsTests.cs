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
            Assert.Equal("Tavern Keeper is busy. Come around to face them.", AgentActivityWords.BusyFromBehind("Tavern Keeper", null));
            Assert.Equal("Sarkan is busy, sitting. Come around to face them.", AgentActivityWords.BusyFromBehind("Sarkan", "sitting"));
            Assert.Equal("Dancer cannot be talked to right now.", AgentActivityWords.Unavailable("Dancer"));
        }

        /// <summary>
        /// Round 89, from the field log: "Game Host is too far to talk to, 2 meters." when
        /// the game's limit IS two meters. Close by, the tenth decides, so it is spoken.
        /// </summary>
        [Theory]
        [InlineData(2.3f, "Game Host is too far to talk to, 2.3 meters.")]
        [InlineData(3.6f, "Game Host is too far to talk to, 3.6 meters.")]
        [InlineData(3.0f, "Game Host is too far to talk to, 3 meters.")]
        [InlineData(12.4f, "Game Host is too far to talk to, 12 meters.")]
        public void TooFarSpeaksTheTenthWhileItMatters(float meters, string expected)
        {
            Assert.Equal(expected, AgentActivityWords.TooFar("Game Host", meters));
        }

        /// <summary>
        /// Round 89, from the field log: everyone in the tavern read "walking", the game
        /// host sitting at his own board included. The game's WalkingBehavior is its
        /// generic wander-between-spots behavior (SandBox, decompile-verified v1.5.7): it
        /// stays active while the character sits or works at a spot, so for it (and for
        /// idle or no behavior) what the body is doing decides; only moving reads walking.
        /// A specific behavior keeps its own words.
        /// </summary>
        [Theory]
        [InlineData("WalkingBehavior", true, false, false, "sitting")]
        [InlineData("WalkingBehavior", false, true, false, "busy")]
        [InlineData("WalkingBehavior", false, false, true, "walking")]
        [InlineData("WalkingBehavior", false, false, false, null)]
        [InlineData("IdleAgentBehavior", true, false, false, "sitting")]
        [InlineData(null, false, true, false, "busy")]
        [InlineData(null, false, false, true, null)]
        [InlineData("BoardGameAgentBehavior", true, false, false, "playing a board game")]
        [InlineData("FollowAgentBehavior", false, false, true, "following")]
        [InlineData("ScriptBehavior", true, false, false, "sitting")]
        public void TheBodyDecidesForWanderingCharacters(
            string? behavior, bool sitting, bool usingObject, bool moving, string? expected)
        {
            Assert.Equal(expected, AgentActivityWords.DescribeState(behavior, sitting, usingObject, moving));
        }

        /// <summary>
        /// Round 92, from the field log: F at the tavern keeper said "Tavern Keeper is busy,
        /// busy. Come around to face them." — her status IS "busy" (working at the bar), and
        /// the refusal said it again.
        /// </summary>
        [Fact]
        public void AStatusThatIsBusy_IsNotSaidTwice()
        {
            Assert.Equal("Tavern Keeper is busy.", AgentActivityWords.DescribeBusy("Tavern Keeper", "busy"));
            Assert.Equal("Tavern Keeper is busy. Come around to face them.",
                AgentActivityWords.BusyFromBehind("Tavern Keeper", "busy"));
        }

        /// <summary>
        /// Round 92, the user's choice: in the Apostrophe list "busy" as a status (working at
        /// something) clashed with "busy" as the talk note (not now) — "Tavern Keeper, busy,
        /// Talk". A person F can talk to drops the status "busy"; other statuses stay, and a
        /// person F cannot talk to keeps it.
        /// </summary>
        [Theory]
        [InlineData("busy", true, null)]
        [InlineData("Busy", true, null)]
        [InlineData("sitting", true, "sitting")]
        [InlineData("busy", false, "busy")]
        [InlineData(null, true, null)]
        public void BesideAnAction_TheStatusBusyGoes(string? status, bool talkable, string? expected)
        {
            Assert.Equal(expected, AgentActivityWords.StatusBesideAction(status, talkable));
        }
    }
}
