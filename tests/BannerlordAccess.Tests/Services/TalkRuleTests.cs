using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Why the game will or will not talk to a person, classified from the game's own
    /// rule (SandBox MissionConversationLogic.IsThereAgentAction, decompile-verified
    /// v1.5.7): the game's verdict first; then whether the talk rule applies to them at
    /// all (an enemy, a battle or duel, a body: it never does); then the distance;
    /// then the facing rule for someone sitting or working. Round 92: the focus line's
    /// ", busy" belongs only to people the rule applies to — an enemy in battle read
    /// "busy" before.
    /// </summary>
    public class TalkRuleTests
    {
        [Fact]
        public void TheGamesYesWins()
        {
            Assert.Equal(TalkVerdict.Possible, TalkRule.Classify(
                gameWillTalk: true, ruleApplies: true, meters: 1.2f, enforcedAnimation: true, lookDirectionsDiverge: false));
        }

        [Fact]
        public void APersonTheRuleNeverCovers_IsNotApplicable()
        {
            Assert.Equal(TalkVerdict.NotApplicable, TalkRule.Classify(
                gameWillTalk: false, ruleApplies: false, meters: 1f, enforcedAnimation: false, lookDirectionsDiverge: true));
        }

        [Theory]
        [InlineData(2f)]
        [InlineData(5.5f)]
        public void FromTwoMetersOn_TooFar(float meters)
        {
            Assert.Equal(TalkVerdict.TooFar, TalkRule.Classify(
                gameWillTalk: false, ruleApplies: true, meters: meters, enforcedAnimation: true, lookDirectionsDiverge: false));
        }

        [Fact]
        public void SittingOrWorking_AndNotFacedFromTheFront_BusyFromBehind()
        {
            Assert.Equal(TalkVerdict.BusyFromBehind, TalkRule.Classify(
                gameWillTalk: false, ruleApplies: true, meters: 1.4f, enforcedAnimation: true, lookDirectionsDiverge: false));
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void AnyOtherRefusalWithinReach_Unavailable(bool enforcedAnimation, bool lookDirectionsDiverge)
        {
            Assert.Equal(TalkVerdict.Unavailable, TalkRule.Classify(
                gameWillTalk: false, ruleApplies: true, meters: 1.4f,
                enforcedAnimation: enforcedAnimation, lookDirectionsDiverge: lookDirectionsDiverge));
        }

        [Theory]
        [InlineData(TalkVerdict.BusyFromBehind, true)]
        [InlineData(TalkVerdict.Unavailable, true)]
        [InlineData(TalkVerdict.Possible, false)]
        [InlineData(TalkVerdict.TooFar, false)]
        [InlineData(TalkVerdict.NotApplicable, false)]
        public void OnlyAPersonYouCouldTalkToButNotNow_ReadsBusy(TalkVerdict verdict, bool busy)
        {
            Assert.Equal(busy, TalkRule.ReadsBusy(verdict));
        }

        /// <summary>
        /// Round 98, from the field: "Reached Horse Trader." at two meters, then "Horse
        /// Trader is too far to talk to, 2.3 meters." A person is reached where the game
        /// would talk, or where only the facing is missing; too far is not reached; and
        /// where the talk rule does not apply, arrival stays the plain distance.
        /// </summary>
        [Theory]
        [InlineData(TalkVerdict.Possible, true)]
        [InlineData(TalkVerdict.BusyFromBehind, true)]
        [InlineData(TalkVerdict.TooFar, false)]
        [InlineData(TalkVerdict.Unavailable, null)]
        [InlineData(TalkVerdict.NotApplicable, null)]
        public void APersonIsReachedWhereTheGameWouldTalk(TalkVerdict verdict, bool? reached)
        {
            Assert.Equal(reached, TalkRule.InReach(verdict));
        }
    }
}
