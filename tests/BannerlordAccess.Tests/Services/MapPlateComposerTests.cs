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
            Assert.Null(MapPlateComposer.Settlement(null, null, hasTournament: false, null, null));
            Assert.Null(MapPlateComposer.Settlement("", " ", hasTournament: false, "", null));
        }

        /// <summary>The picture above the name first, then those beside it in the game's order, and whose it is last.</summary>
        [Fact]
        public void ASettlementsPlate_GivesItsPicturesInTheirOrder_AndItsKingdomLast()
        {
            Assert.Equal(
                "Sheep, quest available, Southern Empire",
                MapPlateComposer.Settlement(null, "Sheep", hasTournament: false, "quest available", "Southern Empire"));
            Assert.Equal(
                "Under Siege, tournament, 2 quests available, your quest here, Vlandia",
                MapPlateComposer.Settlement(
                    "Under Siege", null, hasTournament: true, "2 quests available, your quest here", "Vlandia"));
            Assert.Equal(
                "Southern Empire",
                MapPlateComposer.Settlement(null, null, hasTournament: false, null, "Southern Empire"));
        }
    }
}
