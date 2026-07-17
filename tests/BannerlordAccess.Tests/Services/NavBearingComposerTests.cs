using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class NavBearingComposerTests
    {
        // Coordinate convention (TaleWorlds world space, ground plane): X east, Y north.
        // Positive signed angle = target is to the player's right.

        [Theory]
        [InlineData(0f, 1f, 0f, 1f, 0)]      // facing north, target north: dead ahead
        [InlineData(0f, 1f, 1f, 0f, 90)]     // facing north, target east: right 90
        [InlineData(0f, 1f, -1f, 0f, -90)]   // facing north, target west: left 90
        [InlineData(1f, 0f, 0f, 1f, -90)]    // facing east, target north: left 90
        [InlineData(0f, 1f, 0f, -1f, 180)]   // facing north, target south: behind
        [InlineData(0f, 1f, 1f, 1f, 45)]     // facing north, target northeast: right 45
        public void SignedAngleMatchesConvention(float facingX, float facingY, float toX, float toY, int expected)
        {
            double angle = NavBearingComposer.SignedAngleDegrees(facingX, facingY, toX, toY);
            Assert.Equal(expected, (int)System.Math.Round(angle));
        }

        [Theory]
        [InlineData(0, "straight ahead")]
        [InlineData(2, "straight ahead")]
        [InlineData(-2, "straight ahead")]
        [InlineData(3, "slightly right, 3 degrees")]
        [InlineData(-12, "slightly left, 12 degrees")]
        [InlineData(30, "slightly right, 30 degrees")]
        [InlineData(31, "right, 31 degrees")]
        [InlineData(-90, "left, 90 degrees")]
        [InlineData(120, "right, 120 degrees")]
        [InlineData(121, "behind you to the right, 121 degrees")]
        [InlineData(-165, "behind you to the left, 165 degrees")]
        [InlineData(166, "behind you, 166 degrees")]
        [InlineData(180, "behind you, 180 degrees")]
        [InlineData(-180, "behind you, 180 degrees")]
        public void DirectionWordsFollowDegreeBands(int signedDegrees, string expected)
        {
            Assert.Equal(expected, NavBearingComposer.DescribeDirection(signedDegrees));
        }

        [Theory]
        [InlineData(1.4f, "1 meter")]
        [InlineData(0.3f, "1 meter")] // never speak "0 meters"
        [InlineData(2.6f, "3 meters")]
        [InlineData(40.4f, "40 meters")]
        public void DistancesRoundToWholeMeters(float meters, string expected)
        {
            Assert.Equal(expected, NavBearingComposer.DescribeDistance(meters));
        }

        [Fact]
        public void ComposeTargetJoinsNameDirectionDistanceAndPosition()
        {
            string composed = NavBearingComposer.ComposeTarget(
                "Bow training",
                playerX: 0f, playerY: 0f, playerZ: 0f,
                facingX: 0f, facingY: 1f,
                targetX: 0f, targetY: 40f, targetZ: 0f,
                position: 1, total: 3);
            Assert.Equal("Bow training, straight ahead, 40 meters, 1 of 3.", composed);
        }

        [Fact]
        public void ComposeTargetSpeaksElevationOnlyWhenSignificant()
        {
            string above = NavBearingComposer.ComposeTarget(
                "Rampart", 0f, 0f, 0f, 0f, 1f, 0f, 40f, 5f, 1, 1);
            Assert.Equal("Rampart, straight ahead, 40 meters, above you, 1 of 1.", above);

            string below = NavBearingComposer.ComposeTarget(
                "Cellar", 0f, 0f, 10f, 0f, 1f, 0f, 40f, 0f, 1, 1);
            Assert.Equal("Cellar, straight ahead, 41 meters, below you, 1 of 1.", below);

            string level = NavBearingComposer.ComposeTarget(
                "Gate", 0f, 0f, 0f, 0f, 1f, 0f, 40f, 2.9f, 1, 1);
            Assert.Equal("Gate, straight ahead, 40 meters, 1 of 1.", level);
        }

        [Fact]
        public void ComposeTargetUsesAngleFromPlayerToTarget()
        {
            // Player at origin facing north; target due east at 30 meters.
            string composed = NavBearingComposer.ComposeTarget(
                "Melee training", 0f, 0f, 0f, 0f, 1f, 30f, 0f, 0f, 2, 4);
            Assert.Equal("Melee training, right, 90 degrees, 30 meters, 2 of 4.", composed);
        }

        [Fact]
        public void ComposeArrivalNamesTheTarget()
        {
            Assert.Equal("Reached Bow training.", NavBearingComposer.ComposeArrival("Bow training"));
        }
    }
}
