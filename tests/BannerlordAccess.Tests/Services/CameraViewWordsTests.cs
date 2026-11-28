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
    }
}
