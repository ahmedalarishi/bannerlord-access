using System;
using System.Linq;
using System.Threading;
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
    ///
    /// Opening a device takes most of a second, so it happens away from the game's thread
    /// (round 102): the press returns at once, and the words come on the game's tick that
    /// finds the device open. In most tests here the opening ends inside the press, and
    /// the tick after it speaks; the tests at the end hold the opening back on purpose.
    /// </summary>
    public class SoundCheckTests
    {
        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();

        private SoundCheck Create(KeyBindings? keys = null) =>
            new SoundCheck(_device, _speech, new LogService(_logSink), _clock, opening => opening(), keys: keys);

        private string LastSpoken => _speech.Announced.Last().Text;

        /// <summary>A check whose first press has opened the device, and whose next tick has said so.</summary>
        private SoundCheck Opened()
        {
            SoundCheck check = Create();
            check.OnKey();
            check.Tick();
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

        // Round 107, from the first quiz session's log: at the main menu the game's tick
        // halts for about a third of a second every half minute, and with a limit of a
        // quarter second the device was paused each time, once in the middle of a quiz
        // sound. A halt that short is a hitch, not a stopped game.
        [Fact]
        public void A_hitch_of_a_third_of_a_second_does_not_pause_the_device()
        {
            SoundCheck check = Opened();

            _clock.Advance(TimeSpan.FromMilliseconds(350));
            check.CheckWatchdog();
            _clock.Advance(TimeSpan.FromMilliseconds(400));
            check.CheckWatchdog();

            Assert.Equal(0, _device.PauseCalls);
            Assert.True(SoundCheck.StaleAfter >= TimeSpan.FromSeconds(1));
        }

        // Round 106: the hearing quiz needs the same sound output. It asks for it here
        // and is told when it is there; the sound check's own invitation is not spoken.
        [Fact]
        public void Another_user_of_the_output_gets_it_opened_quietly_and_is_told_when_it_is_there()
        {
            SoundCheck check = Create();
            var told = new System.Collections.Generic.List<bool>();

            check.EnsureOpen(told.Add);
            Assert.Empty(told); // the outcome arrives on a tick of the game, never inside the call
            check.Tick();

            Assert.Equal(new[] { true }, told);
            Assert.Equal(1, _device.OpenCalls);
            Assert.Empty(_speech.Announced);

            // Open already: told at once, and nothing is opened twice.
            check.EnsureOpen(told.Add);
            Assert.Equal(new[] { true, true }, told);
            Assert.Equal(1, _device.OpenCalls);

            // And the sound check's own key now plays at once.
            check.OnKey();
            Assert.Single(_device.Played);
        }

        [Fact]
        public void Another_user_is_told_when_the_output_does_not_open_and_the_reason_is_spoken()
        {
            _device.FailureOnOpen = "no sound device could be opened";
            SoundCheck check = Create();
            var told = new System.Collections.Generic.List<bool>();

            check.EnsureOpen(told.Add);
            check.Tick();

            Assert.Equal(new[] { false }, told);
            Assert.Equal("Sound cues are not available: no sound device could be opened.", LastSpoken);
        }

        [Fact]
        public void The_first_press_opens_the_device_and_says_how_it_renders()
        {
            SoundCheck check = Create();

            check.OnKey();
            check.Tick();

            Assert.Equal(1, _device.OpenCalls);
            Assert.Equal("Sound check ready, binaural. Press F11 again for a tick on the left, then one on the right.", LastSpoken);
            Assert.Empty(_device.Played);
        }

        /// <summary>Round 153: the invitation to listen names the player's key for the check.</summary>
        [Fact]
        public void The_invitation_to_listen_names_the_players_key()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.With(AnywhereActions.SoundCheck.Slots[0], KeyChord.Ctrl(Key.F10)));
            SoundCheck check = Create(keys);

            check.OnKey();
            check.Tick();

            Assert.Equal("Sound check ready, binaural. Press Ctrl plus F10 again for a tick on the left, then one on the right.", LastSpoken);
        }

        /// <summary>Round 153: a check asked for at the start, with no key for it, has no key to name.</summary>
        [Fact]
        public void Without_a_key_for_the_check_it_says_only_that_it_is_ready()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.WithNoKey(AnywhereActions.SoundCheck.Slots[0]));
            SoundCheck check = Create(keys);

            check.OnKey();
            check.Tick();

            Assert.Equal("Sound check ready, binaural.", LastSpoken);
        }

        [Fact]
        public void A_device_that_did_not_read_back_as_asked_says_so_before_the_invitation_to_listen()
        {
            _device.Report = new AudioDeviceReport(
                "1.1 ALSOFT 1.25.2", "binaural", 48000, 100, 12,
                warnings: new[] { "the binaural rendering is not the precise kind" });

            Opened();

            Assert.Equal(
                "Sound check ready, binaural. Warning: the binaural rendering is not the precise kind. Press F11 again for a tick on the left, then one on the right.",
                LastSpoken);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("not the precise kind"));
            Assert.Contains("WARNING: the binaural rendering is not the precise kind", _logSink.Entries.Single(entry => entry.Message.StartsWith("Sound output: library", StringComparison.Ordinal)).Message);
        }

        [Fact]
        public void The_log_holds_what_the_device_said_about_itself()
        {
            Opened();

            string line = _logSink.Entries.Single(entry => entry.Message.StartsWith("Sound output: library", StringComparison.Ordinal)).Message;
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

        // Round 111: the check's two ticks are something the player asked for, and the
        // path beacon's own sound is this very tick. Standing guidance rests while the
        // two play, so that a tick heard then is the check's.
        [Fact]
        public void While_its_two_ticks_play_standing_guidance_rests_and_comes_back_by_itself()
        {
            var director = new SoundDirector(_clock);
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock, opening => opening(), director);
            check.OnKey();
            check.Tick();
            Assert.True(director.MaySound(SoundRank.Guidance)); // opening the output takes no stage

            check.OnKey(); // the left tick
            Assert.False(director.MaySound(SoundRank.Guidance));

            _clock.Advance(SoundCheck.Gap);
            check.Tick(); // the right tick
            Assert.Equal(2, _device.Played.Count);
            Assert.False(director.MaySound(SoundRank.Guidance));

            _clock.Advance(SoundCheck.AfterRight + TimeSpan.FromMilliseconds(50));
            Assert.True(director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void Unattended_the_stage_is_taken_when_the_ticks_play_not_while_the_words_are_said()
        {
            var director = new SoundDirector(_clock);
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock, opening => opening(), director);

            check.RunUnattended();
            check.Tick();
            Assert.True(director.MaySound(SoundRank.Guidance));

            _clock.Advance(SoundCheck.UnattendedLead);
            check.Tick();
            Assert.Single(_device.Played);
            Assert.False(director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void A_device_that_cannot_open_is_said_aloud_and_logged()
        {
            _device.FailureOnOpen = "the sound library file is missing";
            SoundCheck check = Create();

            check.OnKey();
            check.Tick();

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
            check.Tick();

            _device.FailureOnOpen = null;
            check.OnKey();
            check.Tick();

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

        [Fact]
        public void The_press_returns_before_the_device_is_open_and_the_words_come_when_it_is()
        {
            Action? opening = null;
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock, work => opening = work);

            check.OnKey();
            check.Tick();

            Assert.Equal(0, _device.OpenCalls);
            Assert.Empty(_speech.Announced);

            opening!();
            Assert.Empty(_speech.Announced); // the opening's own thread never speaks

            check.Tick();
            Assert.StartsWith("Sound check ready", LastSpoken);
        }

        [Fact]
        public void A_press_while_the_device_is_still_opening_does_not_open_it_twice()
        {
            int openings = 0;
            Action? opening = null;
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock, work =>
            {
                openings++;
                opening = work;
            });

            check.OnKey();
            check.OnKey();
            check.RunUnattended();
            opening!();
            check.OnKey(); // open now, but the game has not ticked since: still not twice

            Assert.Equal(1, openings);
            Assert.Equal(1, _device.OpenCalls);
            Assert.Empty(_device.Played);
        }

        [Fact]
        public void An_opening_that_takes_long_is_said_once()
        {
            Action? opening = null;
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock, work => opening = work);
            check.OnKey();

            _clock.Advance(SoundCheck.SlowOpening - TimeSpan.FromMilliseconds(100));
            check.Tick();
            Assert.Empty(_speech.Announced);

            _clock.Advance(TimeSpan.FromMilliseconds(200));
            check.Tick();
            check.Tick();
            Assert.Equal("The sound output is still opening.", _speech.Announced.Single().Text);

            opening!();
            check.Tick();
            Assert.StartsWith("Sound check ready", LastSpoken);
        }

        [Fact]
        public void An_opening_that_throws_is_said_as_a_failure_and_logged()
        {
            _device.ThrowOnOpen = new InvalidOperationException("boom");
            SoundCheck check = Create();

            check.OnKey();
            check.Tick();

            Assert.Equal("Sound cues are not available: the sound library could not be used.", LastSpoken);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("boom"));
        }

        [Fact]
        public void On_a_thread_of_its_own_the_opening_does_not_hold_the_press_or_the_tick()
        {
            _device.OpenGate = new ManualResetEventSlim(false);
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock);
            try
            {
                // If the press or the tick waited for the device, this test would never get past them.
                check.OnKey();
                check.Tick();
                check.CheckWatchdog();
                Assert.Empty(_speech.Announced);
            }
            finally
            {
                _device.OpenGate.Set();
            }

            Assert.True(SpinWait.SpinUntil(() => _device.IsOpen, TimeSpan.FromSeconds(5)), "the device opens once it is let through");
            Assert.True(SpinWait.SpinUntil(() =>
            {
                check.Tick();
                return _speech.Announced.Count > 0;
            }, TimeSpan.FromSeconds(5)));
            Assert.StartsWith("Sound check ready", LastSpoken);
            check.Dispose();
        }

        [Fact]
        public void Unloading_while_the_device_is_still_opening_waits_for_it_and_closes_it()
        {
            _device.OpenGate = new ManualResetEventSlim(false);
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock);
            check.OnKey();

            var unloading = new Thread(check.Dispose);
            unloading.Start();
            Assert.False(unloading.Join(TimeSpan.FromMilliseconds(150)), "unloading waits for the opening");

            _device.OpenGate.Set();
            Assert.True(unloading.Join(TimeSpan.FromSeconds(5)));

            Assert.Equal(1, _device.CloseCalls);
            Assert.False(_device.IsOpen);
        }

        [Fact]
        public void Unloading_does_not_wait_for_ever_for_a_device_that_never_opens()
        {
            _device.OpenGate = new ManualResetEventSlim(false);
            var check = new SoundCheck(_device, _speech, new LogService(_logSink), _clock) { OpeningPatience = TimeSpan.FromMilliseconds(100) };
            try
            {
                check.OnKey();

                var unloading = new Thread(check.Dispose);
                unloading.Start();
                Assert.True(unloading.Join(TimeSpan.FromSeconds(5)));

                Assert.Equal(0, _device.CloseCalls);
                Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("still opening"));
            }
            finally
            {
                _device.OpenGate.Set();
            }
        }
    }
}
