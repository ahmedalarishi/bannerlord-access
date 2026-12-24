using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The people who have a list of their own among the bracket lists (round 167, the owner's
    /// word). The tutorial's trainers are the first: until then each stood under Hostile or
    /// Friendly, by the team the game had them on, and two of them went from one to the other.
    /// </summary>
    public class PersonGroupsTests
    {
        /// <summary>The five, by the names the game's code has for them (StoryMode's TrainingFieldMissionController).</summary>
        private static readonly string[] Trainers =
        {
            "tutorial_npc_basic_melee", "tutorial_npc_ranged", "tutorial_npc_mounted_ai",
            "tutorial_npc_advanced_melee_easy", "tutorial_npc_advanced_melee_normal",
        };

        /// <summary>In a bout the game puts a trainer on the enemy's team, and between bouts on the player's side: they stay where they are.</summary>
        [Theory]
        [InlineData(PersonRelation.Hostile)]
        [InlineData(PersonRelation.Friendly)]
        [InlineData(PersonRelation.Neutral)]
        public void ATrainerStandsUnderTrainers_WhateverSideTheyAreOn(PersonRelation relation)
        {
            foreach (string trainer in Trainers)
            {
                Assert.Equal("Trainers", PersonGroups.ListOf(trainer, relation));
            }
        }

        [Theory]
        [InlineData("tutorial_npc_brother")]
        [InlineData("townsman_empire")]
        [InlineData("tutorial_npc_ranged_2")]
        [InlineData("TUTORIAL_NPC_RANGED")]
        [InlineData("")]
        [InlineData(null)]
        public void AnyoneElseStandsInTheListOfTheirSide(string? characterId)
        {
            Assert.Equal("Hostile", PersonGroups.ListOf(characterId, PersonRelation.Hostile));
            Assert.Equal("Friendly", PersonGroups.ListOf(characterId, PersonRelation.Friendly));
            Assert.Equal("Neutral", PersonGroups.ListOf(characterId, PersonRelation.Neutral));
        }

        /// <summary>
        /// Whoever the lists read as a trainer is in their list, and nobody else is. Held to the
        /// game as well: the ids are constants of its training field, so a trainer that an update
        /// renames, or a sixth one, fails here and not in the player's ear.
        /// </summary>
        [Fact]
        public void TheTrainersAreTheGamesOwn_AndEachHasAWordOfTheirOwn()
        {
            using var game = new GameMetadata();
            List<string> ofTheGame = game.Find("StoryMode.Missions.TrainingFieldMissionController")
                .GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(field => field.IsLiteral && field.FieldType.FullName == "System.String")
                .Select(field => (string?)field.GetRawConstantValue() ?? string.Empty)
                .Where(text => text.StartsWith("tutorial_npc_", StringComparison.Ordinal))
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(Trainers.OrderBy(id => id, StringComparer.Ordinal), ofTheGame);
            foreach (string trainer in Trainers)
            {
                Assert.EndsWith(" trainer", PersonNames.Of(trainer, "Training Master"), StringComparison.Ordinal);
            }
        }

        /// <summary>A list of their own is no side: a sound never goes by it.</summary>
        [Fact]
        public void TheirListIsNoneOfTheSides()
        {
            Assert.DoesNotContain(NavTargetCategories.Trainers, PersonRelationRule.Categories);
        }
    }
}
