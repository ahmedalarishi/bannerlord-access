using System;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The loudness measure the cues are matched with: the broadcast standard's weighting
    /// (ITU-R BS.1770), which follows what an ear calls loud better than a plain level does.
    /// The standard itself gives the number to test against: a full-scale tone of 997 Hz
    /// reads -3.01.
    /// </summary>
    public class LoudnessTests
    {
        private static short[] Sine(double frequencyHz, double amplitude, double seconds = 1.0)
        {
            var samples = new short[(int)(CueSynth.SampleRate * seconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = (short)Math.Round(amplitude * short.MaxValue * Math.Sin(2 * Math.PI * frequencyHz * i / CueSynth.SampleRate));
            }

            return samples;
        }

        [Fact]
        public void A_full_scale_tone_of_997_hertz_reads_minus_3_point_01_as_the_standard_says()
        {
            double loudness = Loudness.Lkfs(Sine(997, 1.0), CueSynth.SampleRate);

            Assert.InRange(loudness, -3.06, -2.96);
        }

        [Fact]
        public void Half_the_amplitude_is_six_decibels_less()
        {
            double full = Loudness.Lkfs(Sine(997, 1.0), CueSynth.SampleRate);
            double half = Loudness.Lkfs(Sine(997, 0.5), CueSynth.SampleRate);

            Assert.InRange(full - half, 5.97, 6.07);
        }

        [Fact]
        public void A_high_tone_counts_as_louder_than_a_middle_one_of_the_same_level()
        {
            double middle = Loudness.Lkfs(Sine(1000, 0.5), CueSynth.SampleRate);
            double high = Loudness.Lkfs(Sine(4000, 0.5), CueSynth.SampleRate);

            Assert.InRange(high - middle, 2.0, 4.5);
        }

        [Fact]
        public void A_very_low_tone_counts_as_quieter()
        {
            double middle = Loudness.Lkfs(Sine(1000, 0.5), CueSynth.SampleRate);
            double low = Loudness.Lkfs(Sine(30, 0.5), CueSynth.SampleRate);

            Assert.True(low < middle - 3, $"30 Hz: {low:F2}, 1000 Hz: {middle:F2}");
        }

        [Fact]
        public void Silence_has_no_loudness()
        {
            Assert.True(double.IsNegativeInfinity(Loudness.Lkfs(new short[4800], CueSynth.SampleRate)));
        }

        [Fact]
        public void For_a_steady_tone_longer_than_its_window_the_cue_measure_agrees_with_the_whole_sound()
        {
            short[] tone = Sine(997, 0.5);

            Assert.InRange(Loudness.Momentary(tone, CueSynth.SampleRate) - Loudness.Lkfs(tone, CueSynth.SampleRate), -0.1, 0.1);
        }

        [Fact]
        public void Of_two_short_sounds_at_one_level_the_one_twice_as_long_is_three_decibels_louder()
        {
            double shorter = Loudness.Momentary(Sine(1000, 0.5, seconds: 0.05), CueSynth.SampleRate);
            double longer = Loudness.Momentary(Sine(1000, 0.5, seconds: 0.10), CueSynth.SampleRate);

            Assert.InRange(longer - shorter, 2.7, 3.3);
        }

        [Fact]
        public void Beyond_the_window_a_longer_sound_is_no_louder()
        {
            double one = Loudness.Momentary(Sine(1000, 0.5, seconds: 1.0), CueSynth.SampleRate);
            double two = Loudness.Momentary(Sine(1000, 0.5, seconds: 2.0), CueSynth.SampleRate);

            Assert.InRange(two - one, -0.05, 0.05);
        }

        [Fact]
        public void A_cue_of_silence_has_no_loudness_either()
        {
            Assert.True(double.IsNegativeInfinity(Loudness.Momentary(new short[480], CueSynth.SampleRate)));
        }

        [Fact]
        public void The_gain_that_brings_one_loudness_to_another()
        {
            Assert.Equal(1.0, Loudness.GainToReach(-20, -20), 6);
            Assert.Equal(0.5, Loudness.GainToReach(-14, -20.0206), 3);
            Assert.Equal(2.0, Loudness.GainToReach(-26.0206, -20), 3);
        }

        [Fact]
        public void Another_sample_rate_is_refused_rather_than_measured_wrongly()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Loudness.Lkfs(new short[100], 44100));
        }
    }
}
