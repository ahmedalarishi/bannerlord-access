using System;
using System.Linq;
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

        /// <summary>
        /// Round 144: a read that wants none of a person's categories asks for nobody.
        /// The list is every relation's category and no other, so a relation that is
        /// added later cannot be left out of it.
        /// </summary>
        [Fact]
        public void TheCategoriesAPersonCanHaveAreThoseOfTheRelations_EachOnce_AndNoOther()
        {
            string[] ofTheRelations = Enum.GetValues(typeof(PersonRelation)).Cast<PersonRelation>()
                .Select(PersonRelationRule.Category)
                .OrderBy(category => category, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(ofTheRelations, PersonRelationRule.Categories.OrderBy(category => category, StringComparer.Ordinal));
            Assert.Equal(3, PersonRelationRule.Categories.Count);
        }
    }
}
