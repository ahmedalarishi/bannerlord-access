using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Pure path-guidance logic over navmesh corner lists (the user's dynamic
    /// navigation design): pick the next corner worth walking toward, sum the true
    /// walking distance, and compose the spoken instructions. Guidance points at the
    /// path, never handholds — the game's own pathfinder supplies the corners.
    /// </summary>
    public class PathGuideTests
    {
        private static IReadOnlyList<(float X, float Y)> Corners(params (float X, float Y)[] corners) => corners;

        [Fact]
        public void NextCornerIndex_SkipsCornersAlreadyReached()
        {
            // Standing almost on the first corner: the instruction is the SECOND corner.
            int index = PathGuide.NextCornerIndex(0f, 0f, Corners((0f, 1f), (0f, 10f), (0f, 20f)));

            Assert.Equal(1, index);
        }

        [Fact]
        public void NextCornerIndex_KeepsTheLastCornerEvenWhenClose()
        {
            // Everything within the reached radius: the destination itself remains.
            int index = PathGuide.NextCornerIndex(0f, 0f, Corners((0f, 1f), (1f, 1f)));

            Assert.Equal(1, index);
        }

        [Fact]
        public void NextCornerIndex_EmptyPathHasNoCorner()
        {
            Assert.Equal(-1, PathGuide.NextCornerIndex(0f, 0f, Corners()));
        }

        [Fact]
        public void RemainingDistance_SumsPlayerThroughCornersToTheEnd()
        {
            float distance = PathGuide.RemainingDistance(0f, 0f, Corners((0f, 10f), (10f, 10f)), 0);

            Assert.Equal(20f, distance, precision: 3);
        }

        [Fact]
        public void ComposePathTarget_SpeaksTheTurnThenTheTotal()
        {
            string text = PathGuide.ComposePathTarget(
                "Bow training",
                playerX: 0f, playerY: 0f, facingX: 0f, facingY: 1f,
                cornerX: 5f, cornerY: 0f,
                remainingDistance: 16.18f,
                position: 1, total: 3);

            Assert.Equal(
                "Bow training, path: right, 90 degrees, 5 meters to the turn, 16 meters to go, 1 of 3.",
                text);
        }

        [Fact]
        public void ComposeNextLeg_MidPath_SpeaksTurnAndTotal()
        {
            string text = PathGuide.ComposeNextLeg(
                "Bow training",
                playerX: 0f, playerY: 0f, facingX: 0f, facingY: 1f,
                cornerX: 0f, cornerY: 10f,
                remainingDistance: 30f,
                isFinal: false);

            Assert.Equal("Next: straight ahead, 10 meters to the turn, 30 meters to go.", text);
        }

        [Fact]
        public void ComposeNextLeg_FinalLeg_NamesTheTarget()
        {
            string text = PathGuide.ComposeNextLeg(
                "Bow training",
                playerX: 4.5f, playerY: 0f, facingX: 0f, facingY: 1f,
                cornerX: 0f, cornerY: 10f,
                remainingDistance: 10.97f,
                isFinal: true);

            Assert.Equal("Next: Bow training, slightly left, 24 degrees, 11 meters.", text);
        }

        [Fact]
        public void ComposeAfterSnap_MidPath_SpeaksDistances()
        {
            string text = PathGuide.ComposeAfterSnap(
                "Bow training", distanceToCorner: 5f, remainingDistance: 16.18f, isFinal: false);

            Assert.Equal("On path to Bow training: 5 meters to the turn, 16 meters to go.", text);
        }

        [Fact]
        public void ComposeAfterSnap_FinalLeg_TargetIsAhead()
        {
            string text = PathGuide.ComposeAfterSnap(
                "Bow training", distanceToCorner: 9f, remainingDistance: 9f, isFinal: true);

            Assert.Equal("Bow training straight ahead, 9 meters.", text);
        }
    }
}
