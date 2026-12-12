using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// How someone stands to the player (round 106). The game has three relations for the
    /// people of a scene, by its own names: neutral, friendly, enemy. Enemy is the engine's
    /// own test. Friendly is being on the player's own team or on a team of the player's
    /// side. Everyone else is neutral: townsfolk and guards, who are on no team, and since
    /// round 145 also whoever is on a team that is neither an enemy's nor of the player's
    /// side.
    /// </summary>
    public class PersonRelationTests
    {
        /// <summary>The two sides of a battle, as numbers of the tests' own. A team of no side, and no team, have none.</summary>
        private const int Defenders = 0, Attackers = 1;

        [Theory]
        [InlineData(true, Attackers, Defenders)]
        [InlineData(false, Attackers, Defenders)]
        [InlineData(false, Defenders, Defenders)]
        [InlineData(true, null, null)]
        [InlineData(false, null, Defenders)]
        public void TheEnginesEnemyTestComesFirst_WhateverTheTeams(bool isPlayersTeam, int? side, int? playersSide)
        {
            Assert.Equal(PersonRelation.Hostile, PersonRelationRule.Classify(true, isPlayersTeam, side, playersSide));
        }

        [Theory]
        [InlineData(Defenders)]
        [InlineData(Attackers)]
        [InlineData(null)] // an archery round puts every archer on a team of no side, the player too
        public void WhoeverIsOnThePlayersOwnTeamIsFriendly_AlsoWhereThatTeamHasNoSide(int? side)
        {
            Assert.Equal(PersonRelation.Friendly, PersonRelationRule.Classify(false, isPlayersTeam: true, side, side));
        }

        [Theory]
        [InlineData(Defenders)]
        [InlineData(Attackers)]
        public void AnotherTeamOfThePlayersSideIsFriendly(int side)
        {
            // Allies in a battle, and a scene's friendly people: the game puts those on
            // the allied team, which has the player's side.
            Assert.Equal(PersonRelation.Friendly, PersonRelationRule.Classify(false, isPlayersTeam: false, side, side));
        }

        /// <summary>
        /// Round 145, read from the game's code (v1.5.7): an arena's practice fighters are on
        /// attackers' teams and the player on the defenders', and until the player joins
        /// the game sets those teams to be no enemies. Before this round "on a team and no
        /// enemy" made them friendly, and with pulses on they chimed as friends.
        /// </summary>
        [Theory]
        [InlineData(Attackers, Defenders)]
        [InlineData(Defenders, Attackers)]
        public void ATeamOfTheOtherSideThatIsNoEnemyNowIsNeutral(int side, int playersSide)
        {
            Assert.Equal(PersonRelation.Neutral, PersonRelationRule.Classify(false, isPlayersTeam: false, side, playersSide));
        }

        [Fact]
        public void TeamsOfNoSideShareNoSide()
        {
            // The other archers of an archery round: each on a team of no side, like the
            // player, and no enemies of anybody.
            Assert.Equal(PersonRelation.Neutral, PersonRelationRule.Classify(false, isPlayersTeam: false, side: null, playersSide: null));
        }

        [Theory]
        [InlineData(Defenders)]
        [InlineData(Attackers)]
        [InlineData(null)]
        public void WhoeverIsOnNoTeamIsNeutral(int? playersSide)
        {
            Assert.Equal(PersonRelation.Neutral, PersonRelationRule.Classify(false, isPlayersTeam: false, side: null, playersSide));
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
