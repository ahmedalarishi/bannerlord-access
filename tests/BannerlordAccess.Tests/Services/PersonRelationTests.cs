using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// How someone stands to the player (round 106). The game has three relations for the
    /// people of a scene, by its own names: neutral, friendly, enemy. Neutral is being on
    /// no team at all (townsfolk, guards, spectators); friendly is being on a team that is
    /// not an enemy's (the player's own, or an allied one); enemy is the engine's own test.
    /// </summary>
    public class PersonRelationTests
    {
        [Theory]
        [InlineData(true, true, PersonRelation.Hostile)]
        [InlineData(true, false, PersonRelation.Hostile)]
        [InlineData(false, true, PersonRelation.Friendly)]
        [InlineData(false, false, PersonRelation.Neutral)]
        public void TheEnginesEnemyTestComesFirst_ThenBeingOnATeamAtAll(bool isEnemy, bool hasTeam, PersonRelation expected)
        {
            Assert.Equal(expected, PersonRelationRule.Classify(isEnemy, hasTeam));
        }

        [Fact]
        public void EachRelationHasItsOwnCategoryInTheBracketList()
        {
            Assert.Equal(NavTargetCategories.Hostile, PersonRelationRule.Category(PersonRelation.Hostile));
            Assert.Equal(NavTargetCategories.Friendly, PersonRelationRule.Category(PersonRelation.Friendly));
            Assert.Equal(NavTargetCategories.Neutral, PersonRelationRule.Category(PersonRelation.Neutral));
            Assert.Equal("Hostile", NavTargetCategories.Hostile);
            Assert.Equal("Friendly", NavTargetCategories.Friendly);
            Assert.Equal("Neutral", NavTargetCategories.Neutral);
        }
    }
}
