using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Every cue of the list, in every version, held to the plan's promises: each is as
    /// loud as every other, none comes near full scale, behind differs from ahead by a
    /// stated amount, a rising cue rises, and a farther cue is lower. Each promise holds
    /// at every distance, because the codes are heard together.
    /// </summary>
    public class CueSoundsTests
    {
        private static readonly CueCoding Coding = new CueCoding();

        private static readonly CueGlide[] Glides = { CueGlide.Falling, CueGlide.Level, CueGlide.Rising };

        private static readonly ConcurrentDictionary<string, CueVersions> Built = new ConcurrentDictionary<string, CueVersions>();

        public static IEnumerable<object[]> Cues() => CueSounds.All.Select(cue => new object[] { cue.Key });

        /// <summary>Every cue at every step of its pitch: step 0 is the cue as made, for a near place.</summary>
        public static IEnumerable<object[]> CuesAtEveryDistance()
        {
            return from cue in CueSounds.All
                   from lowering in Enumerable.Range(0, Coding.PitchSteps)
                   select new object[] { cue.Key, lowering };
        }

        // The versions are only read, so one build of each cue serves every test.
        private static CueVersions Build(string name)
        {
            return Built.GetOrAdd(name, key => CueVersions.Build(key, CueSounds.All.Single(cue => cue.Key == key).Value, Coding));
        }

        private static double Loud(short[] samples) => Loudness.Momentary(samples, CueSynth.SampleRate);

        /// <summary>The power of a cue's tones that lie above its darkening corner.</summary>
        private static double PowerAboveCorner(CueSpec recipe, short[] samples)
        {
            double power = 0;
            for (int partial = 1; partial <= recipe.Partials; partial++)
            {
                double frequency = partial * recipe.FrequencyHz;
                if (frequency > recipe.DarkenCornerHz && frequency < CueSynth.SampleRate / 2.0)
                {
                    power += CueShapeTests.PowerAt(samples, frequency);
                }
            }

            return power;
        }

        /// <summary>Where a cue's strongest tone lies within a semitone and a half of a pitch, in cents from that pitch.</summary>
        private static double CentsFrom(short[] samples, double hertz)
        {
            double strongest = -1, at = 0;
            for (double cents = -150; cents <= 150; cents += 5)
            {
                double power = CueShapeTests.PowerAt(samples, hertz * Math.Pow(2, cents / 1200.0));
                if (power > strongest)
                {
                    strongest = power;
                    at = cents;
                }
            }

            return at;
        }

        [Fact]
        public void The_list_has_cues_and_each_name_is_its_own()
        {
            Assert.NotEmpty(CueSounds.All);
            Assert.Equal(CueSounds.All.Count, CueSounds.All.Select(cue => cue.Key).Distinct().Count());
        }

        [Theory]
        [MemberData(nameof(CuesAtEveryDistance))]
        public void Every_cue_has_the_one_loudness_at_every_step_of_its_pitch(string name, int lowering)
        {
            // Volume says the distance by itself (the placement lowers it). A lower version
            // must not add a second, hidden change of loudness to that.
            Assert.InRange(Loud(Build(name).Samples(CueGlide.Level, 0, lowering)), Coding.LoudnessLkfs - 0.1, Coding.LoudnessLkfs + 0.1);
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void A_rising_and_a_falling_cue_are_as_loud_as_the_level_one(string name)
        {
            // Within three quarters of a decibel, below what an ear takes for a change of
            // loudness (about one). The tick measures 0.56: nearly all of its energy lies in
            // its first milliseconds, where a rising cue is still at its lowest pitch.
            CueVersions cue = Build(name);
            double level = Loud(cue.Samples(CueGlide.Level, 0));

            Assert.InRange(Loud(cue.Samples(CueGlide.Rising, 0)) - level, -0.75, 0.75);
            Assert.InRange(Loud(cue.Samples(CueGlide.Falling, 0)) - level, -0.75, 0.75);
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void No_version_comes_near_full_scale(string name)
        {
            // The binaural rendering raises a cue's peak by up to 1.5 dB (measured over all
            // directions in round 102). A cue that peaks at two thirds of full scale keeps
            // two decibels beyond that.
            CueVersions cue = Build(name);
            for (int lowering = 0; lowering < cue.PitchSteps; lowering++)
            {
                foreach (CueGlide glide in Glides)
                {
                    for (int darkness = 0; darkness < cue.DarknessSteps; darkness++)
                    {
                        int loudest = cue.Samples(glide, darkness, lowering).Max(sample => Math.Abs((int)sample));
                        Assert.True(
                            loudest <= 0.667 * short.MaxValue,
                            $"{name} {glide} darkness {darkness} lowering {lowering}: {loudest / (double)short.MaxValue:F3} of full scale");
                    }
                }
            }
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void Every_version_starts_and_ends_in_silence(string name)
        {
            CueVersions cue = Build(name);
            for (int lowering = 0; lowering < cue.PitchSteps; lowering++)
            {
                foreach (CueGlide glide in Glides)
                {
                    for (int darkness = 0; darkness < cue.DarknessSteps; darkness++)
                    {
                        short[] samples = cue.Samples(glide, darkness, lowering);
                        Assert.Equal(0, samples[0]);
                        Assert.Equal(0, samples[samples.Length - 1]);
                    }
                }
            }
        }

        [Theory]
        [MemberData(nameof(CuesAtEveryDistance))]
        public void Behind_differs_from_ahead_by_a_stated_amount_at_every_distance(string name, int lowering)
        {
            // The stated amount: straight behind, a cue has lost at least 6 dB of what lay
            // above its corner, and at least 3 dB of its loudness as an ear weighs it. The
            // corner moves down with the pitch, so a far cue has as much to lose as a near one.
            CueVersions cue = Build(name);
            short[] ahead = cue.Samples(CueGlide.Level, 0, lowering);
            short[] behind = cue.Samples(CueGlide.Level, cue.DarknessSteps - 1, lowering);
            CueSpec recipe = cue.RecipeAt(lowering);

            double lostAbove = 10 * Math.Log10(PowerAboveCorner(recipe, ahead) / PowerAboveCorner(recipe, behind));
            double lostLoudness = Loud(ahead) - Loud(behind);

            Assert.True(lostAbove >= 6, $"{name} at lowering {lowering} loses {lostAbove:F1} dB above its corner");
            Assert.True(lostLoudness >= 3, $"{name} at lowering {lowering} loses {lostLoudness:F1} dB of loudness");
        }

        [Theory]
        [MemberData(nameof(CuesAtEveryDistance))]
        public void Each_step_of_darkness_is_darker_and_quieter_than_the_one_before(string name, int lowering)
        {
            CueVersions cue = Build(name);
            CueSpec recipe = cue.RecipeAt(lowering);
            foreach (CueGlide glide in Glides)
            {
                for (int darkness = 1; darkness < cue.DarknessSteps; darkness++)
                {
                    short[] before = cue.Samples(glide, darkness - 1, lowering), now = cue.Samples(glide, darkness, lowering);
                    Assert.True(Loud(now) < Loud(before) - 0.5, $"{name} {glide} step {darkness} lowering {lowering} loudness");
                    if (glide == CueGlide.Level)
                    {
                        Assert.True(PowerAboveCorner(recipe, now) < PowerAboveCorner(recipe, before), $"{name} step {darkness} lowering {lowering} above the corner");
                    }
                }
            }
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void A_rising_cue_rises_and_a_falling_cue_falls(string name)
        {
            CueVersions cue = Build(name);
            double pitch = cue.Recipe.FrequencyHz;

            // Where the pitch stands, on average, in the first and in the last third of a
            // cue that travels the coding's glide.
            double low = pitch * Math.Pow(2, -Coding.GlideSemitones / 36.0);
            double high = pitch * Math.Pow(2, Coding.GlideSemitones / 36.0);

            foreach (CueGlide glide in new[] { CueGlide.Rising, CueGlide.Falling })
            {
                short[] samples = cue.Samples(glide, 0);
                int third = samples.Length / 3;
                short[] start = samples.Take(third).ToArray();
                short[] end = samples.Skip(samples.Length - third).ToArray();

                double startsLow = CueShapeTests.PowerAt(start, low) / CueShapeTests.PowerAt(start, high);
                double endsHigh = CueShapeTests.PowerAt(end, high) / CueShapeTests.PowerAt(end, low);
                if (glide == CueGlide.Rising)
                {
                    Assert.True(startsLow > 4 && endsHigh > 4, $"{name} rising: {startsLow:F1}, {endsHigh:F1}");
                }
                else
                {
                    Assert.True(startsLow < 0.25 && endsHigh < 0.25, $"{name} falling: {startsLow:F2}, {endsHigh:F2}");
                }
            }
        }

        [Theory]
        [MemberData(nameof(CuesAtEveryDistance))]
        public void A_farther_version_is_lower_by_the_codings_steps(string name, int lowering)
        {
            // Near or far has a third sign since round 103: the pitch. Step 0 is the cue as
            // made; the last step is lower by the coding's whole drop; the steps are even.
            CueVersions cue = Build(name);
            double semitones = lowering * Coding.FarPitchSemitones / (Coding.PitchSteps - 1);
            double expected = cue.Recipe.FrequencyHz * Math.Pow(2, -semitones / 12.0);

            Assert.Equal(expected, cue.RecipeAt(lowering).FrequencyHz, 6);
            Assert.Equal(cue.Recipe.DarkenCornerHz * expected / cue.Recipe.FrequencyHz, cue.RecipeAt(lowering).DarkenCornerHz, 6);

            // And the samples say so: the cue's strongest tone lies at that pitch, well
            // within a third of the way to the next step.
            double stepCents = 100.0 * Coding.FarPitchSemitones / (Coding.PitchSteps - 1);
            Assert.InRange(CentsFrom(cue.Samples(CueGlide.Level, 0, lowering), expected), -stepCents / 3, stepCents / 3);
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void A_farther_version_is_never_sharper_than_a_nearer_one(string name)
        {
            CueVersions cue = Build(name);
            double before = double.MaxValue;
            for (int lowering = 0; lowering < cue.PitchSteps; lowering++)
            {
                double sharpness = Sharpness.Acum(cue.Samples(CueGlide.Level, 0, lowering), CueSynth.SampleRate);
                Assert.True(sharpness < before, $"{name} at lowering {lowering}: {sharpness:F2} acum after {before:F2}");
                before = sharpness;
            }
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void The_versions_come_in_the_steps_the_coding_names(string name)
        {
            CueVersions cue = Build(name);

            Assert.Equal(Coding.DarknessSteps, cue.DarknessSteps);
            Assert.Equal(Coding.PitchSteps, cue.PitchSteps);
            Assert.Throws<ArgumentOutOfRangeException>(() => cue.Samples(CueGlide.Level, Coding.DarknessSteps));
            Assert.Throws<ArgumentOutOfRangeException>(() => cue.Samples(CueGlide.Level, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => cue.Samples(CueGlide.Level, 0, Coding.PitchSteps));
            Assert.Throws<ArgumentOutOfRangeException>(() => cue.Samples(CueGlide.Level, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => cue.RecipeAt(Coding.PitchSteps));
        }

        [Fact]
        public void A_coding_without_a_drop_of_pitch_makes_every_step_the_cue_as_made()
        {
            // The pitch sign can be switched off with one number.
            var flat = new CueCoding { FarPitchSemitones = 0 };
            CueVersions cue = CueVersions.Build("Ping", CueSounds.Ping, flat);

            Assert.Equal(cue.Samples(CueGlide.Level, 0, 0), cue.Samples(CueGlide.Level, 0, flat.PitchSteps - 1));
        }

        [Theory]
        [InlineData("Ping", 1.90)]
        [InlineData("Tock", 1.08)]
        public void No_cue_is_sharper_than_a_listener_found_comfortable(string name, double atMost)
        {
            // Round 103, by ear: the ping at 2.14 acum was a little too sharp, the knock
            // at 1.10 less so; the plain tick of the sound check, 1.42, was not too sharp.
            // The bounds sit just above what the cues measure since then (1.86 and 1.05),
            // so a change that makes one sharper again has to be made knowingly.
            double sharpness = Sharpness.Acum(Build(name).Samples(CueGlide.Level, 0), CueSynth.SampleRate);

            Assert.True(sharpness <= atMost, $"{name} is {sharpness:F2} acum");
        }

        [Fact]
        public void The_cues_do_not_sound_alike()
        {
            // "What it is" is the cue's own sound: at one distance the two differ by more
            // than an octave in pitch.
            double ping = CueSounds.Ping.FrequencyHz, tock = CueSounds.Tock.FrequencyHz;

            Assert.True(Math.Max(ping, tock) / Math.Min(ping, tock) >= 2);

            // And the pitch that says the distance must not carry one cue into the other's
            // place: the ping at its lowest (far) stays a fifth and more above the knock at
            // its highest (near).
            double lowestPing = Build("Ping").RecipeAt(Coding.PitchSteps - 1).FrequencyHz;
            double highestTock = Build("Tock").RecipeAt(0).FrequencyHz;

            Assert.True(lowestPing / highestTock >= 1.5, $"{lowestPing:F0} Hz against {highestTock:F0} Hz");
        }

        [Fact]
        public void A_cue_that_cannot_be_that_loud_without_clipping_is_refused_by_name()
        {
            var tooLoud = new CueCoding { LoudnessLkfs = 0 };

            InvalidOperationException refused = Assert.Throws<InvalidOperationException>(() => CueVersions.Build("Ping", CueSounds.Ping, tooLoud));

            Assert.Contains("Ping", refused.Message);
        }
    }
}
