using System;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The cue sounds are made by code. These pin what a tick is as numbers: how long, how
    /// loud, at what pitch, and that it begins and ends in silence so it cannot click.
    /// </summary>
    public class CueSynthTests
    {
        [Fact]
        public void A_tick_has_the_length_asked_for()
        {
            short[] tick = CueSynth.Tick(frequencyHz: 2000, milliseconds: 60);

            Assert.Equal(CueSynth.SampleRate * 60 / 1000, tick.Length);
        }

        [Fact]
        public void A_tick_starts_and_ends_in_silence_so_it_cannot_click()
        {
            short[] tick = CueSynth.Tick();
            int millisecond = CueSynth.SampleRate / 1000;

            Assert.Equal(0, tick[0]);
            Assert.Equal(0, tick[tick.Length - 1]);
            Assert.True(tick.Take(millisecond / 4).All(sample => Math.Abs((int)sample) < 3000), "the start rises gently");
            Assert.True(tick.Skip(tick.Length - millisecond).All(sample => Math.Abs((int)sample) < 400), "the end has died away");
        }

        [Fact]
        public void A_tick_peaks_where_asked_and_never_at_full_scale()
        {
            short[] tick = CueSynth.Tick(peak: 0.5);

            int loudest = tick.Max(sample => Math.Abs((int)sample));

            Assert.InRange(loudest, (int)(0.49 * short.MaxValue), (int)(0.5 * short.MaxValue) + 1);
        }

        [Theory]
        [InlineData(1000)]
        [InlineData(2000)]
        [InlineData(3000)]
        public void A_tick_carries_the_pitch_asked_for(double frequency)
        {
            short[] tick = CueSynth.Tick(frequencyHz: frequency, milliseconds: 80);

            // Rising zero crossings in the loud first half: one per cycle.
            int half = tick.Length / 2;
            int crossings = 0;
            for (int i = 1; i < half; i++)
            {
                if (tick[i - 1] < 0 && tick[i] >= 0)
                {
                    crossings++;
                }
            }

            double measured = crossings / (half / (double)CueSynth.SampleRate);
            Assert.InRange(measured, frequency * 0.93, frequency * 1.07);
        }

        [Fact]
        public void The_same_request_gives_the_same_samples()
        {
            Assert.Equal(CueSynth.Tick(), CueSynth.Tick());
        }

        [Theory]
        [InlineData(0, 60, 0.5)]
        [InlineData(2000, 0, 0.5)]
        [InlineData(2000, 60, 0)]
        [InlineData(2000, 60, 1.5)]
        [InlineData(30000, 60, 0.5)]
        public void A_request_that_cannot_be_a_sound_is_refused(double frequency, double milliseconds, double peak)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CueSynth.Tick(frequency, milliseconds, peak));
        }
    }
}
