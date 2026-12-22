using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class MapTravelComposerTests
    {
        // Campaign map plane: X east, Y north. Compass is absolute (map north), 8 ways.
        [Theory]
        [InlineData(0f, 1f, "north")]
        [InlineData(1f, 1f, "northeast")]
        [InlineData(1f, 0f, "east")]
        [InlineData(1f, -1f, "southeast")]
        [InlineData(0f, -1f, "south")]
        [InlineData(-1f, -1f, "southwest")]
        [InlineData(-1f, 0f, "west")]
        [InlineData(-1f, 1f, "northwest")]
        public void CompassCoversEightDirections(float dx, float dy, string expected)
        {
            Assert.Equal(expected, MapTravelComposer.CompassWord(dx, dy));
        }

        [Theory]
        [InlineData(10f, 20f, "less than an hour away")]
        [InlineData(100f, 20f, "about 5 hours away")]
        [InlineData(20f, 20f, "about 1 hour away")]
        [InlineData(2400f, 20f, "about 5 days away")]
        public void EtaSpeaksHoursThenDays(float distance, float speed, string expected)
        {
            Assert.Equal(expected, MapTravelComposer.DescribeEta(distance, speed));
        }

        [Fact]
        public void EtaUnknownWhenSpeedIsZero()
        {
            Assert.Null(MapTravelComposer.DescribeEta(100f, 0f));
        }

        [Theory]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void EtaUnknownWhenDistanceIsNotFinite(float distance)
        {
            // A quest hero with no map position produced NaN distance in the field —
            // spoken as "about -2147483648 days away" ((int)NaN). Never again.
            Assert.Null(MapTravelComposer.DescribeEta(distance, 20f));
        }

        [Fact]
        public void ComposeDestinationOmitsDirectionAndEtaWhenPositionIsUnknown()
        {
            string composed = MapTravelComposer.ComposeDestination(
                "Adram", dx: float.NaN, dy: float.NaN, speedPerHour: 20f, position: 1, total: 34,
                detail: "Investigate 'Neretzes' Folly'");
            Assert.Equal("Adram, for Investigate 'Neretzes' Folly', 1 of 34.", composed);
        }

        [Fact]
        public void ComposeDestinationJoinsNameCompassEtaPosition()
        {
            // 10 east, 10 south of the party; distance ~14.14, speed 7.071 -> ~2 hours.
            string composed = MapTravelComposer.ComposeDestination(
                "Poros", dx: 10f, dy: -10f, speedPerHour: 7.071f, position: 3, total: 12);
            Assert.Equal("Poros, southeast, about 2 hours away, 3 of 12.", composed);
        }

        [Fact]
        public void ComposeDestinationOmitsEtaWhenUnknown()
        {
            string composed = MapTravelComposer.ComposeDestination(
                "Poros", dx: 10f, dy: -10f, speedPerHour: 0f, position: 3, total: 12);
            Assert.Equal("Poros, southeast, 3 of 12.", composed);
        }

        [Fact]
        public void ComposeDestinationIncludesQuestDetailWhenPresent()
        {
            // Quest targets carry their quest's title so a bare hero name still tells
            // the player why the entry exists.
            string composed = MapTravelComposer.ComposeDestination(
                "Radagos' Hideout", dx: 10f, dy: -10f, speedPerHour: 7.071f, position: 1, total: 2,
                detail: "Find the Hideout of Radagos' Gang");
            Assert.Equal(
                "Radagos' Hideout, southeast, about 2 hours away, for Find the Hideout of Radagos' Gang, 1 of 2.",
                composed);
        }

        [Fact]
        public void ComposeDestinationOmitsDetailWhenAbsent()
        {
            string composed = MapTravelComposer.ComposeDestination(
                "Poros", dx: 10f, dy: -10f, speedPerHour: 7.071f, position: 3, total: 12, detail: null);
            Assert.Equal("Poros, southeast, about 2 hours away, 3 of 12.", composed);
        }

        [Fact]
        public void ComposeDestinationSpeaksTheQuestNote()
        {
            // The map's question-mark issue marker on settlements, spoken (round 62).
            string composed = MapTravelComposer.ComposeDestination(
                "Poros", dx: 10f, dy: -10f, speedPerHour: 7.071f, position: 3, total: 12,
                detail: null, note: "2 quests available");
            Assert.Equal("Poros, southeast, about 2 hours away, 2 quests available, 3 of 12.", composed);
        }

        [Fact]
        public void APartysPlateStandsRightAfterItsName()
        {
            // Round 158: who it is and how strong comes before where it is. Beside a quest's title too.
            Assert.Equal(
                "Looters, hostile, 12 troops, west, about 2 hours away, 1 of 5.",
                MapTravelComposer.ComposeDestination(
                    "Looters", dx: -20f, dy: 0f, speedPerHour: 10f, position: 1, total: 5, plate: "hostile, 12 troops"));
            Assert.Equal(
                "Looters, hostile, 12 troops, west, about 2 hours away, for Rid the area of looters, 1 of 2.",
                MapTravelComposer.ComposeDestination(
                    "Looters", dx: -20f, dy: 0f, speedPerHour: 10f, position: 1, total: 2,
                    detail: "Rid the area of looters", plate: "hostile, 12 troops"));
        }

        /// <summary>
        /// Round 160, the owner's words: the place where the party stands has no direction and no way
        /// there. It had read as "north, less than an hour away", since no way at all counts as north.
        /// </summary>
        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(0.03f, 0.03f)]
        [InlineData(-2f, 1f)] // a siege camp, a little away from the gate
        public void WhereThePartyStands_TheRowSaysSoInPlaceOfTheWay(float dx, float dy)
        {
            Assert.Equal(
                "Poros, yours, your party is here, Southern Empire, 1 of 53.",
                MapTravelComposer.ComposeDestination(
                    "Poros", dx, dy, speedPerHour: 5f, position: 1, total: 53,
                    note: "Southern Empire", plate: "yours", isHere: true));
            Assert.Equal(
                "Poros, yours, your party is here, for Art of the Trade, Southern Empire, 1 of 30.",
                MapTravelComposer.ComposeDestination(
                    "Poros", dx, dy, speedPerHour: 5f, position: 1, total: 30,
                    detail: "Art of the Trade", note: "Southern Empire", plate: "yours", isHere: true));
            Assert.Equal(
                "Poros, your party is here, 1 of 2.",
                MapTravelComposer.ComposeDestination("Poros", dx, dy, speedPerHour: 5f, position: 1, total: 2, isHere: true));
        }

        /// <summary>
        /// Round 158: the game's tooltip begins with the name of what it is about. That is the
        /// chosen one's, or a battle's that names it. Else the chosen name goes first.
        /// </summary>
        [Theory]
        [InlineData("Poros", "Poros. Owner. Clan: Leonipardes", "Poros. Owner. Clan: Leonipardes.")]
        [InlineData("Poros", "Poros's Siege. Attackers: Vlandia", "Poros's Siege. Attackers: Vlandia.")]
        [InlineData("Looters", "Field Battle. Attackers: Looters", "Looters. Field Battle. Attackers: Looters.")]
        [InlineData("Ira", "Poros. Owner. Clan: Leonipardes.", "Ira. Poros. Owner. Clan: Leonipardes.")]
        public void DetailsBeginWithTheChosenName(string name, string tooltip, string expected)
        {
            Assert.Equal(expected, MapTravelComposer.ComposeDetails(name, tooltip));
        }

        [Fact]
        public void TravelStartedMentionsPauseOnlyWhenPaused()
        {
            Assert.Equal(
                "Traveling to Poros, about 2 hours away. Time is paused, press Space to start.",
                MapTravelComposer.ComposeTravelStarted("Poros", "about 2 hours away", timePaused: true));
            Assert.Equal(
                "Traveling to Poros, about 2 hours away.",
                MapTravelComposer.ComposeTravelStarted("Poros", "about 2 hours away", timePaused: false));
            Assert.Equal(
                "Traveling to Poros.",
                MapTravelComposer.ComposeTravelStarted("Poros", null, timePaused: false));
        }

        [Fact]
        public void TravelToAPointSaysThere()
        {
            // Round 85: Enter on the point the camera just read.
            Assert.Equal(
                "Traveling there, about 2 hours away. Time is paused, press Space to start.",
                MapTravelComposer.ComposeTravelStartedToPoint("about 2 hours away", timePaused: true));
            Assert.Equal(
                "Traveling there. Time is locked by the game.",
                MapTravelComposer.ComposeTravelStartedToPoint(null, timePaused: true, timeLocked: true));
            Assert.Equal("Traveling there.", MapTravelComposer.ComposeTravelStartedToPoint(null, timePaused: false));
        }

        [Fact]
        public void TravelStartedWarnsWhenTimeIsLocked()
        {
            // The game's TimeControlMode setter refuses changes while TimeControlModeLock
            // is up (story screens, forced encounters) — telling the player to press Space
            // would be a lie then.
            Assert.Equal(
                "Traveling to Poros, about 2 hours away. Time is locked by the game.",
                MapTravelComposer.ComposeTravelStarted(
                    "Poros", "about 2 hours away", timePaused: true, timeLocked: true));
        }
    }
}
