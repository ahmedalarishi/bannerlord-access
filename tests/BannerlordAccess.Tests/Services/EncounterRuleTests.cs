using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// When an order on the campaign map ends the moment it is given (round 121).
    /// <see cref="EncounterRule"/> says what the game does.
    /// </summary>
    public class EncounterRuleTests
    {
        [Fact]
        public void InReachIsAllItTakesForASettlementAndForMostParties()
        {
            Assert.True(EncounterRule.StartsAtOnce(inReach: true, hidden: false, insideSettlement: false, engagesPlayer: false));
            Assert.False(EncounterRule.StartsAtOnce(inReach: false, hidden: false, insideSettlement: false, engagesPlayer: false));
        }

        [Fact]
        public void APartyThePlayerDoesNotSeeIsNotMet()
        {
            Assert.False(EncounterRule.StartsAtOnce(inReach: true, hidden: true, insideSettlement: false, engagesPlayer: false));
        }

        [Fact]
        public void APartyInsideASettlementIsNotMet()
        {
            Assert.False(EncounterRule.StartsAtOnce(inReach: true, hidden: false, insideSettlement: true, engagesPlayer: false));
        }

        [Fact]
        public void APartyThatIsItselfAfterThePlayerIsMetOnlyWhenTimeRuns()
        {
            Assert.False(EncounterRule.StartsAtOnce(inReach: true, hidden: false, insideSettlement: false, engagesPlayer: true));
        }
    }
}
