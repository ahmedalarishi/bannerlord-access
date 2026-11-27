using System;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The mixer runs on its own thread, so a paused, loading or frozen game would let a
    /// sound play on. The watchdog hears the game's tick as a heartbeat and asks for the
    /// device to be paused when the beat is stale, and resumed when it returns.
    /// </summary>
    public class SoundWatchdogTests
    {
        private static readonly TimeSpan Stale = TimeSpan.FromMilliseconds(250);

        /// <summary>A watchdog whose game ticked once and then stopped for longer than the limit.</summary>
        private static SoundWatchdog Stalled(out FakeClock clock)
        {
            clock = new FakeClock();
            var watchdog = new SoundWatchdog(clock, Stale);
            watchdog.Beat();
            clock.Advance(TimeSpan.FromMilliseconds(300));
            return watchdog;
        }

        [Fact]
        public void While_the_game_ticks_nothing_is_asked()
        {
            var clock = new FakeClock();
            var watchdog = new SoundWatchdog(clock, Stale);

            watchdog.Beat();
            clock.Advance(TimeSpan.FromMilliseconds(100));

            Assert.Equal(WatchdogAction.None, watchdog.Check());
            Assert.False(watchdog.Paused);
        }

        [Fact]
        public void A_game_that_stops_ticking_pauses_the_device_once()
        {
            SoundWatchdog watchdog = Stalled(out FakeClock clock);

            Assert.Equal(WatchdogAction.Pause, watchdog.Check());
            Assert.True(watchdog.Paused);
            clock.Advance(TimeSpan.FromMilliseconds(300));
            Assert.Equal(WatchdogAction.None, watchdog.Check());
        }

        [Fact]
        public void The_first_tick_after_a_stall_resumes_once()
        {
            SoundWatchdog watchdog = Stalled(out _);
            watchdog.Check();

            watchdog.Beat();

            Assert.Equal(WatchdogAction.Resume, watchdog.Check());
            Assert.False(watchdog.Paused);
            Assert.Equal(WatchdogAction.None, watchdog.Check());
        }

        [Fact]
        public void A_new_watchdog_counts_as_freshly_beaten()
        {
            var clock = new FakeClock();
            var watchdog = new SoundWatchdog(clock, Stale);

            clock.Advance(TimeSpan.FromMilliseconds(100));
            Assert.Equal(WatchdogAction.None, watchdog.Check());

            clock.Advance(TimeSpan.FromMilliseconds(200));
            Assert.Equal(WatchdogAction.Pause, watchdog.Check());
        }

        [Fact]
        public void Exactly_at_the_limit_the_beat_is_still_fresh()
        {
            var clock = new FakeClock();
            var watchdog = new SoundWatchdog(clock, Stale);
            watchdog.Beat();

            clock.Advance(Stale);

            Assert.Equal(WatchdogAction.None, watchdog.Check());
        }
    }
}
