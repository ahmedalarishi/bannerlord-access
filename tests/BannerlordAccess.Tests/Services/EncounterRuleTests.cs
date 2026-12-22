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

        /// <summary>
        /// Round 160, from the logs: every row that had a direction to the place where the party
        /// stood was read after the party had left the town. It was inside none then, and it stood at
        /// the gate, once a little to the side of it. The game opened the town at once each time.
        /// </summary>
        [Theory]
        [InlineData(0f, 0.05f, true)] // a town's gate itself, after "Leave"
        [InlineData(0.04f, 0.05f, true)]
        [InlineData(0.05f, 0.05f, false)] // the game asks for less than its reach
        [InlineData(0.3f, 0.05f, false)] // near a town, and yet a way to go
        [InlineData(0.3f, 1f, true)] // a village's reach is wider
        [InlineData(float.NaN, 1f, false)]
        public void OutsideAPlace_ThePartyIsThereWithinTheGamesOwnReach(float distance, float reach, bool expected)
        {
            Assert.Equal(expected, EncounterRule.IsAtSettlement(inside: false, besieging: false, distance, reach));
        }

        [Fact]
        public void APartyInsideAPlace_OrInTheSiegeCampBeforeIt_IsThereWhateverTheDistance()
        {
            Assert.True(EncounterRule.IsAtSettlement(inside: true, besieging: false, distanceToTheWayIn: 2f, reach: 0.05f));
            Assert.True(EncounterRule.IsAtSettlement(inside: false, besieging: true, distanceToTheWayIn: 2f, reach: 0.05f));
            Assert.True(EncounterRule.IsAtSettlement(inside: true, besieging: false, distanceToTheWayIn: null, reach: 0.05f));
        }

        /// <summary>A party at sea before a place without a port: however near the gate is, it cannot go in.</summary>
        [Fact]
        public void WithoutAWayIn_ThePartyIsNotThere()
        {
            Assert.False(EncounterRule.IsAtSettlement(inside: false, besieging: false, distanceToTheWayIn: null, reach: 1f));
        }
    }
}
