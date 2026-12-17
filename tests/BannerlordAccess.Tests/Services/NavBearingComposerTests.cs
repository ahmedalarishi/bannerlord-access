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
        [InlineData(12.4, 12)]
        [InlineData(12.6, 13)]
        [InlineData(-12.6, -13)]
        public void AnAngleIsSpokenInTheNearestWholeDegrees(double degrees, int expected)
        {
            double radians = degrees * System.Math.PI / 180.0;
            float east = (float)System.Math.Sin(radians);
            float north = (float)System.Math.Cos(radians);

            Assert.Equal(expected, NavBearingComposer.WholeDegrees(0f, 1f, east, north));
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
        [InlineData(0, "straight ahead")]
        [InlineData(-12, "slightly left")]
        [InlineData(90, "right")]
        [InlineData(-121, "behind you to the left")]
        [InlineData(180, "behind you")]
        public void ADirectionCanBeSaidWithoutItsDegrees(int signedDegrees, string expected)
        {
            Assert.Equal(expected, NavBearingComposer.DirectionWords(signedDegrees));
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

        [Fact]
        public void AimHintTellsHowFarToTiltTowardTheTarget()
        {
            // Ground target 10 m ahead, eyes at 1.7 m, currently aiming level:
            // the line to the target is ~9.6 degrees below the aim.
            string composed = NavBearingComposer.ComposeTarget(
                "Target", 0f, 0f, 0f, 0f, 1f, 0f, 10f, 0f, 1, 1,
                eyeZ: 1.7f, aimPitchRadians: 0f);
            Assert.Equal("Target, straight ahead, 10 meters, aim 10 degrees down, 1 of 1.", composed);
        }

        [Fact]
        public void AimHintSaysUpWhenTargetIsAboveTheAim()
        {
            // Aiming 5 degrees below level at a level target line.
            string composed = NavBearingComposer.ComposeTarget(
                "Target", 0f, 0f, 0f, 0f, 1f, 0f, 20f, 1.7f, 1, 1,
                eyeZ: 1.7f, aimPitchRadians: -0.0872665f);
            Assert.Equal("Target, straight ahead, 20 meters, aim 5 degrees up, 1 of 1.", composed);
        }

        /// <summary>
        /// Round 107: where the thing to look at is not the place to walk to (a person's
        /// chest above their feet, a horse's body beside the mounting spot), the aim is
        /// read to the point the facing key turns to, so the two never disagree.
        /// </summary>
        [Fact]
        public void AimHintIsReadToThePointTheFacingKeyTurnsTo()
        {
            // A person 10 m ahead, feet at 0, chest at 1.3 m; eyes at 1.7 m, aiming level.
            // To the feet it would be 10 degrees down; to the chest it is 2.
            string composed = NavBearingComposer.ComposeTarget(
                "Looter", 0f, 0f, 0f, 0f, 1f, 0f, 10f, 0f, 1, 1,
                eyeZ: 1.7f, aimPitchRadians: 0f, aimAt: (0f, 10f, 1.3f));
            Assert.Equal("Looter, straight ahead, 10 meters, aim 2 degrees down, 1 of 1.", composed);

            // Aiming at the chest already: nothing to say.
            string onChest = NavBearingComposer.ComposeTarget(
                "Looter", 0f, 0f, 0f, 0f, 1f, 0f, 10f, 0f, 1, 1,
                eyeZ: 1.7f, aimPitchRadians: (float)System.Math.Atan2(1.3 - 1.7, 10.0), aimAt: (0f, 10f, 1.3f));
            Assert.Equal("Looter, straight ahead, 10 meters, 1 of 1.", onChest);
        }

        [Fact]
        public void AimHintOmittedWhenOnTargetOrUnknown()
        {
            // Aim matches the target line exactly.
            float pitchToTarget = (float)System.Math.Atan2(-1.7, 10.0);
            string onTarget = NavBearingComposer.ComposeTarget(
                "Target", 0f, 0f, 0f, 0f, 1f, 0f, 10f, 0f, 1, 1,
                eyeZ: 1.7f, aimPitchRadians: pitchToTarget);
            Assert.Equal("Target, straight ahead, 10 meters, 1 of 1.", onTarget);

            // No aim supplied: hint absent.
            string unknown = NavBearingComposer.ComposeTarget(
                "Target", 0f, 0f, 0f, 0f, 1f, 0f, 10f, 0f, 1, 1, eyeZ: 1.7f);
            Assert.Equal("Target, straight ahead, 10 meters, 1 of 1.", unknown);
        }
    }
}
