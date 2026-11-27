using System;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// What a cue tells by its own shape, as numbers: overtones give it brightness, a glide
    /// says above or below, and a darker version says behind. These are made when the cue
    /// is made, so they are the same through every sound output.
    /// </summary>
    public class CueShapeTests
    {
        private static CueSpec Spec(Action<CueSpec>? change = null)
        {
            var spec = new CueSpec();
            change?.Invoke(spec);
            return spec;
        }

        /// <summary>The power of one pitch inside a sound (the Goertzel sum), relative to the sound's length.</summary>
        internal static double PowerAt(short[] samples, double frequencyHz)
        {
            double w = 2 * Math.PI * frequencyHz / CueSynth.SampleRate;
            double coefficient = 2 * Math.Cos(w);
            double s1 = 0, s2 = 0;
            foreach (short sample in samples)
            {
                double s0 = sample / 32768.0 + coefficient * s1 - s2;
                s2 = s1;
                s1 = s0;
            }

            return (s1 * s1 + s2 * s2 - coefficient * s1 * s2) / ((double)samples.Length * samples.Length);
        }

        private static double Decibels(double ratio) => 10 * Math.Log10(ratio);

        private static int RisingCrossings(short[] samples, int from, int to)
        {
            int count = 0;
            for (int i = Math.Max(1, from); i < to; i++)
            {
                if (samples[i - 1] < 0 && samples[i] >= 0)
                {
                    count++;
                }
            }

            return count;
        }

        [Fact]
        public void A_cue_has_its_length_starts_and_ends_in_silence_and_peaks_where_asked()
        {
            short[] cue = CueSynth.Cue(Spec(s => { s.Milliseconds = 90; s.Peak = 0.5; }));

            Assert.Equal(CueSynth.SampleRate * 90 / 1000, cue.Length);
            Assert.Equal(0, cue[0]);
            Assert.Equal(0, cue[cue.Length - 1]);
            Assert.InRange(cue.Max(sample => Math.Abs((int)sample)), (int)(0.49 * short.MaxValue), (int)(0.5 * short.MaxValue) + 1);
        }

        [Fact]
        public void The_same_recipe_gives_the_same_samples()
        {
            Assert.Equal(CueSynth.Cue(Spec()), CueSynth.Cue(Spec()));
        }

        [Fact]
        public void Overtones_stand_at_whole_multiples_of_the_pitch_each_weaker_than_the_one_below()
        {
            short[] cue = CueSynth.Cue(Spec(s => { s.FrequencyHz = 1000; s.Partials = 4; s.PartialRolloff = 0.5; s.Milliseconds = 200; }));

            double first = PowerAt(cue, 1000), second = PowerAt(cue, 2000), third = PowerAt(cue, 3000), between = PowerAt(cue, 1500);

            Assert.InRange(Decibels(second / first), -7.0, -5.0);   // half the strength is 6 dB down
            Assert.InRange(Decibels(third / second), -7.0, -5.0);
            Assert.True(Decibels(between / first) < -25, "nothing stands between the overtones");
        }

        [Fact]
        public void The_default_cue_has_brightness_to_lose()
        {
            var spec = Spec();
            short[] cue = CueSynth.Cue(spec);

            double below = 0, above = 0;
            for (int partial = 1; partial <= spec.Partials; partial++)
            {
                double frequency = partial * spec.FrequencyHz;
                if (frequency < spec.DarkenCornerHz)
                {
                    below += PowerAt(cue, frequency);
                }
                else
                {
                    above += PowerAt(cue, frequency);
                }
            }

            // A fifth of its energy or more lies above the corner the darker version cuts at:
            // otherwise "darker behind" would be a difference nobody can hear.
            Assert.True(above / (above + below) >= 0.2, $"share above the corner: {above / (above + below):P0}");
        }

        [Theory]
        [InlineData(6.0)]
        [InlineData(-6.0)]
        public void A_glide_moves_the_pitch_over_the_cue(double semitones)
        {
            short[] cue = CueSynth.Cue(Spec(s => { s.FrequencyHz = 1000; s.Partials = 1; s.Milliseconds = 300; s.GlideSemitones = semitones; }));
            int third = cue.Length / 3;

            double early = RisingCrossings(cue, 0, third);
            double late = RisingCrossings(cue, 2 * third, cue.Length);

            // Over the whole cue the pitch travels the glide; between the first and the last
            // third lie two thirds of it.
            double expected = Math.Pow(2, semitones * (2.0 / 3.0) / 12.0);
            Assert.InRange(late / early, expected * 0.93, expected * 1.07);
        }

        [Fact]
        public void Without_a_glide_the_pitch_stays()
        {
            short[] cue = CueSynth.Cue(Spec(s => { s.FrequencyHz = 1000; s.Partials = 1; s.Milliseconds = 300; }));
            int third = cue.Length / 3;

            Assert.InRange(RisingCrossings(cue, 2 * third, cue.Length) / (double)RisingCrossings(cue, 0, third), 0.97, 1.03);
        }

        [Fact]
        public void The_darker_version_loses_what_lies_above_the_corner_and_keeps_what_lies_below()
        {
            Action<CueSpec> shape = s => { s.FrequencyHz = 1000; s.Partials = 8; s.Milliseconds = 200; s.DarkenCornerHz = 3000; };
            short[] bright = CueSynth.Cue(Spec(shape));
            short[] dark = CueSynth.Cue(Spec(s => { shape(s); s.DarkenDb = 10; }));

            Assert.InRange(Decibels(PowerAt(dark, 1000) / PowerAt(bright, 1000)), -0.5, 0.5);
            Assert.InRange(Decibels(PowerAt(dark, 6000) / PowerAt(bright, 6000)), -11.0, -9.0);
            Assert.InRange(Decibels(PowerAt(dark, 8000) / PowerAt(bright, 8000)), -11.0, -9.0);
        }

        [Theory]
        [InlineData(30, 0.0)]        // far below the corner: untouched
        [InlineData(3000, -5.0)]     // at the corner: half the cut
        [InlineData(300000, -10.0)]  // far above: the whole cut
        public void The_darkening_curve_is_a_shelf(double frequency, double expectedDb)
        {
            double kept = CueSynth.ShelfGain(frequency, cornerHz: 3000, cutDb: 10);

            Assert.InRange(20 * Math.Log10(kept), expectedDb - 0.05, expectedDb + 0.05);
        }

        [Fact]
        public void The_darkening_curve_only_ever_falls_with_the_frequency()
        {
            double before = 1.0001;
            for (double frequency = 100; frequency < 24000; frequency *= 1.05)
            {
                double kept = CueSynth.ShelfGain(frequency, cornerHz: 3000, cutDb: 10);
                Assert.True(kept < before, $"at {frequency:F0} Hz");
                before = kept;
            }
        }

        [Fact]
        public void A_gliding_cue_is_darkened_by_where_its_overtones_are_at_each_moment()
        {
            // A cue that glides across the corner: its start lies below it, its end above.
            Action<CueSpec> shape = s => { s.FrequencyHz = 3000; s.Partials = 1; s.Milliseconds = 300; s.GlideSemitones = 24; s.DecayDb = 0; s.DarkenCornerHz = 3000; };
            short[] bright = CueSynth.Cue(Spec(shape));
            short[] dark = CueSynth.Cue(Spec(s => { shape(s); s.DarkenDb = 10; }));
            int tenth = bright.Length / 10;

            double Level(short[] cue, int from) => Math.Sqrt(cue.Skip(from).Take(tenth).Sum(sample => (double)sample * sample));

            Assert.InRange(20 * Math.Log10(Level(dark, tenth) / Level(bright, tenth)), -2.0, 0.0);
            Assert.InRange(20 * Math.Log10(Level(dark, 8 * tenth) / Level(bright, 8 * tenth)), -10.0, -8.0);
        }

        [Fact]
        public void The_darker_version_is_also_the_quieter_one()
        {
            short[] bright = CueSynth.Cue(Spec());
            short[] dark = CueSynth.Cue(Spec(s => s.DarkenDb = 10));

            Assert.True(dark.Max(sample => Math.Abs((int)sample)) < bright.Max(sample => Math.Abs((int)sample)));
            Assert.True(Loudness.Lkfs(dark, CueSynth.SampleRate) < Loudness.Lkfs(bright, CueSynth.SampleRate));
        }

        [Fact]
        public void Overtones_the_sample_rate_cannot_carry_are_left_out_not_folded_back()
        {
            // The fifth overtone of 5,000 Hz would be 25,000 Hz; folded back it would sound at 23,000.
            short[] cue = CueSynth.Cue(Spec(s => { s.FrequencyHz = 5000; s.Partials = 6; s.PartialRolloff = 1.0; s.Milliseconds = 200; }));

            Assert.True(Decibels(PowerAt(cue, 23000) / PowerAt(cue, 5000)) < -40);
            Assert.True(Decibels(PowerAt(cue, 18000) / PowerAt(cue, 5000)) < -40);   // the sixth, 30,000 folded
        }

        [Theory]
        [InlineData(0, 90, 0.5, 4)]
        [InlineData(900, 0, 0.5, 4)]
        [InlineData(900, 90, 0, 4)]
        [InlineData(900, 90, 1.5, 4)]
        [InlineData(900, 90, 0.5, 0)]
        [InlineData(30000, 90, 0.5, 4)]
        public void A_recipe_that_cannot_be_a_sound_is_refused(double frequency, double milliseconds, double peak, int partials)
        {
            var spec = new CueSpec { FrequencyHz = frequency, Milliseconds = milliseconds, Peak = peak, Partials = partials };

            Assert.Throws<ArgumentOutOfRangeException>(() => CueSynth.Cue(spec));
        }

        [Fact]
        public void A_darkening_cannot_be_negative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CueSynth.Cue(Spec(s => s.DarkenDb = -3)));
        }
    }
}
