using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Turning a ridden horse onto a direction the way a rider does it (round 107, the
    /// user's ask: naturally, not at once). The mod holds the turn for the rider, frame by
    /// frame, until the horse faces there; the horse turns at its own rate. The rider's own
    /// steering always wins, and the turn gives up after a while.
    /// </summary>
    public class MountSteeringTests
    {
        private static readonly DateTime Start = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

        private static DateTime After(double seconds) => Start.AddSeconds(seconds);

        [Fact]
        public void WithoutATurnAskedFor_NothingIsHeld()
        {
            var steering = new MountSteering();

            Assert.False(steering.Active);
            Assert.Equal(MountSteering.Steer.None, steering.Tick(true, false, 0f, 1f, Start, out string? say));
            Assert.Null(say);
        }

        [Theory]
        [InlineData(1f, 0f, "Right")]   // heading north, the path leads east
        [InlineData(-1f, 0f, "Left")]   // the path leads west
        [InlineData(0.5f, -1f, "Right")] // behind and a little to the right: the short way is right
        [InlineData(-0.5f, -1f, "Left")]
        public void TheTurnIsHeldTowardTheSideThePathLiesOn_TheShortWay(float towardX, float towardY, string expected)
        {
            var steering = new MountSteering();
            steering.Begin(towardX, towardY, Start);

            Assert.True(steering.Active);
            Assert.Equal(expected, steering.Tick(true, false, 0f, 1f, After(0.1), out string? say).ToString());
            Assert.Null(say);
            Assert.True(steering.Active);
        }

        [Fact]
        public void OnceTheHorseFacesThere_TheTurnEndsAndSaysSo()
        {
            var steering = new MountSteering();
            steering.Begin(1f, 0f, Start);
            Assert.Equal(MountSteering.Steer.Right, steering.Tick(true, false, 0f, 1f, After(0.1), out _));

            // Four degrees short of east: within what counts as there.
            float headingX = (float)Math.Cos(4 * Math.PI / 180), headingY = (float)Math.Sin(4 * Math.PI / 180);
            Assert.Equal(MountSteering.Steer.None, steering.Tick(true, false, headingX, headingY, After(1.5), out string? say));
            Assert.Equal("Horse on course.", say);
            Assert.False(steering.Active);

            // And it stays ended: nothing more is held or said.
            Assert.Equal(MountSteering.Steer.None, steering.Tick(true, false, 0f, 1f, After(2), out say));
            Assert.Null(say);
        }

        [Fact]
        public void AHorseThatFacesThereAlready_IsOnCourseAtOnce()
        {
            var steering = new MountSteering();
            steering.Begin(0f, 1f, Start);

            Assert.Equal(MountSteering.Steer.None, steering.Tick(true, false, 0.02f, 1f, After(0.02), out string? say));
            Assert.Equal("Horse on course.", say);
        }

        [Fact]
        public void TheRidersOwnSteeringEndsTheTurnWithoutAWord()
        {
            var steering = new MountSteering();
            steering.Begin(1f, 0f, Start);

            Assert.Equal(MountSteering.Steer.None, steering.Tick(true, riderSteers: true, 0f, 1f, After(0.5), out string? say));
            Assert.Null(say);
            Assert.False(steering.Active);
        }

        [Fact]
        public void OffTheHorse_TheTurnEndsWithoutAWord()
        {
            var steering = new MountSteering();
            steering.Begin(1f, 0f, Start);

            Assert.Equal(MountSteering.Steer.None, steering.Tick(mounted: false, false, 0f, 1f, After(0.5), out string? say));
            Assert.Null(say);
            Assert.False(steering.Active);
        }

        [Fact]
        public void ATurnThatDoesNotEnd_IsGivenUpAndSaid()
        {
            var steering = new MountSteering();
            steering.Begin(1f, 0f, Start);

            Assert.Equal(MountSteering.Steer.Right, steering.Tick(true, false, 0f, 1f, After(MountSteering.GiveUpAfter.TotalSeconds - 0.1), out string? say));
            Assert.Null(say);
            Assert.Equal(MountSteering.Steer.None, steering.Tick(true, false, 0f, 1f, After(MountSteering.GiveUpAfter.TotalSeconds + 0.1), out say));
            Assert.Equal("The horse has not finished the turn.", say);
            Assert.False(steering.Active);
        }

        [Fact]
        public void ANewTurnReplacesTheOneUnderWay_AndADirectionOfNoLengthIsNoTurn()
        {
            var steering = new MountSteering();
            steering.Begin(1f, 0f, Start);
            steering.Begin(-1f, 0f, After(1));
            Assert.Equal(MountSteering.Steer.Left, steering.Tick(true, false, 0f, 1f, After(1.1), out _));

            steering.Begin(0f, 0f, After(2));
            Assert.False(steering.Active);

            steering.Begin(1f, 0f, After(3));
            steering.Cancel();
            Assert.False(steering.Active);
        }
    }
}
