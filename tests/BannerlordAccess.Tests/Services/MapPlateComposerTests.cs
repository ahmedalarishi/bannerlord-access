using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>Round 158: a row of the map's brackets says what the name plate on the screen shows.</summary>
    public class MapPlateComposerTests
    {
        [Theory]
        [InlineData(true, 12, "hostile, 12 troops")]
        [InlineData(true, 1, "hostile, 1 troop")]
        [InlineData(false, 45, "45 troops")]
        [InlineData(false, 0, "0 troops")] // every one of them wounded: the plate shows a 0
        [InlineData(true, null, "hostile")] // a question mark on the plate, or no plate of its own
        public void APartysPlate_SaysAnEnemyAndHowMany(bool isEnemy, int? troops, string expected)
        {
            Assert.Equal(expected, MapPlateComposer.Party(isEnemy, troops));
        }

        /// <summary>
        /// The color of a settlement's plate, asked in the plate's own order: red at war with you,
        /// green your own kingdom's, blue an ally's, and black for everyone else, which has no word
        /// (SettlementNameplateVM.RefreshRelationStatus, read from the game's code, v1.5.7).
        /// </summary>
        [Theory]
        [InlineData(true, false, false, "hostile")]
        [InlineData(false, true, false, "yours")]
        [InlineData(false, false, true, "allied")]
        [InlineData(true, true, true, "hostile")]
        [InlineData(false, true, true, "yours")]
        [InlineData(false, false, false, null)]
        public void ASettlementsColor_IsSaidAsItsSide(bool isAtWar, bool isYourKingdoms, bool isAllied, string? expected)
        {
            Assert.Equal(expected, MapPlateComposer.Side(isAtWar, isYourKingdoms, isAllied));
        }

        [Fact]
        public void APlateWithNothingToSay_AddsNothing()
        {
            Assert.Null(MapPlateComposer.Party(isEnemy: false, troops: null));
            Assert.Null(InRange(null, null, hasTournament: false, null, null));
            Assert.Null(InRange("", " ", hasTournament: false, "", null));
        }

        /// <summary>The picture above the name first, then those beside it in the game's order, and whose it is last.</summary>
        [Fact]
        public void ASettlementsPlate_GivesItsPicturesInTheirOrder_AndItsKingdomLast()
        {
            Assert.Equal(
                "Sheep, quest available, Southern Empire",
                InRange(null, "Sheep", hasTournament: false, "quest available", "Southern Empire"));
            Assert.Equal(
                "Under Siege, tournament, 2 quests available, your quest here, Vlandia",
                InRange("Under Siege", null, hasTournament: true, "2 quests available, your quest here", "Vlandia"));
            Assert.Equal(
                "Southern Empire",
                InRange(null, null, hasTournament: false, null, "Southern Empire"));
        }

        /// <summary>
        /// The pictures of a tournament and of the quests are on the screen only near the place
        /// (the owner's word, round 158). A siege, what a village produces and the banner show at any
        /// distance. A press of a bracket reads every place of the map, so what the screen does not
        /// show is not even asked for.
        /// </summary>
        [Fact]
        public void OutOfRange_ATournamentAndTheQuestsAreNotSaid_AndNotAskedFor()
        {
            var asked = new List<string>();
            string? plate = MapPlateComposer.Settlement(
                "Under Siege",
                "Sheep",
                isInRange: false,
                () => Asked("the tournament", true),
                () => Asked("the quests", "2 quests available, your quest here, part of your quest"),
                "Southern Empire");

            Assert.Equal("Under Siege, Sheep, Southern Empire", plate);
            Assert.Empty(asked);

            T Asked<T>(string what, T answer)
            {
                asked.Add(what);
                return answer;
            }
        }

        /// <summary>
        /// What the plate goes by (SettlementNameplateVM.RefreshDynamicProperties, read from the
        /// game's code, v1.5.7): near enough to the player's party, and for a hideout that it is found.
        /// </summary>
        [Theory]
        [InlineData(false, true, true, true)]
        [InlineData(false, true, false, false)] // a town far away: on the map, but out of the party's sight
        [InlineData(true, true, false, true)]
        [InlineData(true, false, true, false)]
        public void InRange_IsNearTheParty_AndForAHideoutThatItIsFound(
            bool isHideout, bool isVisible, bool isInspected, bool expected)
        {
            Assert.Equal(expected, MapPlateComposer.IsInRange(isHideout, isVisible, isInspected));
        }

        private static string? InRange(string? above, string? product, bool hasTournament, string? quests, string? kingdom)
        {
            return MapPlateComposer.Settlement(above, product, isInRange: true, () => hasTournament, () => quests, kingdom);
        }
    }
}
