using System.Globalization;
using System.Threading;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The identity of a thing in a scene (round 121): <see cref="SceneObjectId"/> says what it is for.</summary>
    public class SceneObjectIdTests
    {
        [Fact]
        public void TwoSeatsASpanApartAreTwoSeats()
        {
            // Both within one meter in every direction: whole meters gave them one id.
            string one = SceneObjectId.Of("chair", 41, false, 10.1f, 5.2f, 1f);
            string other = SceneObjectId.Of("chair", 42, false, 10.4f, 5.4f, 1f);

            Assert.NotEqual(one, other);
        }

        [Theory]
        [InlineData(0)] // the game counts from zero
        [InlineData(7)]
        public void AThingKeepsItsIdentityWhenItMoves(int number)
        {
            // A javelin that still rolls is the same javelin.
            Assert.Equal(
                SceneObjectId.Of("item", number, true, 10.1f, 5.2f, 1f),
                SceneObjectId.Of("item", number, true, 12.9f, 5.2f, 0.4f));
        }

        [Fact]
        public void TheScenesOwnThingsAndTheOnesMadeSinceAreNumberedApart()
        {
            Assert.NotEqual(
                SceneObjectId.Of("object", 7, false, 0f, 0f, 0f),
                SceneObjectId.Of("object", 7, true, 0f, 0f, 0f));
        }

        [Fact]
        public void WithoutANumberThePlaceTellsThemApart()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // writes a comma in numbers
                Assert.Equal("chair:at 10.1:5.2:1.0", SceneObjectId.Of("chair", -1, false, 10.1f, 5.2f, 1f));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }

            Assert.NotEqual(
                SceneObjectId.Of("chair", -1, false, 10.1f, 5.2f, 1f),
                SceneObjectId.Of("chair", -1, false, 10.4f, 5.4f, 1f));
        }
    }
}
