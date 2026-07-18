using BannerlordAccess.Input;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    public class HoldRepeatTrackerTests
    {
        private readonly HoldRepeatTracker _tracker = new HoldRepeatTracker(holdDelaySeconds: 0.35f);

        [Fact]
        public void PressEdgeFiresOnceImmediately()
        {
            var first = _tracker.Update(isDown: true, dt: 0.016f);
            Assert.True(first.PressedEdge);
            Assert.Equal(0f, first.ContinuousSeconds, 4);

            var second = _tracker.Update(isDown: true, dt: 0.016f);
            Assert.False(second.PressedEdge);
        }

        [Fact]
        public void ShortTapProducesNoContinuousTurn()
        {
            _tracker.Update(isDown: true, dt: 0.016f);
            _tracker.Update(isDown: true, dt: 0.1f);
            var release = _tracker.Update(isDown: false, dt: 0.016f);

            Assert.True(release.Released);
            Assert.Equal(0f, release.ContinuousSeconds, 4);
        }

        [Fact]
        public void HoldingPastTheDelayYieldsContinuousSeconds()
        {
            _tracker.Update(isDown: true, dt: 0.016f);   // press edge
            _tracker.Update(isDown: true, dt: 0.3f);     // still inside the delay
            var partial = _tracker.Update(isDown: true, dt: 0.1f); // crosses the 0.35s delay by 0.05s
            Assert.Equal(0.05f, partial.ContinuousSeconds, 4);

            var steady = _tracker.Update(isDown: true, dt: 0.1f);  // fully continuous now
            Assert.Equal(0.1f, steady.ContinuousSeconds, 4);
        }

        [Fact]
        public void ReleaseSignalsOnceAndRearms()
        {
            _tracker.Update(isDown: true, dt: 0.016f);
            var release = _tracker.Update(isDown: false, dt: 0.016f);
            Assert.True(release.Released);

            var idle = _tracker.Update(isDown: false, dt: 0.016f);
            Assert.False(idle.Released);

            var again = _tracker.Update(isDown: true, dt: 0.016f);
            Assert.True(again.PressedEdge);
        }

        [Fact]
        public void IdleProducesNothing()
        {
            var idle = _tracker.Update(isDown: false, dt: 0.5f);
            Assert.False(idle.PressedEdge);
            Assert.False(idle.Released);
            Assert.Equal(0f, idle.ContinuousSeconds, 4);
        }
    }
}
