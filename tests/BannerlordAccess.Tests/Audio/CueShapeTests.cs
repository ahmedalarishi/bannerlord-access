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

        // ---- the shapes of round 121: a soft rise, overtones that open, beats, a chord ----

        /// <summary>How strong a stretch of a cue is, from one time to another in milliseconds.</summary>
        private static double Strength(short[] cue, double fromMs, double toMs)
        {
            int from = (int)(fromMs * CueSynth.SampleRate / 1000), to = (int)(toMs * CueSynth.SampleRate / 1000);
            double sum = 0;
            for (int i = from; i < to; i++)
            {
                sum += (double)cue[i] * cue[i];
            }

            return Math.Sqrt(sum / (to - from));
        }

        private static short[] Part(short[] cue, double fromMs, double toMs)
        {
            int from = (int)(fromMs * CueSynth.SampleRate / 1000), to = (int)(toMs * CueSynth.SampleRate / 1000);
            return cue.Skip(from).Take(to - from).ToArray();
        }

        [Fact]
        public void A_cue_is_struck_unless_its_recipe_says_how_long_it_rises()
        {
            Action<CueSpec> shape = s => { s.FrequencyHz = 1000; s.Partials = 1; s.Milliseconds = 200; s.DecayDb = 0; };
            short[] struck = CueSynth.Cue(Spec(shape));
            short[] swelling = CueSynth.Cue(Spec(s => { shape(s); s.RiseMilliseconds = 40; }));

            // Struck: it has its strength after two milliseconds. Swelling: a quarter of the
            // way into its rise it has a seventh of it, half way half of it.
            Assert.InRange(Strength(struck, 2, 4) / Strength(struck, 100, 120), 0.97, 1.03);
            Assert.InRange(Strength(swelling, 9, 11) / Strength(swelling, 100, 120), 0.11, 0.18);
            Assert.InRange(Strength(swelling, 19, 21) / Strength(swelling, 100, 120), 0.45, 0.55);
            Assert.InRange(Strength(swelling, 40, 42) / Strength(swelling, 100, 120), 0.97, 1.03);

            // Only the strike of a very short cue is held to a quarter of it. A long rise
            // takes as long as the recipe says.
            short[] slow = CueSynth.Cue(Spec(s => { shape(s); s.RiseMilliseconds = 90; }));
            Assert.InRange(Strength(slow, 44, 46) / Strength(slow, 100, 120), 0.45, 0.55);
        }

        [Fact]
        public void A_cue_ends_as_slowly_as_its_recipe_says()
        {
            Action<CueSpec> shape = s => { s.FrequencyHz = 1000; s.Partials = 1; s.Milliseconds = 200; s.DecayDb = 0; };
            short[] cut = CueSynth.Cue(Spec(shape));
            short[] fading = CueSynth.Cue(Spec(s => { shape(s); s.FallMilliseconds = 40; }));

            Assert.InRange(Strength(cut, 179, 181) / Strength(cut, 100, 120), 0.97, 1.03);
            Assert.InRange(Strength(fading, 179, 181) / Strength(fading, 100, 120), 0.45, 0.55);
            Assert.Equal(0, fading[fading.Length - 1]);
        }

        [Fact]
        public void Overtones_that_lag_come_in_one_after_the_other_so_the_sound_opens()
        {
            Action<CueSpec> shape = s => { s.FrequencyHz = 500; s.Partials = 4; s.PartialRolloff = 0.8; s.Milliseconds = 200; s.DecayDb = 0; s.RiseMilliseconds = 20; };
            short[] together = CueSynth.Cue(Spec(shape));
            short[] opening = CueSynth.Cue(Spec(s => { shape(s); s.OvertoneLagMilliseconds = 20; }));

            double Brightness(short[] cue, double fromMs, double toMs)
            {
                short[] part = Part(cue, fromMs, toMs);
                return Decibels(PowerAt(part, 2000) / PowerAt(part, 500));
            }

            // Together, the fourth tone stands as high above the first in the rise as later
            // on. Opening, it is far behind in the rise, and the same once all have risen.
            Assert.InRange(Brightness(together, 10, 20) - Brightness(together, 120, 130), -1.0, 1.0);
            Assert.True(Brightness(opening, 10, 20) - Brightness(opening, 120, 130) < -10);
            Assert.InRange(Brightness(opening, 120, 130) - Brightness(together, 120, 130), -0.5, 0.5);

            // The pitch itself waits for nothing: it rises as it does without a lag.
            double PitchInTheRise(short[] cue) => Decibels(PowerAt(Part(cue, 10, 20), 500) / PowerAt(Part(cue, 120, 130), 500));
            Assert.InRange(PitchInTheRise(opening) - PitchInTheRise(together), -0.5, 0.5);
        }

        [Fact]
        public void A_beating_cue_dips_as_often_as_its_recipe_says_and_starts_at_its_strength()
        {
            Action<CueSpec> shape = s => { s.FrequencyHz = 2000; s.Partials = 1; s.Milliseconds = 200; s.DecayDb = 0; };
            short[] rough = CueSynth.Cue(Spec(s => { shape(s); s.BeatHz = 50; s.BeatDepth = 0.8; }));

            // Fifty times a second is every twenty milliseconds: full at 20, 40, 60, and
            // down to a fifth half way between.
            foreach (double full in new[] { 20.0, 40.0, 100.0 })
            {
                Assert.InRange(Strength(rough, full + 9.5, full + 10.5) / Strength(rough, full - 0.5, full + 0.5), 0.18, 0.23);
            }

            Assert.True(Strength(rough, 2, 3) / Strength(rough, 99.5, 100.5) > 0.85, "a beating cue is struck like any other");
        }

        [Fact]
        public void A_chord_adds_its_notes_with_their_overtones_each_as_strong_as_the_recipe_says()
        {
            short[] cue = CueSynth.Cue(Spec(s =>
            {
                s.FrequencyHz = 800;
                s.Partials = 2;
                s.PartialRolloff = 0.5;
                s.Milliseconds = 200;
                s.Chord = new[] { new ChordNote(1.25, 1.0), new ChordNote(1.5, 0.5) };
            }));

            double root = PowerAt(cue, 800);
            Assert.InRange(Decibels(PowerAt(cue, 1000) / root), -0.6, 0.6);    // the third, as strong
            Assert.InRange(Decibels(PowerAt(cue, 1200) / root), -7.0, -5.0);   // the fifth, half as strong
            Assert.InRange(Decibels(PowerAt(cue, 2000) / root), -7.0, -5.0);   // the third's own overtone
            Assert.True(Decibels(PowerAt(cue, 900) / root) < -25, "nothing stands between the notes");
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(0, 10)]
        [InlineData(7, 10)]
        [InlineData(-7, 0)]
        public void Every_tone_is_the_sine_it_would_be_if_it_were_made_by_itself(double glideSemitones, double darkenDb)
        {
            // The synthesizer works the overtones out from each other, because that is
            // quick. Here each tone is made by itself, the slow way, and the two are held
            // against each other between the cue's rise and its fall.
            CueSpec spec = Spec(s =>
            {
                s.FrequencyHz = 330;
                s.Partials = 14;
                s.PartialRolloff = 0.92;
                s.Milliseconds = 130;
                s.DecayDb = 0;
                s.Chord = new[] { new ChordNote(1.25, 0.7) };
                s.GlideSemitones = glideSemitones;
                s.DarkenDb = darkenDb;
                s.DarkenCornerHz = 860;
            });

            double[] made = CueSynth.Shape(spec);
            double cycles = 0, farthest = 0;
            for (int i = 0; i < made.Length; i++)
            {
                double pitch = 330 * Math.Pow(2, glideSemitones / 12 * (i / (double)(made.Length - 1) - 0.5));
                if (i >= 100 && i < made.Length - 100)
                {
                    double slow = spec.Tones().Sum(tone =>
                        tone.Strength * CueSynth.ShelfGain(tone.Multiple * pitch, 860, darkenDb) * Math.Sin(2 * Math.PI * tone.Multiple * cycles));
                    farthest = Math.Max(farthest, Math.Abs(made[i] - slow));
                }

                cycles += pitch / CueSynth.SampleRate;
            }

            Assert.True(farthest < 1e-9, $"{farthest}");
        }

        [Fact]
        public void Every_tone_of_a_recipe_is_named_by_the_recipe()
        {
            var plain = new CueSpec { FrequencyHz = 500, Partials = 3, PartialRolloff = 0.5 };
            var chord = new CueSpec { FrequencyHz = 800, Partials = 2, PartialRolloff = 0.5, Chord = new[] { new ChordNote(1.25, 0.8) } };

            Assert.Equal(new[] { 1.0, 2.0, 3.0 }, plain.Tones().Select(tone => tone.Multiple));
            Assert.Equal(new[] { 1.0, 0.5, 0.25 }, plain.Tones().Select(tone => tone.Strength));
            Assert.Equal(new[] { 1.0, 2.0, 1.25, 2.5 }, chord.Tones().Select(tone => tone.Multiple));
            Assert.Equal(new[] { 1.0, 0.5, 0.8, 0.4 }, chord.Tones().Select(tone => Math.Round(tone.Strength, 9)));
        }

        [Theory]
        [InlineData("rise", -1.0)]
        [InlineData("rise", 0.0)]
        [InlineData("rise", 60.0)]   // more than half of the cue's hundred milliseconds
        [InlineData("fall", -1.0)]
        [InlineData("fall", 0.0)]
        [InlineData("fall", 60.0)]
        [InlineData("lag", -1.0)]
        [InlineData("lag", 33.0)]    // the last of four tones would be there after 101 milliseconds
        [InlineData("beat", -1.0)]
        [InlineData("depth", -0.1)]
        [InlineData("depth", 1.1)]
        [InlineData("note", 0.0)]
        [InlineData("strength", 0.0)]
        public void A_shape_that_cannot_be_made_is_refused(string number, double value)
        {
            CueSpec spec = Spec(s =>
            {
                s.Milliseconds = 100;
                s.Partials = 4;
                switch (number)
                {
                    case "rise": s.RiseMilliseconds = value; break;
                    case "fall": s.FallMilliseconds = value; break;
                    case "lag": s.OvertoneLagMilliseconds = value; break;
                    case "beat": s.BeatHz = value; break;
                    case "depth": s.BeatDepth = value; break;
                    case "note": s.Chord = new[] { new ChordNote(value, 1) }; break;
                    case "strength": s.Chord = new[] { new ChordNote(1.5, value) }; break;
                    default: throw new ArgumentException(number);
                }
            });

            Assert.Throws<ArgumentOutOfRangeException>(() => CueSynth.Cue(spec));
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
