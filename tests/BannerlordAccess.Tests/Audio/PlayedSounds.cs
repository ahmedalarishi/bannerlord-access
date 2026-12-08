using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// What a sound system played on a fake device, read for its tests (round 125): the
    /// game's frames one at a time, with the time of every sound, which cue it was and
    /// where it came from. Until this round the tests of the path beacon and of the
    /// sweep each had these helpers of their own, and the audition scripts a third way
    /// to name a cue.
    /// </summary>
    internal sealed class PlayedSounds
    {
        private readonly FakeAudioDevice _device;
        private readonly FakeClock _clock;
        private readonly List<DateTime> _at = new List<DateTime>();

        public PlayedSounds(FakeAudioDevice device, FakeClock clock)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>When each sound was played: the time of the frame that played it.</summary>
        public IReadOnlyList<DateTime> At => _at;

        /// <summary>
        /// One frame of the game: the clock moves on, the system has its tick, and every
        /// sound it played gets that time.
        /// </summary>
        public void Frame(TimeSpan step, Action tick)
        {
            _clock.Advance(step);
            int before = _device.Played.Count;
            tick();
            for (int i = before; i < _device.Played.Count; i++)
            {
                _at.Add(_clock.UtcNow);
            }
        }

        /// <summary>Which cue a played sound was.</summary>
        public string CueOf(int played) => CueOf(_device.Buffers[_device.Played[played].Buffer - 1]);

        /// <summary>Where a played sound came from, in whole degrees clockwise from straight ahead.</summary>
        public int DegreesOf(int played)
        {
            (_, float right, _, float ahead, _) = _device.Played[played];
            return (int)Math.Round(Math.Atan2(right, ahead) * 180.0 / Math.PI, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Which cue a sound was: every cue has a length of its own, in all its versions.
        /// A sound that is none of the mod's cues, or a length that two cues share, throws.
        /// </summary>
        public static string CueOf(short[] samples)
        {
            return CueSounds.All.Single(cue => cue.Value.Milliseconds == samples.Length * 1000.0 / CueSynth.SampleRate).Key;
        }
    }
}
