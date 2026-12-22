using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The map lookup lines (round 84, reshaped in round 85 on the user's design): the
    /// glance the resting camera speaks is one short line — terrain, compass from the
    /// party, travel time; Period's details add the terrain's travel penalty, the
    /// nearest settlement, and on the party its own speed breakdown. Zoom reads as a
    /// camera height.
    /// </summary>
    public class MapLookupComposerTests
    {
        private static readonly MapDestination Poros = new MapDestination("poros", "Poros", 12f, 20f, MapDestinationCategories.Towns);

        /// <summary>The town at whose gate the party stands, a little beside the party itself.</summary>
        private static readonly MapDestination PorosWithTheParty =
            new MapDestination("poros", "Poros", 0f, 1f, MapDestinationCategories.Towns, isHere: true);

        [Fact]
        public void TheGlanceIsTerrainCompassAndTravelTime()
        {
            // The camera sits 20 units east of the party; speed 10 per hour.
            Assert.Equal(
                "Plain, east, about 2 hours away.",
                MapLookupComposer.ComposeGlance("Plain", 20f, 0f, 0f, 0f, 10f));
        }

        [Fact]
        public void TheGlanceOnThePartySaysSo_AndOffTheMapIsAllThatIsSaid()
        {
            Assert.Equal("Forest, your party is here.", MapLookupComposer.ComposeGlance("Forest", 0.5f, 0f, 0f, 0f, 10f));
            Assert.Equal("Off the map.", MapLookupComposer.ComposeGlance(null, 900f, 900f, 0f, 0f, 10f));
        }

        /// <summary>
        /// Round 147: under a town's walls the game has no ground, and the mod had said "Off the
        /// map." an hour's way from the party. The point is on the map, and reads like any other.
        /// </summary>
        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void WhereTheGameHasNoGround_ThatIsSaidInTheTerrainsPlace(string noName)
        {
            Assert.Equal(
                "No open ground, east, about 2 hours away.",
                MapLookupComposer.ComposeGlance(noName, 20f, 0f, 0f, 0f, 10f));
            Assert.Equal(
                "No open ground, east, about 1 hour away. Nearest settlement: Poros, north, about 2 hours away.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain(noName), 12f, 0f, 0f, 0f, 10f, Poros, partySpeed: null));
            Assert.Equal("No open ground", MapLookupComposer.Ground(noName));
        }

        [Fact]
        public void TheGroundAlone_IsTheGamesWord_OrThatThePointIsOffTheMap()
        {
            Assert.Equal("Plain", MapLookupComposer.Ground(" Plain "));
            Assert.Equal("Off the map.", MapLookupComposer.Ground(null));
        }

        /// <summary>The map's borders as the game has them: the edge itself is still on the map.</summary>
        [Theory]
        [InlineData(0f, 0f, true)]
        [InlineData(800f, 600f, true)]
        [InlineData(400f, 300f, true)]
        [InlineData(-0.1f, 300f, false)]
        [InlineData(800.1f, 300f, false)]
        [InlineData(400f, -0.1f, false)]
        [InlineData(400f, 600.1f, false)]
        public void APointIsOnTheMap_UpToItsBorders(float x, float y, bool onTheMap)
        {
            Assert.Equal(onTheMap, MapLookupComposer.IsOnTheMap(x, y, 0f, 0f, 800f, 600f));
        }

        [Fact]
        public void TheGlanceWithoutASpeedKeepsTheCompass()
        {
            Assert.Equal("Plain, east.", MapLookupComposer.ComposeGlance("Plain", 20f, 0f, 0f, 0f, 0f));
        }

        [Fact]
        public void TheDetailsAddThePenaltyAndTheNearestSettlement()
        {
            // 12 units east of the party; Poros 20 north of the camera point.
            Assert.Equal(
                "Forest, east, about 1 hour away. Slows travel by up to 30 percent. Nearest settlement: Poros, north, about 2 hours away.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain("Forest", 30), 12f, 0f, 0f, 0f, 10f, Poros, partySpeed: null));
        }

        [Fact]
        public void TheDetailsSkipAMissingPenaltyAndAMissingSettlement()
        {
            Assert.Equal(
                "Plain, east, about 1 hour away.",
                MapLookupComposer.ComposeDetails(new MapTerrain("Plain"), 12f, 0f, 0f, 0f, 10f, null, partySpeed: null));
        }

        [Fact]
        public void OnThePartyTheDetailsSpeakItsOwnSpeedBreakdownInsteadOfThePenalty()
        {
            // The party's tooltip already names the terrain line ("Forest: -1.38"), so
            // the general penalty sentence would only repeat it.
            Assert.Equal(
                "Forest, your party is here. Party Speed. Base: 4.6. Forest: -1.38. Total: 3.2. Nearest settlement: Poros, northeast, about 2 hours away.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain("Forest", 30), 0.5f, 0f, 0f, 0f, 10f, Poros,
                    partySpeed: "Party Speed. Base: 4.6. Forest: -1.38. Total: 3.2"));
        }

        /// <summary>
        /// Round 132: the party's speed loses a full stop at its end, the game's own in Japanese
        /// and Chinese too, before the nearest settlement follows. The game's tooltip ends in its
        /// total, with no mark (read from the game's code, v1.5.7); one is put after it here to
        /// hold the rule.
        /// </summary>
        [Fact]
        public void OnThePartyItsSpeedInChinese_LosesTheGamesOwnFullStop()
        {
            Assert.Equal(
                "Forest, your party is here. " + Speed + ": 3.2. Nearest settlement: Poros, northeast, about 2 hours away.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain("Forest", 30), 0.5f, 0f, 0f, 0f, 10f, Poros, partySpeed: Speed + ": 3.2" + FullStop));
        }

        /// <summary>
        /// Round 161, the owner's answer to Q105: at a town's gate the brackets say that the party is
        /// at the town, and this sentence still gave a direction and less than an hour.
        /// </summary>
        [Fact]
        public void OnThePartyAtASettlement_TheNearestOneIsWhereThePartyIs()
        {
            Assert.Equal(
                "Forest, your party is here. Party Speed. Total: 3.2. Nearest settlement: Poros, your party is here.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain("Forest", 30), 0.5f, 0f, 0f, 0f, 10f, PorosWithTheParty, partySpeed: "Party Speed. Total: 3.2"));
        }

        /// <summary>The sentence tells of the point under the camera: from any other point there is a way to the town, also while the party is in it.</summary>
        [Fact]
        public void AwayFromTheParty_TheTownItIsInHasADirection()
        {
            Assert.Equal(
                "Forest, east, about 2 hours away. Nearest settlement: Poros, west, about 2 hours away.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain("Forest"), 20f, 0f, 0f, 0f, 10f, PorosWithTheParty, partySpeed: null));
        }

        [Fact]
        public void OnThePartyWithoutABreakdownThePenaltyStillSpeaks()
        {
            Assert.Equal(
                "Forest, your party is here. Slows travel by up to 30 percent.",
                MapLookupComposer.ComposeDetails(
                    new MapTerrain("Forest", 30), 0.5f, 0f, 0f, 0f, 10f, null, partySpeed: null));
        }

        [Fact]
        public void DetailsOffTheMapAreAllThatIsSaid()
        {
            Assert.Equal("Off the map.", MapLookupComposer.ComposeDetails(null, 900f, 900f, 0f, 0f, 10f, Poros, null));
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

        [Fact]
        public void ZoomReadsAsCameraHeight_WithTheEndsNamed()
        {
            Assert.Equal("Camera height 50 percent.", MapLookupComposer.DescribeZoom(51.25f, 2.5f, 100f));
            Assert.Equal("Closest view.", MapLookupComposer.DescribeZoom(2.5f, 2.5f, 100f));
            Assert.Equal("Farthest view.", MapLookupComposer.DescribeZoom(100f, 2.5f, 100f));
            Assert.Equal("Camera height 5 percent.", MapLookupComposer.DescribeZoom(7.5f, 2.5f, 100f));
        }

        // Round 130, the owner's choice: one step out of the closest view said "Camera height 0
        // percent", as if nothing had moved. Near an end the height has one decimal, and between
        // the ends it never reads as an end itself.
        [Fact]
        public void NearAnEnd_TheHeightHasOneDecimal()
        {
            // A range of 1000 above the closest view, 2.5: one percent is 10.
            Assert.Equal("Camera height 0.2 percent.", MapLookupComposer.DescribeZoom(4.75f, 2.5f, 1002.5f));
            Assert.Equal("Camera height 0.5 percent.", MapLookupComposer.DescribeZoom(7.5f, 2.5f, 1002.5f));
            Assert.Equal("Camera height 99.6 percent.", MapLookupComposer.DescribeZoom(998.5f, 2.5f, 1002.5f));
            Assert.Equal("Camera height 1 percent.", MapLookupComposer.DescribeZoom(12.5f, 2.5f, 1002.5f));
            Assert.Equal("Camera height 99 percent.", MapLookupComposer.DescribeZoom(992.5f, 2.5f, 1002.5f));
        }

        [Fact]
        public void BetweenTheEnds_TheHeightNeverReadsAsAnEnd()
        {
            Assert.Equal("Camera height 0.1 percent.", MapLookupComposer.DescribeZoom(2.8f, 2.5f, 1002.5f));
            Assert.Equal("Camera height 99.9 percent.", MapLookupComposer.DescribeZoom(1002.2f, 2.5f, 1002.5f));
        }

        [Fact]
        public void ZoomWithoutARangeSaysOnlyTheDirectionOfChange()
        {
            Assert.Equal("Closer.", MapLookupComposer.DescribeZoom(20f, 2.5f, 2.5f, zoomingIn: true));
            Assert.Equal("Farther.", MapLookupComposer.DescribeZoom(20f, 2.5f, 2.5f, zoomingIn: false));
        }
    }
}
