using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The helper by which the sound systems' tests read what was played (round 125). A
    /// checker has to find what it is there to find before its answers are believed: the
    /// tests of the beacon and of the sweep assert on the names and the times it gives.
    /// </summary>
    public class PlayedSoundsTests
    {
        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeClock _clock = new FakeClock();
        private readonly PlayedSounds _played;

        public PlayedSoundsTests()
        {
            _played = new PlayedSounds(_device, _clock);
        }

        public static IEnumerable<object[]> Cues() => CueSounds.All.Select(cue => new object[] { cue.Key });

        private void Play(short[] samples, float right, float ahead)
        {
            _device.Play(_device.CreateBuffer(samples, CueSynth.SampleRate), new SoundPlacement(right, 0f, ahead, 1f));
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void EveryCueIsNamedInEveryVersion(string name)
        {
            CueVersions cue = SharedCues.Bank.Cue(name);

            foreach (CueGlide glide in new[] { CueGlide.Falling, CueGlide.Level, CueGlide.Rising })
            {
                for (int darkness = 0; darkness < cue.DarknessSteps; darkness++)
                {
                    for (int lowering = 0; lowering < cue.PitchSteps; lowering++)
                    {
                        Assert.Equal(name, PlayedSounds.CueOf(cue.Samples(glide, darkness, lowering)));
                    }
                }
            }
        }

        [Fact]
        public void ASoundThatIsNoneOfTheModsCuesIsNotNamed()
        {
            Assert.Throws<InvalidOperationException>(() => PlayedSounds.CueOf(new short[7]));
        }

        [Fact]
        public void APlayedSoundIsNamedByItsPlaceInTheOrderOfPlaying()
        {
            Play(SharedCues.Bank.Cue(CueSounds.TockName).Samples(CueGlide.Level, 0), right: 0f, ahead: 5f);
            Play(SharedCues.Bank.Cue(CueSounds.TickName).Samples(CueGlide.Level, 0), right: 0f, ahead: 5f);
            Play(SharedCues.Bank.Cue(CueSounds.TockName).Samples(CueGlide.Level, 0), right: 0f, ahead: 5f);

            Assert.Equal(
                new[] { CueSounds.TockName, CueSounds.TickName, CueSounds.TockName },
                Enumerable.Range(0, 3).Select(_played.CueOf));
        }

        [Theory]
        [InlineData(0f, 5f, 0)]
        [InlineData(5f, 0f, 90)]
        [InlineData(-5f, 0f, -90)]
        [InlineData(0f, -5f, 180)]
        [InlineData(5f, 5f, 45)]
        [InlineData(-5f, -5f, -135)]
        public void WhereASoundCameFromIsInDegreesClockwiseFromStraightAhead(float right, float ahead, int degrees)
        {
            Play(new short[1], right, ahead);

            Assert.Equal(degrees, _played.DegreesOf(0));
        }

        [Fact]
        public void AFrameMovesTheClockOnBeforeTheTick_AndEverySoundOfTheTickGetsThatTime()
        {
            DateTime start = _clock.UtcNow;
            DateTime? seenByTheTick = null;

            _played.Frame(TimeSpan.FromMilliseconds(20), () => seenByTheTick = _clock.UtcNow);
            _played.Frame(TimeSpan.FromMilliseconds(20), () =>
            {
                Play(new short[1], 0f, 5f);
                Play(new short[1], 0f, 5f);
            });
            _played.Frame(TimeSpan.FromMilliseconds(30), () => Play(new short[1], 0f, 5f));

            Assert.Equal(start.AddMilliseconds(20), seenByTheTick);
            Assert.Equal(
                new[] { start.AddMilliseconds(40), start.AddMilliseconds(40), start.AddMilliseconds(70) },
                _played.At);
        }

        [Fact]
        public void OnlyTheSoundsOfAFramesOwnTickGetItsTime()
        {
            Play(new short[1], 0f, 5f);

            _played.Frame(TimeSpan.FromMilliseconds(20), () => { });

            Assert.Empty(_played.At);
        }
    }
}
