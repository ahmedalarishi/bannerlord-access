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
            return recipe.Tones()
                .Select(tone => tone.Multiple * recipe.FrequencyHz)
                .Distinct()
                .Where(frequency => frequency > recipe.DarkenCornerHz && frequency < CueSynth.SampleRate / 2.0)
                .Sum(frequency => CueShapeTests.PowerAt(samples, frequency));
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

        /// <summary>
        /// Where a part of a cue stands, in semitones from the cue's pitch: the place where
        /// all the tones of its recipe together fit the part best. One tone alone would not
        /// do for a chord: while it glides, its root passes where its third was a moment ago.
        /// </summary>
        private static double StandsAt(CueSpec recipe, short[] part)
        {
            double best = -1, at = 0;
            for (double semitones = -6; semitones <= 6; semitones += 0.1)
            {
                double pitch = recipe.FrequencyHz * Math.Pow(2, semitones / 12.0);
                double fit = recipe.Tones().Sum(tone => tone.Strength * Math.Sqrt(CueShapeTests.PowerAt(part, tone.Multiple * pitch)));
                if (fit > best)
                {
                    best = fit;
                    at = semitones;
                }
            }

            return at;
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void A_rising_cue_rises_and_a_falling_cue_falls(string name)
        {
            CueVersions cue = Build(name);
            foreach (CueGlide glide in new[] { CueGlide.Rising, CueGlide.Level, CueGlide.Falling })
            {
                short[] samples = cue.Samples(glide, 0);
                int third = samples.Length / 3;
                double travelled = StandsAt(cue.Recipe, samples.Skip(samples.Length - third).ToArray())
                    - StandsAt(cue.Recipe, samples.Take(third).ToArray());

                // From the middle of the first third to the middle of the last lie two
                // thirds of the coding's glide, give or take what the cue's dying away
                // weighs toward the start of each.
                double expected = (int)glide * Coding.GlideSemitones * 2 / 3;
                Assert.True(Math.Abs(travelled - expected) <= 1, $"{name} {glide}: {travelled:F1} semitones, not {expected:F1}");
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

        // ---- the sounds of people (round 121) ----

        /// <summary>A cue as an ear gets it, ahead and straight behind, at every other step of its pitch.</summary>
        private static List<double[]> Pictures(string name)
        {
            CueVersions cue = Build(name);
            return (from lowering in Enumerable.Range(0, cue.PitchSteps).Where(step => step % 2 == 0)
                    from darkness in new[] { 0, cue.DarknessSteps - 1 }
                    select SoundPicture.Of(cue.Samples(CueGlide.Level, darkness, lowering))).ToList();
        }

        private static double ClosestTheyCome(List<double[]> one, List<double[]> other)
        {
            return one.Min(a => other.Min(b => SoundPicture.Apart(a, b)));
        }

        [Fact]
        public void Any_two_cues_are_as_far_apart_as_the_ping_and_the_knock_whatever_their_distances()
        {
            // What a thing is, is told by its sound alone, and the distance moves every
            // sound's pitch by a fifth. So two cues are compared at all their distances,
            // ahead and behind, and the closest they ever come is what counts. The measure
            // of "far enough apart" is the pair a listener tells apart with ease.
            Dictionary<string, List<double[]>> pictures = CueSounds.All.ToDictionary(cue => cue.Key, cue => Pictures(cue.Key));
            double enough = 0.9 * ClosestTheyCome(pictures[CueSounds.PingName], pictures[CueSounds.TockName]);
            Assert.True(enough > 0.5, $"the measure itself: {enough:F2}");

            List<string> names = pictures.Keys.ToList();
            for (int one = 0; one < names.Count; one++)
            {
                for (int other = one + 1; other < names.Count; other++)
                {
                    double apart = ClosestTheyCome(pictures[names[one]], pictures[names[other]]);
                    Assert.True(apart >= enough, $"{names[one]} and {names[other]} come within {apart:F2}; {enough:F2} is wanted");
                }
            }
        }

        [Fact]
        public void The_picture_of_a_sound_takes_no_notice_of_its_volume_and_does_of_its_kind()
        {
            short[] ping = Build(CueSounds.PingName).Samples(CueGlide.Level, 0);
            short[] quiet = ping.Select(sample => (short)(sample / 4)).ToArray();
            short[] oneStepFarther = Build(CueSounds.PingName).Samples(CueGlide.Level, 0, 1);
            short[] tick = Build(CueSounds.TickName).Samples(CueGlide.Level, 0);

            Assert.Equal(0, SoundPicture.Apart(SoundPicture.Of(ping), SoundPicture.Of(ping)), 9);
            Assert.True(SoundPicture.Apart(SoundPicture.Of(ping), SoundPicture.Of(quiet)) < 0.05);
            Assert.True(SoundPicture.Apart(SoundPicture.Of(ping), SoundPicture.Of(oneStepFarther)) < 0.4);
            Assert.True(SoundPicture.Apart(SoundPicture.Of(ping), SoundPicture.Of(tick)) > 1.2);
        }

        /// <summary>How long a cue takes from a tenth of its strength to nine tenths, in milliseconds.</summary>
        private static double RiseOf(short[] samples)
        {
            double[] strength = StrengthOver(samples, 4);
            double most = strength.Max();
            return (Array.FindIndex(strength, one => one >= 0.9 * most) - Array.FindIndex(strength, one => one >= 0.1 * most)) * 1000.0 / CueSynth.SampleRate;
        }

        /// <summary>How deeply a cue's strength beats, faster than thirty times a second: zero for a smooth sound.</summary>
        private static double RoughnessOf(short[] samples)
        {
            double[] fine = StrengthOver(samples, 3), slow = new double[samples.Length];
            int half = CueSynth.SampleRate * 15 / 1000;
            for (int i = 0; i < slow.Length; i++)
            {
                int from = Math.Max(0, i - half), to = Math.Min(slow.Length, i + half);
                double sum = 0;
                for (int at = from; at < to; at += 16)
                {
                    sum += fine[at];
                }

                slow[i] = sum / ((to - from + 15) / 16);
            }

            double most = slow.Max();
            List<double> dips = Enumerable.Range(half, slow.Length - 2 * half)
                .Where(i => slow[i] > 0.3 * most)
                .Select(i => (fine[i] - slow[i]) / slow[i])
                .ToList();
            return Math.Sqrt(dips.Average(dip => dip * dip));
        }

        /// <summary>The strength of a sound around each of its samples, over so many milliseconds.</summary>
        private static double[] StrengthOver(short[] samples, double milliseconds)
        {
            int half = (int)(CueSynth.SampleRate * milliseconds / 2000.0);
            var before = new double[samples.Length + 1];
            for (int i = 0; i < samples.Length; i++)
            {
                before[i + 1] = before[i] + (double)samples[i] * samples[i];
            }

            return Enumerable.Range(0, samples.Length)
                .Select(i =>
                {
                    int from = Math.Max(0, i - half), to = Math.Min(samples.Length, i + half);
                    return Math.Sqrt((before[to] - before[from]) / (to - from));
                })
                .ToArray();
        }

        [Fact]
        public void The_coo_is_the_softest_cue_it_swells_and_has_the_least_sharpness()
        {
            // The owner asked for a very soft sound, something like "wu", for the people who
            // are neither friend nor enemy: it is heard the most. Of two that soft, they
            // chose the softer (round 122).
            double Sharp(string name) => Sharpness.Acum(Build(name).Samples(CueGlide.Level, 0), CueSynth.SampleRate);
            double Rise(string name) => RiseOf(Build(name).Samples(CueGlide.Level, 0));

            Assert.True(Sharp(CueSounds.CooName) <= 0.65, $"{Sharp(CueSounds.CooName):F2} acum");
            Assert.True(Rise(CueSounds.CooName) >= 20, $"{Rise(CueSounds.CooName):F1} ms");
            foreach (string other in CueSounds.All.Select(cue => cue.Key).Where(name => name != CueSounds.CooName))
            {
                Assert.True(Sharp(other) > Sharp(CueSounds.CooName) + 0.3, $"{other}: {Sharp(other):F2} acum");
            }

            foreach (string struck in new[] { CueSounds.PingName, CueSounds.TockName, CueSounds.TickName, CueSounds.ChimeName })
            {
                Assert.True(Rise(struck) < 6, $"{struck}: {Rise(struck):F1} ms");
            }
        }

        [Fact]
        public void The_coo_keeps_a_low_profile_at_every_distance_and_behind_it_is_quieter()
        {
            // The owner's choice (round 122): someone on no side needs no more than a plain
            // tone. Its overtones stay far below its pitch, so behind there is hardly any
            // brightness left to lose, and it has to be clearly quieter there.
            CueVersions coo = Build(CueSounds.CooName);
            for (int lowering = 0; lowering < coo.PitchSteps; lowering++)
            {
                CueSpec recipe = coo.RecipeAt(lowering);
                short[] ahead = coo.Samples(CueGlide.Level, 0, lowering), behind = coo.Samples(CueGlide.Level, coo.DarknessSteps - 1, lowering);

                double own = CueShapeTests.PowerAt(ahead, recipe.FrequencyHz);
                double above = recipe.Tones().Where(tone => tone.Multiple > 1).Sum(tone => CueShapeTests.PowerAt(ahead, tone.Multiple * recipe.FrequencyHz));
                Assert.True(10 * Math.Log10(above / own) <= -9, $"lowering {lowering}: the overtones lie at {10 * Math.Log10(above / own):F1} dB");

                double quieter = Loudness.Momentary(ahead, CueSynth.SampleRate) - Loudness.Momentary(behind, CueSynth.SampleRate);
                Assert.True(quieter >= 3, $"lowering {lowering}: behind it is {quieter:F1} dB quieter");
            }
        }

        [Fact]
        public void The_growl_is_the_rough_cue_at_every_distance_ahead_and_behind()
        {
            CueVersions growl = Build(CueSounds.GrowlName);
            for (int lowering = 0; lowering < growl.PitchSteps; lowering++)
            {
                foreach (int darkness in new[] { 0, growl.DarknessSteps - 1 })
                {
                    double rough = RoughnessOf(growl.Samples(CueGlide.Level, darkness, lowering));
                    Assert.True(rough >= 0.5, $"lowering {lowering}, darkness {darkness}: {rough:F2}");
                }
            }

            foreach (string smooth in new[] { CueSounds.PingName, CueSounds.ChimeName, CueSounds.CooName })
            {
                double rough = RoughnessOf(Build(smooth).Samples(CueGlide.Level, 0));
                Assert.True(rough <= 0.35, $"{smooth}: {rough:F2}");
            }
        }

        [Fact]
        public void No_sound_of_people_is_sharper_than_the_tick_that_a_listener_found_not_too_sharp()
        {
            double tick = Sharpness.Acum(Build(CueSounds.TickName).Samples(CueGlide.Level, 0), CueSynth.SampleRate);
            foreach (string name in new[] { CueSounds.CooName, CueSounds.ChimeName, CueSounds.GrowlName })
            {
                double sharpness = Sharpness.Acum(Build(name).Samples(CueGlide.Level, 0), CueSynth.SampleRate);
                Assert.True(sharpness <= tick, $"{name} is {sharpness:F2} acum, the tick {tick:F2}");
            }
        }

        [Fact]
        public void Every_cue_has_a_word_a_player_hears_for_it()
        {
            Assert.Equal(
                new[] { "ping", "knock", "tick", "coo", "chime", "growl" },
                CueSounds.All.Select(cue => CueSounds.SpokenWord(cue.Key)));
        }

        [Theory]
        [MemberData(nameof(Cues))]
        public void A_cue_is_found_by_its_name_whatever_the_case_and_comes_back_as_the_mod_spells_it(string name)
        {
            Assert.Equal(name, CueSounds.NameOf(name));
            Assert.Equal(name, CueSounds.NameOf(name.ToLowerInvariant()));
            Assert.Equal(name, CueSounds.NameOf(name.ToUpperInvariant()));
        }

        [Theory]
        [InlineData("Gong")]
        [InlineData("Tick ")]
        [InlineData("")]
        [InlineData(null)]
        public void A_name_that_is_no_cue_is_not_found(string? name)
        {
            Assert.Null(CueSounds.NameOf(name));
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
