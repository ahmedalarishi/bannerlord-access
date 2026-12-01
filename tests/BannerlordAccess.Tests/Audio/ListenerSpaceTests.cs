using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// A point of the world as the listener has it: meters to the right, up and ahead
    /// (round 111). The path beacon and the sweep place their sounds through this one
    /// piece, so "right" is the same right for both. The world's ground is x to the east
    /// and y to the north, as the game has it; the listener's "ahead" is where their
    /// movement goes.
    /// </summary>
    public class ListenerSpaceTests
    {
        private static readonly ListenerPose HeadingNorth = new ListenerPose(10f, 20f, 3f, 0f, 1f);

        [Fact]
        public void APointAlongTheHeading_IsAhead()
        {
            Assert.True(ListenerSpace.TryPlace(HeadingNorth, 10f, 26f, 3f, out float right, out float up, out float ahead));

            Assert.Equal(0f, right, 4);
            Assert.Equal(0f, up, 4);
            Assert.Equal(6f, ahead, 4);
        }

        [Fact]
        public void HeadingNorth_EastIsToTheRight_AndWestToTheLeft()
        {
            ListenerSpace.TryPlace(HeadingNorth, 15f, 20f, 3f, out float right, out _, out float ahead);
            Assert.Equal(5f, right, 4);
            Assert.Equal(0f, ahead, 4);

            ListenerSpace.TryPlace(HeadingNorth, 6f, 20f, 3f, out right, out _, out _);
            Assert.Equal(-4f, right, 4);
        }

        [Fact]
        public void HeadingEast_NorthIsToTheLeft_AndSouthToTheRight()
        {
            var headingEast = new ListenerPose(0f, 0f, 0f, 1f, 0f);

            ListenerSpace.TryPlace(headingEast, 0f, 5f, 0f, out float right, out _, out float ahead);
            Assert.Equal(-5f, right, 4);
            Assert.Equal(0f, ahead, 4);

            ListenerSpace.TryPlace(headingEast, 3f, -4f, 0f, out right, out _, out ahead);
            Assert.Equal(4f, right, 4);
            Assert.Equal(3f, ahead, 4);
        }

        [Fact]
        public void APointBehind_HasANegativeAhead()
        {
            ListenerSpace.TryPlace(HeadingNorth, 10f, 12f, 3f, out _, out _, out float ahead);

            Assert.Equal(-8f, ahead, 4);
        }

        [Fact]
        public void HeightIsThePointsHeightAboveTheListener()
        {
            ListenerSpace.TryPlace(HeadingNorth, 10f, 26f, 7.5f, out _, out float up, out _);
            Assert.Equal(4.5f, up, 4);

            ListenerSpace.TryPlace(HeadingNorth, 10f, 26f, 1f, out _, out up, out _);
            Assert.Equal(-2f, up, 4);
        }

        [Fact]
        public void TheHeadingIsADirectionOnly_ItsLengthDoesNotMoveThePoint()
        {
            // A look that points steeply up or down has a short part along the ground.
            var shortHeading = new ListenerPose(10f, 20f, 3f, 0f, 0.2f);

            ListenerSpace.TryPlace(shortHeading, 13f, 24f, 3f, out float right, out _, out float ahead);

            Assert.Equal(3f, right, 4);
            Assert.Equal(4f, ahead, 4);
        }

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(float.NaN, 1f)]
        [InlineData(0f, float.NaN)]
        public void AHeadingThatIsNoDirection_PlacesNothing(float headingX, float headingY)
        {
            var nowhere = new ListenerPose(0f, 0f, 0f, headingX, headingY);

            Assert.False(ListenerSpace.TryPlace(nowhere, 1f, 1f, 0f, out _, out _, out _));
        }
    }
}
