using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The sound check of step 1a: one key opens the sound device and says how it renders;
    /// the next press plays a tick on the left and then one on the right. Nothing is spoken
    /// between the press and the ticks, so speech cannot cover them. A device that cannot
    /// open is said aloud. A game that stops ticking pauses the device.
    /// </summary>
    public class SoundCheckTests
    {
        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();

        private SoundCheck Create() => new SoundCheck(_device, _speech, new LogService(_logSink), _clock);

        private string LastSpoken => _speech.Announced.Last().Text;

        /// <summary>A check whose first press has opened the device.</summary>
        private SoundCheck Opened()
        {
            SoundCheck check = Create();
            check.OnKey();
            return check;
        }

        /// <summary>The second press, and the game's ticks until the right tick has played.</summary>
        private void PlayBothTicks(SoundCheck check)
        {
            check.OnKey();
            check.Tick();
            _clock.Advance(SoundCheck.Gap);
            check.Tick();
        }

        [Fact]
        public void The_first_press_opens_the_device_and_says_how_it_renders()
        {
            SoundCheck check = Create();

            check.OnKey();

            Assert.Equal(1, _device.OpenCalls);
            Assert.Equal("Sound check ready, binaural. Press F11 again for a tick on the left, then one on the right.", LastSpoken);
            Assert.Empty(_device.Played);
        }

        [Fact]
        public void The_log_holds_everything_the_device_said_about_itself()
        {
            Create().OnKey();

            string line = _logSink.Entries.Single(entry => entry.Message.StartsWith("Sound output:", StringComparison.Ordinal)).Message;
            Assert.Contains("Test headphones", line);
            Assert.Contains("1.1 ALSOFT 1.25.2", line);
            Assert.Contains("binaural", line);
            Assert.Contains("48000", line);
        }

        [Fact]
        public void The_second_press_plays_left_then_right()
        {
            SoundCheck check = Opened();

            check.OnKey();
            check.Tick();

            Assert.Single(_device.Played);
            Assert.True(_device.Played[0].Right < 0, "the first tick is on the left");
            Assert.Equal(0f, _device.Played[0].Up);

            _clock.Advance(SoundCheck.Gap - TimeSpan.FromMilliseconds(50));
            check.Tick();
            Assert.Single(_device.Played);

            _clock.Advance(TimeSpan.FromMilliseconds(100));
            check.Tick();
            Assert.Equal(2, _device.Played.Count);
            Assert.True(_device.Played[1].Right > 0, "the second tick is on the right");
            Assert.Equal(-_device.Played[0].Right, _device.Played[1].Right);
        }

        [Fact]
        public void Nothing_is_spoken_between_the_press_and_the_ticks()
        {
            SoundCheck check = Opened();
            int spokenBefore = _speech.Announced.Count;

            PlayBothTicks(check);

            Assert.Equal(spokenBefore, _speech.Announced.Count);
        }

        [Fact]
        public void After_both_ticks_it_says_what_was_played()
        {
            SoundCheck check = Opened();
            PlayBothTicks(check);

            _clock.Advance(SoundCheck.WordsDelay);
            check.Tick();

            Assert.Equal("Left, then right.", LastSpoken);
        }

        [Fact]
        public void The_tick_is_one_stored_sound_played_twice()
        {
            SoundCheck check = Opened();

            PlayBothTicks(check);

            Assert.Single(_device.Buffers);
            Assert.Equal(_device.Played[0].Buffer, _device.Played[1].Buffer);
        }

        [Fact]
        public void A_device_that_cannot_open_is_said_aloud_and_logged()
        {
            _device.FailureOnOpen = "the sound library file is missing";
            SoundCheck check = Create();

            check.OnKey();

            Assert.Equal("Sound cues are not available: the sound library file is missing.", LastSpoken);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("the sound library file is missing"));
            Assert.Empty(_device.Played);
        }

        [Fact]
        public void After_a_failure_the_next_press_tries_again()
        {
            _device.FailureOnOpen = "no sound device could be opened";
            SoundCheck check = Create();
            check.OnKey();

            _device.FailureOnOpen = null;
            check.OnKey();

            Assert.Equal(2, _device.OpenCalls);
            Assert.StartsWith("Sound check ready", LastSpoken);
        }

        [Fact]
        public void Unattended_it_opens_says_what_comes_and_plays_without_a_key()
        {
            SoundCheck check = Create();

            check.RunUnattended();
            check.Tick();

            Assert.Equal(1, _device.OpenCalls);
            Assert.Equal("Sound check: a tick on the left, then one on the right.", LastSpoken);
            Assert.Empty(_device.Played);

            _clock.Advance(SoundCheck.UnattendedLead);
            check.Tick();
            _clock.Advance(SoundCheck.Gap);
            check.Tick();

            Assert.Equal(2, _device.Played.Count);
            Assert.True(_device.Played[0].Right < 0 && _device.Played[1].Right > 0);
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Sound check played: left, then right.");
        }

        [Fact]
        public void A_game_that_stops_ticking_pauses_the_device_and_its_return_resumes_it()
        {
            SoundCheck check = Opened();
            check.Tick();

            _clock.Advance(SoundCheck.StaleAfter + TimeSpan.FromMilliseconds(50));
            check.CheckWatchdog();
            check.CheckWatchdog();

            Assert.Equal(1, _device.PauseCalls);
            Assert.Equal(0, _device.ResumeCalls);

            check.Tick();
            check.CheckWatchdog();

            Assert.Equal(1, _device.ResumeCalls);
        }

        [Fact]
        public void The_watchdog_leaves_a_device_alone_that_was_never_opened()
        {
            SoundCheck check = Create();

            _clock.Advance(TimeSpan.FromSeconds(5));
            check.CheckWatchdog();

            Assert.Equal(0, _device.PauseCalls);
            Assert.Equal(0, _device.OpenCalls);
        }

        [Fact]
        public void Disposing_closes_an_open_device_and_drops_what_was_still_to_play()
        {
            SoundCheck check = Opened();
            check.OnKey();

            check.Dispose();
            _clock.Advance(TimeSpan.FromSeconds(2));
            check.Tick();

            Assert.Equal(1, _device.CloseCalls);
            Assert.False(_device.IsOpen);
            Assert.Empty(_device.Played.Skip(1));
        }

        [Fact]
        public void Disposing_without_ever_opening_touches_nothing()
        {
            Create().Dispose();

            Assert.Equal(0, _device.CloseCalls);
        }
    }
}
