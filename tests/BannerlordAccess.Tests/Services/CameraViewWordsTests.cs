using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The camera key (round 109). The mod said "Camera switched." at every press of R,
    /// which did not say which of the two views the player was left in, and a sighted
    /// player sees that at once. It matters: the game hears from the camera, a few steps
    /// behind the character in third person, and every start of the game begins in third
    /// person. The line now names the view.
    /// </summary>
    public class CameraViewWordsTests
    {
        [Fact]
        public void FirstPersonIsNamed()
        {
            Assert.Equal("First person view.", CameraViewWords.Describe(firstPerson: true));
        }

        [Fact]
        public void ThirdPersonIsNamed()
        {
            Assert.Equal("Third person view.", CameraViewWords.Describe(firstPerson: false));
        }

        [Fact]
        public void LevelingTheViewIsSaid()
        {
            Assert.Equal("View leveled.", CameraViewWords.Leveled);
        }

        [Theory]
        [InlineData(0f, "Level.")]
        [InlineData(0.004f, "Level.")]
        [InlineData(-0.004f, "Level.")]
        [InlineData(0.0174533f, "Up 1 degree.")]
        [InlineData(-0.0174533f, "Down 1 degree.")]
        [InlineData(0.1745329f, "Up 10 degrees.")]
        [InlineData(-0.7853982f, "Down 45 degrees.")]
        public void ThePitchIsSaidInWholeDegrees_UpOrDown(float radians, string expected)
        {
            Assert.Equal(expected, CameraViewWords.Pitch(radians));
        }
    }
}
