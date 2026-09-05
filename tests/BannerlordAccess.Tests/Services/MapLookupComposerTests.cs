using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The map lookup line (round 84): terrain, the nearest settlement from the camera
    /// point with compass and travel time, and where the party is from there.
    /// </summary>
    public class MapLookupComposerTests
    {
        private static readonly MapDestination Poros = new MapDestination("poros", "Poros", 12f, 20f, MapDestinationCategories.Towns);

        [Fact]
        public void ReadsTerrainNearestSettlementAndTheParty()
        {
            // The camera sits 12 units east of the party; Poros is 20 units north of the camera; speed 10 per hour.
            Assert.Equal(
                "Steppe. Nearest: Poros, north, about 2 hours away. Your party: west, about 1 hour away.",
                MapLookupComposer.ComposeLookup("Steppe", 12f, 0f, 0f, 0f, 10f, Poros));
        }

        [Fact]
        public void OnThePartyItSaysSo()
        {
            Assert.Equal(
                "Forest. Nearest: Poros, northeast, about 2 hours away. Your party is here.",
                MapLookupComposer.ComposeLookup("Forest", 0.5f, 0f, 0f, 0f, 10f, Poros));
        }

        [Fact]
        public void WithoutASpeedTheCompassStandsAlone_AndWithoutSettlementsOnlyThePartySpeaks()
        {
            Assert.Equal(
                "Plain. Nearest: Poros, north. Your party: west.",
                MapLookupComposer.ComposeLookup("Plain", 12f, 0f, 0f, 0f, 0f, Poros));
            Assert.Equal(
                "Plain. Your party: west, about 1 hour away.",
                MapLookupComposer.ComposeLookup("Plain", 12f, 0f, 0f, 0f, 10f, null));
        }

        [Fact]
        public void OffTheMapIsAllThatIsSaid()
        {
            Assert.Equal("Off the map.", MapLookupComposer.ComposeLookup(null, 900f, 900f, 0f, 0f, 10f, Poros));
            Assert.Equal("Off the map.", MapLookupComposer.ComposeLookup("  ", 900f, 900f, 0f, 0f, 10f, Poros));
        }

        [Fact]
        public void NearestPicksTheClosestSettlement_IgnoringPartiesAndQuestTargets()
        {
            var destinations = new[]
            {
                new MapDestination("raiders", "Sea Raiders", 1f, 1f, MapDestinationCategories.Parties),
                new MapDestination("quest", "Radagos", 2f, 2f, MapDestinationCategories.QuestTargets),
                new MapDestination("far", "Ortysia", 50f, 0f, MapDestinationCategories.Towns),
                new MapDestination("near", "Tevea", 4f, 3f, MapDestinationCategories.Villages),
                new MapDestination("castle", "Drapand", -6f, 0f, MapDestinationCategories.Castles),
            };

            Assert.Equal("Tevea", MapLookupComposer.Nearest(destinations, 0f, 0f)?.Name);
            Assert.Null(MapLookupComposer.Nearest(new MapDestination[0], 0f, 0f));
        }
    }
}
