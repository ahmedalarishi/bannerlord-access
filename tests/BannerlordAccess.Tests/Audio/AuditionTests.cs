using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The audition scenes, rendered through the real library and measured: what a listener
    /// is asked to judge by ear is first held to numbers here. The same scenes are written
    /// as sound files when a folder is named (see the last test).
    ///
    /// What this proves and what it cannot: it pins the mod's own codes as they leave the
    /// library. It cannot prove the sound device, or what a person perceives; the files
    /// and, after them, the quiz are for that.
    /// </summary>
    public class AuditionTests
    {
        /// <summary>The environment variable that names the folder the audition files are written into.</summary>
        public const string FolderVariable = "BANNERLORDACCESS_AUDITIONS";

        private static readonly CueCoding Coding = new CueCoding();
        private static readonly IReadOnlyList<Audition> All = Auditions.All(Coding);

        // Each scene is rendered once, by whoever asks first: a test, or one of the threads
        // that render ahead in the background. A test waits only for its own scene.
        private static readonly ConcurrentDictionary<string, Lazy<float[]>> Rendered = new ConcurrentDictionary<string, Lazy<float[]>>();
        private static int _renderingAhead;

        /// <summary>
        /// The renderings a listener compares, with the folder each is written into: the
        /// library's own ear data, the mod's own head model, and plain left and right.
        /// The tests name them by their number (1, 3 and 0), because the type is not public.
        /// </summary>
        private static readonly KeyValuePair<string, RenderLayout>[] Renderings =
        {
            new KeyValuePair<string, RenderLayout>("binaural", RenderLayout.Binaural),
            new KeyValuePair<string, RenderLayout>("head model", RenderLayout.BinauralHeadModel),
            new KeyValuePair<string, RenderLayout>("stereo", RenderLayout.Stereo),
        };

        private static readonly CueVersions Ping = CueVersions.Build("Ping", CueSounds.Ping, Coding);
        private static readonly CueVersions Tock = CueVersions.Build("Tock", CueSounds.Tock, Coding);

        /// <summary>The sound check's tick as a cue (round 105): an audition's candidate, not one of the mod's cue sounds.</summary>
        private static readonly CueVersions Tick = CueVersions.Build("Tick", Auditions.TickSpec, Coding);
        private static readonly IReadOnlyList<Comparison> Compared = Auditions.Comparisons(Coding);

        /// <summary>
        /// The first test to start sets every scene rendering in the background, side by side
        /// (round 115): the scenes were rendered one after another, and this class alone set
        /// the time of the whole run. Never from a static constructor: rendering started
        /// there hangs the test run.
        /// </summary>
        public AuditionTests()
        {
            RenderAhead();
        }

        private static void RenderAhead()
        {
            if (Interlocked.Exchange(ref _renderingAhead, 1) == 1)
            {
                return;
            }

            var work = new ConcurrentQueue<Action>();
            foreach (Audition audition in All)
            {
                foreach (KeyValuePair<string, RenderLayout> rendering in Renderings)
                {
                    work.Enqueue(() => Render(audition, rendering.Value));
                }
            }

            foreach (Comparison comparison in Compared)
            {
                for (int part = 0; part < comparison.Parts.Count; part++)
                {
                    int chosen = part;
                    work.Enqueue(() => Render(comparison, chosen));
                }
            }

            // One processor stays free for the test that waits for its own scene.
            for (int worker = 0; worker < Math.Max(1, Environment.ProcessorCount - 1); worker++)
            {
                var thread = new Thread(() =>
                {
                    while (work.TryDequeue(out Action? next))
                    {
                        try
                        {
                            next();
                        }
                        catch (Exception)
                        {
                            // The scene keeps its failure, and the test that asks for it fails with it.
                        }
                    }
                })
                {
                    IsBackground = true,
                    Name = "Audition rendering",
                };
                thread.Start();
            }
        }

        private static float[] Rendering(string key, Func<float[]> render)
        {
            return Rendered.GetOrAdd(key, _ => new Lazy<float[]>(render, LazyThreadSafetyMode.ExecutionAndPublication)).Value;
        }

        /// <summary>One part of a comparison as its own rendering renders it.</summary>
        private static float[] Render(Comparison comparison, int part)
        {
            KeyValuePair<RenderLayout, SoundScene> chosen = comparison.Parts[part];
            return Rendering(comparison.FileName + "|part " + part, () => chosen.Value.Render(chosen.Key));
        }

        private static Audition Named(string start) => All.Single(audition => audition.FileName.StartsWith(start, StringComparison.Ordinal));

        /// <summary>The ping as a place at this distance gets it: its pitch and its darkening corner there, by the coding.</summary>
        private static CueSpec PingAt(double meters) => Ping.RecipeAt(Placement.Place(0f, 0f, (float)meters, Coding).Lowering);

        /// <summary>The tick as a place at this distance gets it.</summary>
        private static CueSpec TickAt(double meters) => Tick.RecipeAt(Placement.Place(0f, 0f, (float)meters, Coding).Lowering);

        /// <summary>The pitch of the strongest tone of a stretch between two frequencies, looked for in steps of a tenth of a semitone.</summary>
        private static double StrongestHz(short[] mono, double fromHz, double toHz)
        {
            double strongest = -1, at = fromHz, step = Math.Pow(2, 10 / 1200.0);
            for (double hertz = fromHz; hertz <= toHz; hertz *= step)
            {
                double power = CueShapeTests.PowerAt(mono, hertz);
                if (power > strongest)
                {
                    strongest = power;
                    at = hertz;
                }
            }

            return at;
        }

        private static double Semitones(double fromHz, double toHz) => 12 * Math.Log(toHz / fromHz, 2);

        private static float[] Render(Audition audition, int layout) => Render(audition, (RenderLayout)layout);

        private static float[] Render(Audition audition, RenderLayout layout)
        {
            return Rendering(audition.FileName + "|" + layout, () => audition.Scene.Render(layout));
        }

        /// <summary>The energy of one channel over a stretch of frames.</summary>
        private static double Energy(float[] stereo, int channel, (int From, int To) frames)
        {
            double energy = 0;
            for (int frame = frames.From; frame < frames.To; frame++)
            {
                energy += stereo[2 * frame + channel] * (double)stereo[2 * frame + channel];
            }

            return energy;
        }

        /// <summary>The share of a stretch's energy that lies above a frequency, both channels together.</summary>
        private static double ShareAbove(float[] stereo, (int From, int To) frames, double cornerHz)
        {
            // A plain high-pass of the second order (the textbook one, Q 0.707).
            double w = 2 * Math.PI * cornerHz / SoundScene.Rate, alpha = Math.Sin(w) / (2 * 0.7071), cos = Math.Cos(w);
            double b0 = (1 + cos) / 2 / (1 + alpha), b1 = -(1 + cos) / (1 + alpha), b2 = b0;
            double a1 = -2 * cos / (1 + alpha), a2 = (1 - alpha) / (1 + alpha);

            double whole = 0, above = 0;
            for (int channel = 0; channel < 2; channel++)
            {
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int frame = frames.From; frame < frames.To; frame++)
                {
                    double x = stereo[2 * frame + channel];
                    double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                    x2 = x1;
                    x1 = x;
                    y2 = y1;
                    y1 = y;
                    whole += x * x;
                    above += y * y;
                }
            }

            return above / whole;
        }

        /// <summary>When each cue of a stretch begins, in seconds from the stretch's start.</summary>
        private static List<double> Onsets(float[] stereo, (int From, int To) frames)
        {
            const int hop = SoundScene.Rate / 200; // five milliseconds
            var levels = new List<double>();
            for (int start = frames.From; start + hop <= frames.To; start += hop)
            {
                levels.Add(Energy(stereo, 0, (start, start + hop)) + Energy(stereo, 1, (start, start + hop)));
            }

            double threshold = levels.Max() * 0.01;
            var onsets = new List<double>();
            int quietFor = 100;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] > threshold)
                {
                    if (quietFor >= 4)
                    {
                        onsets.Add(i * hop / (double)SoundScene.Rate);
                    }

                    quietFor = 0;
                }
                else
                {
                    quietFor++;
                }
            }

            return onsets;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Every_audition_sounds_and_none_reaches_full_scale(int layout)
        {
            foreach (Audition audition in All)
            {
                float[] samples = Render(audition, layout);
                float loudest = samples.Max(sample => Math.Abs(sample));

                Assert.Equal((int)Math.Round((audition.Scene.Seconds + 0.25) * SoundScene.Rate) * 2, samples.Length);
                Assert.True(loudest > 0.05, $"{audition.FileName} is all but silent");
                Assert.True(loudest < 0.98, $"{audition.FileName} reaches {loudest:F3} of full scale");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Left_is_on_the_left_and_right_is_on_the_right(int layout)
        {
            Audition audition = Named("01");
            float[] samples = Render(audition, layout);
            (int, int) left = audition.Scene.Segment(Auditions.Left), right = audition.Scene.Segment(Auditions.Right);

            Assert.True(Energy(samples, 0, left) > 2 * Energy(samples, 1, left));
            Assert.True(Energy(samples, 1, right) > 2 * Energy(samples, 0, right));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Behind_reaches_the_ears_duller_than_ahead(int layout)
        {
            Audition audition = Named("03");
            float[] samples = Render(audition, layout);

            // The scene plays five meters away; the ping's corner moves with its pitch.
            double corner = PingAt(5).DarkenCornerHz;
            double ahead = ShareAbove(samples, audition.Scene.Segment(Auditions.Ahead), corner);
            double behind = ShareAbove(samples, audition.Scene.Segment(Auditions.Behind), corner);

            Assert.True(ahead > 2 * behind, $"share above the corner: ahead {ahead:P0}, behind {behind:P0}");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Ahead_and_behind_reach_both_ears_alike(int layout)
        {
            Audition audition = Named("03");
            float[] samples = Render(audition, layout);
            foreach (string label in new[] { Auditions.Ahead, Auditions.Behind })
            {
                (int, int) frames = audition.Scene.Segment(label);
                Assert.InRange(Energy(samples, 0, frames) / Energy(samples, 1, frames), 0.8, 1.25);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Above_and_below_keep_their_glide_through_the_rendering(int layout)
        {
            // The rendering must not undo the code. Measured on the first cue of each
            // stretch, in its first and its last third: how strong the cue is at its own
            // pitch, and at the two pitches a gliding cue passes through there.
            Audition audition = Named("04");
            float[] samples = Render(audition, layout);
            double pitch = PingAt(10).FrequencyHz; // all three places of the scene are ten meters away
            double low = pitch * Math.Pow(2, -Coding.GlideSemitones / 36.0), high = pitch * Math.Pow(2, Coding.GlideSemitones / 36.0);
            int cue = (int)(CueSounds.Ping.Milliseconds * SoundScene.Rate / 1000), third = cue / 3;

            short[] Start(string label) => Mono(samples, audition.Scene.Segment(label).From, third);
            short[] End(string label) => Mono(samples, audition.Scene.Segment(label).From + cue - third, third);
            double At(short[] part, double frequency) => CueShapeTests.PowerAt(part, frequency);

            // Above: it begins low and ends high.
            Assert.True(At(Start(Auditions.Above), low) > 4 * At(Start(Auditions.Above), high));
            Assert.True(At(End(Auditions.Above), high) > 4 * At(End(Auditions.Above), low));

            // Below: it begins high and ends low.
            Assert.True(At(Start(Auditions.Below), high) > 4 * At(Start(Auditions.Below), low));
            Assert.True(At(End(Auditions.Below), low) > 4 * At(End(Auditions.Below), high));

            // Level: it stays at its own pitch from beginning to end.
            foreach (short[] part in new[] { Start(Auditions.Level), End(Auditions.Level) })
            {
                Assert.True(At(part, pitch) > 4 * At(part, low) && At(part, pitch) > 4 * At(part, high));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Coming_closer_the_cue_repeats_faster_and_going_away_slower(int layout)
        {
            Audition audition = Named("05");
            float[] samples = Render(audition, layout);
            List<double> closer = Onsets(samples, audition.Scene.Segment(Auditions.ComingCloser));
            List<double> away = Onsets(samples, audition.Scene.Segment(Auditions.GoingAway));

            // The first two seconds against the last two of each stretch.
            int Count(List<double> onsets, double from) => onsets.Count(t => t >= from && t < from + 2);

            Assert.True(Count(closer, 0) < Count(closer, Auditions.ApproachSeconds - 2), $"closer: {Count(closer, 0)} then {Count(closer, Auditions.ApproachSeconds - 2)}");
            Assert.True(Count(away, 0) > Count(away, Auditions.ApproachSeconds - 2), $"away: {Count(away, 0)} then {Count(away, Auditions.ApproachSeconds - 2)}");

            // At two meters the cue repeats at the coding's fastest: the last gaps say so.
            double lastGap = closer[closer.Count - 1] - closer[closer.Count - 2];
            Assert.InRange(lastGap, Coding.NearPeriodSeconds - 0.02, Coding.NearPeriodSeconds + 0.03);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Coming_closer_the_pitch_rises_and_going_away_it_falls(int layout)
        {
            // The third sign of the distance (round 103), measured on every cue of the two
            // stretches as it leaves the rendering.
            Audition audition = Named("05");
            float[] samples = Render(audition, layout);
            double lowest = PingAt(Auditions.FarMeters).FrequencyHz, asMade = CueSounds.Ping.FrequencyHz;
            int listen = (int)(0.08 * SoundScene.Rate);

            List<double> Pitches(string label)
            {
                (int From, int To) frames = audition.Scene.Segment(label);
                return Onsets(samples, frames)
                    .Select(onset => StrongestHz(Mono(samples, frames.From + (int)(onset * SoundScene.Rate), listen), lowest / 1.1, asMade * 1.1))
                    .ToList();
            }

            List<double> closer = Pitches(Auditions.ComingCloser), away = Pitches(Auditions.GoingAway);

            // From sixty meters to two the pitch climbs the coding's whole drop, and it
            // never steps down on the way.
            Assert.InRange(Semitones(closer.First(), closer.Last()), Coding.FarPitchSemitones - 0.7, Coding.FarPitchSemitones + 0.7);
            for (int i = 1; i < closer.Count; i++)
            {
                Assert.True(Semitones(closer[i - 1], closer[i]) > -0.4, $"closer, cue {i}: {closer[i - 1]:F0} Hz then {closer[i]:F0} Hz");
            }

            // Going away it falls, and never steps up. The last cue is a little short of
            // sixty meters, so it may be one step short of the lowest.
            Assert.True(Semitones(away.First(), away.Last()) < -(Coding.FarPitchSemitones - 1.7), $"away: {away.First():F0} Hz to {away.Last():F0} Hz");
            for (int i = 1; i < away.Count; i++)
            {
                Assert.True(Semitones(away[i - 1], away[i]) < 0.4, $"away, cue {i}: {away[i - 1]:F0} Hz then {away[i]:F0} Hz");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Far_is_the_lower_and_quieter_sound_and_behind_the_duller_one(int layout)
        {
            // The codes are heard together, so they are measured together: in the scene
            // that sets far against behind, each sign says its own thing and only that.
            Audition audition = Named("10");
            float[] samples = Render(audition, layout);
            CueSpec near = PingAt(Auditions.NearMeters), far = PingAt(Auditions.FarMeters);
            int cue = (int)(CueSounds.Ping.Milliseconds * SoundScene.Rate / 1000);

            (int From, int To) First(string label)
            {
                int from = audition.Scene.Segment(label).From;
                return (from, from + cue);
            }

            double Pitch(string label) => StrongestHz(Mono(samples, First(label).From, cue), far.FrequencyHz / 1.1, near.FrequencyHz * 1.1);
            double Level(string label) => Energy(samples, 0, First(label)) + Energy(samples, 1, First(label));

            // The pitch says the distance and nothing else: behind keeps the pitch of its distance.
            Assert.True(Semitones(far.FrequencyHz, near.FrequencyHz) > 5);
            Assert.InRange(Semitones(near.FrequencyHz, Pitch(Auditions.NearAhead)), -0.4, 0.4);
            Assert.InRange(Semitones(near.FrequencyHz, Pitch(Auditions.NearBehind)), -0.4, 0.4);
            Assert.InRange(Semitones(far.FrequencyHz, Pitch(Auditions.FarAhead)), -0.4, 0.4);
            Assert.InRange(Semitones(far.FrequencyHz, Pitch(Auditions.FarBehind)), -0.4, 0.4);

            // The dullness says behind and nothing else: at each distance, behind has less
            // above the cue's corner there than ahead has.
            double nearAhead = ShareAbove(samples, First(Auditions.NearAhead), near.DarkenCornerHz), nearBehind = ShareAbove(samples, First(Auditions.NearBehind), near.DarkenCornerHz);
            double farAhead = ShareAbove(samples, First(Auditions.FarAhead), far.DarkenCornerHz), farBehind = ShareAbove(samples, First(Auditions.FarBehind), far.DarkenCornerHz);
            Assert.True(nearBehind < 0.6 * nearAhead, $"near: ahead {nearAhead:P0}, behind {nearBehind:P0}");
            Assert.True(farBehind < 0.6 * farAhead, $"far: ahead {farAhead:P0}, behind {farBehind:P0}");

            // The volume follows the distance, ahead and behind alike.
            Assert.True(Level(Auditions.FarAhead) < 0.3 * Level(Auditions.NearAhead));
            Assert.True(Level(Auditions.FarBehind) < 0.3 * Level(Auditions.NearBehind));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Turning_right_the_sound_passes_on_the_left_first(int layout)
        {
            Audition audition = Named("06");
            float[] samples = Render(audition, layout);
            int quarter = (int)(Auditions.TurnSeconds / 4 * SoundScene.Rate), around = SoundScene.Rate / 2;

            (int, int) Around(string label, int quarters)
            {
                int centre = audition.Scene.Segment(label).From + quarters * quarter;
                return (centre - around, centre + around);
            }

            Assert.True(Energy(samples, 0, Around(Auditions.TurnRight, 1)) > 2 * Energy(samples, 1, Around(Auditions.TurnRight, 1)));
            Assert.True(Energy(samples, 1, Around(Auditions.TurnRight, 3)) > 2 * Energy(samples, 0, Around(Auditions.TurnRight, 3)));
            Assert.True(Energy(samples, 1, Around(Auditions.TurnLeft, 1)) > 2 * Energy(samples, 0, Around(Auditions.TurnLeft, 1)));
            Assert.True(Energy(samples, 0, Around(Auditions.TurnLeft, 3)) > 2 * Energy(samples, 1, Around(Auditions.TurnLeft, 3)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void With_the_meters_spoken_every_number_has_a_pitch_of_its_own(int layout)
        {
            // Round 105, a listener's ask: to judge the pitch that says the distance, the
            // file has to say the meters with each ping. The spoken numbers are chosen so
            // that each has a step of pitch to itself; this holds the scene to that.
            Audition audition = Named("11");
            float[] samples = Render(audition, layout);
            double lowest = PingAt(Auditions.FarMeters).FrequencyHz, asMade = CueSounds.Ping.FrequencyHz;
            int listen = (int)(0.08 * SoundScene.Rate), cue = (int)(CueSounds.Ping.Milliseconds * SoundScene.Rate / 1000);

            // Round 106: every ten meters from sixty down to twenty, then the nearer ones.
            Assert.Equal(new double[] { 60, 50, 40, 30, 20, 15, 10, 6, 4, 2 }, Auditions.SpokenDistances.Select(spoken => spoken.Value).ToArray());

            double pitchBefore = 0, levelBefore = 0, gapBefore = 0;
            foreach (KeyValuePair<string, double> spoken in Auditions.SpokenDistances)
            {
                (int From, int To) frames = audition.Scene.Segment(spoken.Key);
                List<double> onsets = Onsets(samples, frames);
                int first = frames.From + (int)(onsets[0] * SoundScene.Rate);
                double pitch = StrongestHz(Mono(samples, first, listen), lowest / 1.1, asMade * 1.1);
                double level = Energy(samples, 0, (first, first + cue)) + Energy(samples, 1, (first, first + cue));

                // The ping is the one the coding gives this distance.
                Assert.InRange(Semitones(PingAt(spoken.Value).FrequencyHz, pitch), -0.4, 0.4);

                // Nearer than the number before: higher, louder, and the pings closer together.
                double gap = onsets[1] - onsets[0];
                if (pitchBefore > 0)
                {
                    Assert.True(Semitones(pitchBefore, pitch) > 0.3, $"{spoken.Key} {pitchBefore:F0} Hz then {pitch:F0} Hz");
                    Assert.True(level > levelBefore, $"{spoken.Key} is not louder than the number before");
                    Assert.True(gap < gapBefore - 0.01, $"{spoken.Key} {gapBefore:F2} seconds between pings, then {gap:F2}");
                }

                pitchBefore = pitch;
                levelBefore = level;
                gapBefore = gap;
            }

            // The same distances once more, one ping each: the steps of pitch as a rising row.
            (int From, int To) row = audition.Scene.Segment(Auditions.AllEightAgain);
            List<double> rowOnsets = Onsets(samples, row);
            Assert.Equal(Auditions.SpokenDistances.Count, rowOnsets.Count);
            List<double> rowPitches = rowOnsets
                .Select(onset => StrongestHz(Mono(samples, row.From + (int)(onset * SoundScene.Rate), listen), lowest / 1.1, asMade * 1.1))
                .ToList();
            for (int i = 0; i < rowPitches.Count; i++)
            {
                Assert.InRange(Semitones(PingAt(Auditions.SpokenDistances[i].Value).FrequencyHz, rowPitches[i]), -0.4, 0.4);
            }
        }

        [Fact]
        public void The_tick_of_the_audition_is_the_sound_checks_tick()
        {
            // "Try out the ping from the F11 test" (round 105): the audition's tick is
            // that very sound, sample for sample, before the codes are laid on it.
            Assert.Equal(CueSynth.Tick(), CueSynth.Cue(Auditions.TickSpec.With(spec => spec.Peak = 0.5)));
        }

        [Fact]
        public void The_tick_is_the_less_sharp_sound_and_as_loud_as_the_ping()
        {
            short[] tick = Tick.Samples(CueGlide.Level, 0), ping = Ping.Samples(CueGlide.Level, 0);

            Assert.True(Sharpness.Acum(tick, CueSynth.SampleRate) < 0.85 * Sharpness.Acum(ping, CueSynth.SampleRate));
            Assert.InRange(Loudness.Momentary(tick, CueSynth.SampleRate) - Loudness.Momentary(ping, CueSynth.SampleRate), -0.2, 0.2);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Ping_or_tick_plays_each_sound_through_the_same_places(int layout)
        {
            Audition audition = Named("12");
            float[] samples = Render(audition, layout);
            int listen = (int)(0.05 * SoundScene.Rate);

            double PitchOf(string label, int cueNumber, double fromHz, double toHz)
            {
                (int From, int To) frames = audition.Scene.Segment(label);
                List<double> onsets = Onsets(samples, frames);
                return StrongestHz(Mono(samples, frames.From + (int)(onsets[cueNumber] * SoundScene.Rate), listen), fromHz, toHz);
            }

            double LevelOf(string label, int cueNumber)
            {
                (int From, int To) frames = audition.Scene.Segment(label);
                int from = frames.From + (int)(Onsets(samples, frames)[cueNumber] * SoundScene.Rate);
                return Energy(samples, 0, (from, from + listen)) + Energy(samples, 1, (from, from + listen));
            }

            // Each stretch plays its own sound: the ping at the ping's pitch for five meters,
            // the tick at the tick's. Each is looked for where its own pitch can lie (a
            // rendering may make the ping's first overtone its strongest tone).
            // The far tick (1,335 Hz) lies only a tone above the near ping (1,200 Hz), so
            // the two are looked for with little room to spare.
            double pingLow = PingAt(Auditions.FarMeters).FrequencyHz / 1.05, pingHigh = CueSounds.Ping.FrequencyHz * 1.05;
            double tickLow = TickAt(Auditions.FarMeters).FrequencyHz / 1.05, tickHigh = Auditions.TickSpec.FrequencyHz * 1.05;
            Assert.True(pingHigh < tickLow, "the ping's pitches and the tick's overlap");
            Assert.InRange(Semitones(PingAt(5).FrequencyHz, PitchOf(Auditions.PingAround, 0, pingLow, pingHigh)), -0.4, 0.4);
            Assert.InRange(Semitones(TickAt(5).FrequencyHz, PitchOf(Auditions.TickAround, 0, tickLow, tickHigh)), -0.4, 0.4);

            // And the tick's stretch has nothing to speak of at the ping's pitch.
            (int From, int To) tickFrames = audition.Scene.Segment(Auditions.TickAround);
            short[] firstTick = Mono(samples, tickFrames.From + (int)(Onsets(samples, tickFrames)[0] * SoundScene.Rate), listen);
            Assert.True(CueShapeTests.PowerAt(firstTick, TickAt(5).FrequencyHz) > 20 * CueShapeTests.PowerAt(firstTick, PingAt(5).FrequencyHz));

            // Around you: ahead, right, behind, left, twice. Eight cues of each sound.
            Assert.Equal(8, Onsets(samples, audition.Scene.Segment(Auditions.PingAround)).Count);
            Assert.Equal(8, Onsets(samples, audition.Scene.Segment(Auditions.TickAround)).Count);

            // Behind keeps the tick's pitch and takes its loudness: a single tone has no
            // brightness to lose, so for it "duller" can only be "quieter".
            Assert.InRange(Semitones(TickAt(5).FrequencyHz, PitchOf(Auditions.TickAround, 2, tickLow, tickHigh)), -0.4, 0.4);
            Assert.True(LevelOf(Auditions.TickAround, 2) < 0.4 * LevelOf(Auditions.TickAround, 0), "the tick behind is not clearly quieter than ahead");

            // Coming closer, both climb the coding's whole drop of pitch.
            foreach (KeyValuePair<string, CueVersions> part in new[]
            {
                new KeyValuePair<string, CueVersions>(Auditions.PingCloser, Ping),
                new KeyValuePair<string, CueVersions>(Auditions.TickCloser, Tick),
            })
            {
                (int From, int To) frames = audition.Scene.Segment(part.Key);
                List<double> onsets = Onsets(samples, frames);
                double near = part.Value.Recipe.FrequencyHz, far = part.Value.RecipeAt(part.Value.PitchSteps - 1).FrequencyHz;
                double first = StrongestHz(Mono(samples, frames.From + (int)(onsets.First() * SoundScene.Rate), listen), far / 1.1, near * 1.1);
                double last = StrongestHz(Mono(samples, frames.From + (int)(onsets.Last() * SoundScene.Rate), listen), far / 1.1, near * 1.1);
                Assert.InRange(Semitones(first, last), Coding.FarPitchSemitones - 0.8, Coding.FarPitchSemitones + 0.8);
            }
        }

        [Fact]
        public void A_comparison_plays_one_scene_two_ways_and_does_not_say_which_is_which()
        {
            foreach (Comparison comparison in Compared)
            {
                Assert.Equal(2, comparison.Parts.Count);

                // The same scene twice: the same labels after the first, at the same times.
                IReadOnlyList<SceneLabel> first = comparison.Parts[0].Value.Labels, second = comparison.Parts[1].Value.Labels;
                Assert.Equal(Auditions.FirstWay, first[0].Text);
                Assert.Equal(Auditions.SecondWay, second[0].Text);
                Assert.Equal(first.Skip(1).Select(label => label.Text), second.Skip(1).Select(label => label.Text));
                Assert.Equal(comparison.Parts[0].Value.Seconds, comparison.Parts[1].Value.Seconds, 6);

                // Neither the file's name, nor its question, nor a spoken label gives the ways away.
                string heard = comparison.FileName + " " + comparison.Question + " " + string.Join(" ", first.Concat(second).Select(label => label.Text));
                foreach (string word in new[]
                {
                    "binaural", "head model", "library", "ear data", "woo", "opens", "plain", "in the game",
                    "calm", "distance", "faster", "slower", "shorter", "longer", "seconds", "bar", "round 14",
                    "their own", "exactly", "double", "part again", "same as",
                })
                {
                    Assert.DoesNotContain(word, heard, StringComparison.OrdinalIgnoreCase);
                }

                Assert.Contains("Way one: ", comparison.Key);
                Assert.Contains("Way two: ", comparison.Key);
            }
        }

        [Fact]
        public void The_two_ways_of_a_comparison_differ_where_the_measurements_say_they_do()
        {
            // The comparison exists because of one measured difference (round 103): from
            // the diagonal to the side, the mod's own head model makes the nearer ear
            // louder and earlier together, and the library's ear data makes this cue's
            // level difference smaller. If both parts were rendered the same way by
            // mistake, this fails.
            Comparison comparison = Compared.Single(c => c.FileName.StartsWith("ahead-right", StringComparison.Ordinal));
            Assert.NotEqual(comparison.Parts[0].Key, comparison.Parts[1].Key);
            int cue = (int)((CueSounds.Ping.Milliseconds + 3) * SoundScene.Rate / 1000);

            double Louder(int part, string label)
            {
                int from = comparison.Parts[part].Value.Segment(label).From;
                return EarDifference.LevelDb(Render(comparison, part), from, from + cue);
            }

            double Earlier(int part, string label)
            {
                int from = comparison.Parts[part].Value.Segment(label).From;
                return EarDifference.LeadMicroseconds(Render(comparison, part), from, from + cue, SoundScene.Rate);
            }

            // The mod's own model, way two: both signs grow from the diagonal to the side.
            Assert.True(Louder(1, Auditions.Right) > Louder(1, Auditions.AheadRight) + 2, $"head model: {Louder(1, Auditions.AheadRight):F1} dB then {Louder(1, Auditions.Right):F1} dB");
            Assert.True(Earlier(1, Auditions.Right) > Earlier(1, Auditions.AheadRight) + 100);

            // Both ways put the sound on the right, and they are not the same rendering.
            Assert.True(Louder(0, Auditions.Right) > 3 && Louder(0, Auditions.AheadRight) > 3);
            Assert.True(Math.Abs(Louder(1, Auditions.Right) - Louder(0, Auditions.Right)) > 3);
        }

        // ---- the path beacon (round 108; one sound ahead and to the sides since round 109) ----------

        /// <summary>How much louder a stretch is in the right ear than in the left, in decibels.</summary>
        private static double RightOverLeftDb(float[] stereo, (int From, int To) frames)
        {
            return 10 * Math.Log10(Energy(stereo, 1, frames) / Energy(stereo, 0, frames));
        }

        [Fact]
        public void The_beacons_scene_plays_the_tick_wherever_the_path_is_ahead_or_to_a_side_and_the_knock_behind()
        {
            var bank = SharedCues.Bank;
            for (int part = 0; part < Auditions.BeaconParts.Count; part++)
            {
                double degrees = Auditions.BeaconParts[part].Value;
                string expected = Math.Abs(degrees) > PathBeacon.BehindDegrees ? CueSounds.TockName : CueSounds.TickName;
                List<PlayedSound> sounds = BeaconScript.Run(
                    Auditions.BeaconSeconds, _ => BeaconScript.Standing(degrees, Auditions.BeaconMeters), bank);

                Assert.True(sounds.Count >= 6, $"only {sounds.Count} sounds in three seconds at {degrees} degrees");
                Assert.All(sounds, sound => Assert.Equal(expected, sound.Cue));
                Assert.Equal(0.0, sounds[0].Seconds); // the first comes at once

                // Each from where the path leads: that is all that tells on course from off course.
                double radians = degrees * Math.PI / 180.0;
                Assert.All(sounds, sound =>
                {
                    Assert.Equal(Math.Sin(radians), sound.Where.Right, 3);
                    Assert.Equal(Math.Cos(radians), sound.Where.Ahead, 3);
                });
            }

            // The scene has the case the trial is about: off course, and close to on course.
            Assert.Contains(Auditions.BeaconParts, part => Math.Abs(part.Value) > PathBeacon.OnCourseLeaveDegrees && Math.Abs(part.Value) <= 30);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void The_beacons_sounds_reach_the_ears_from_where_the_words_say(int layout)
        {
            Audition audition = Named("13");
            float[] samples = Render(audition, layout);
            double Side(string label) => RightOverLeftDb(samples, audition.Scene.Segment(label));

            Assert.InRange(Side(Auditions.BeaconOnCourse), -1, 1);
            Assert.InRange(Side(Auditions.BeaconBehind), -1, 1);

            // A little to one side is that side, and less so than far to that side.
            Assert.True(Side(Auditions.BeaconLittleRight) > LittleToOneSideDb, $"a little right: {Side(Auditions.BeaconLittleRight):F1} dB");
            Assert.True(Side(Auditions.BeaconLittleLeft) < -LittleToOneSideDb, $"a little left: {Side(Auditions.BeaconLittleLeft):F1} dB");
            Assert.True(Side(Auditions.BeaconRight) > Side(Auditions.BeaconLittleRight) + 2);
            Assert.True(Side(Auditions.BeaconLeft) < Side(Auditions.BeaconLittleLeft) - 2);

            // Without the words, the same six again: each in its own stretch of the last part.
            (int from, int _) = audition.Scene.Segment(Auditions.BeaconAgain);
            int each = (int)Math.Round((Auditions.BeaconAgainSeconds + Auditions.Pause) * SoundScene.Rate);
            double[] sides = Enumerable.Range(0, Auditions.BeaconParts.Count)
                .Select(part => RightOverLeftDb(samples, (from + part * each, from + (part + 1) * each))).ToArray();
            Assert.InRange(sides[0], -1, 1);
            Assert.True(sides[1] > LittleToOneSideDb);
            Assert.True(sides[2] < -LittleToOneSideDb);
            Assert.True(sides[3] > sides[1] + 2);
            Assert.True(sides[4] < sides[2] - 2);
            Assert.InRange(sides[5], -1, 1);
        }

        /// <summary>
        /// How much louder the near ear has the tick when the path is twenty degrees to
        /// one side, at the least, in either headphone rendering. Measured in round 109:
        /// 3.3 dB through the library's ear data and 6.8 dB through the mod's own head
        /// model (at sixty degrees 13.4 and 14.5). A listener notices about one decibel
        /// between the ears.
        /// </summary>
        private const double LittleToOneSideDb = 2.5;

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void Each_of_the_beacons_two_sounds_reaches_the_ears_at_its_own_pitch(int layout)
        {
            // The tick and the knock differ in pitch by far more than a distance moves
            // either of them (a fifth). Each stretch of the scene has its own cue's pitch
            // as the stronger of the two.
            Audition audition = Named("13");
            float[] samples = Render(audition, layout);
            var bank = SharedCues.Bank;
            int lowering = Placement.Place(0f, 0f, (float)Auditions.BeaconMeters, Coding).Lowering;
            var pitches = new[] { CueSounds.TickName, CueSounds.TockName }
                .ToDictionary(name => name, name => bank.Cue(name).RecipeAt(lowering).FrequencyHz);
            Assert.True(Semitones(pitches[CueSounds.TockName], pitches[CueSounds.TickName]) > 16);

            string StrongestCue(string label)
            {
                (int From, int To) frames = audition.Scene.Segment(label);
                int first = frames.From + (int)(Onsets(samples, frames)[0] * SoundScene.Rate);
                short[] sound = Mono(samples, first, (int)(0.06 * SoundScene.Rate));
                return pitches.OrderByDescending(pitch => CueShapeTests.PowerAt(sound, pitch.Value)).First().Key;
            }

            Assert.Equal(CueSounds.TickName, StrongestCue(Auditions.BeaconOnCourse));
            Assert.Equal(CueSounds.TickName, StrongestCue(Auditions.BeaconLittleRight));
            Assert.Equal(CueSounds.TickName, StrongestCue(Auditions.BeaconLittleLeft));
            Assert.Equal(CueSounds.TickName, StrongestCue(Auditions.BeaconRight));
            Assert.Equal(CueSounds.TickName, StrongestCue(Auditions.BeaconLeft));
            Assert.Equal(CueSounds.TockName, StrongestCue(Auditions.BeaconBehind));
        }

        [Fact]
        public void A_walk_with_the_beacon_is_ticks_ahead_to_the_bend_ticks_on_the_right_ticks_ahead_again_and_then_silence()
        {
            BeaconWalk walk = BeaconWalk.Simulate();
            List<PlayedSound> sounds = BeaconScript.Run(walk.Seconds, walk.At, SharedCues.Bank);
            float onCourse = (float)Math.Sin(PathBeacon.OnCourseDegrees * Math.PI / 180) + 0.01f;
            float stillOnCourse = (float)Math.Sin(PathBeacon.OnCourseLeaveDegrees * Math.PI / 180) + 0.01f;

            // It is the tick from the first sound to the last: no ping, no knock.
            Assert.All(sounds, sound => Assert.Equal(CueSounds.TickName, sound.Cue));

            // To the bend: from straight ahead, and faster and faster.
            List<PlayedSound> toTheBend = sounds.Where(sound => sound.Seconds <= walk.BendAt).ToList();
            Assert.True(toTheBend.Count >= 12);
            Assert.All(toTheBend, sound => Assert.True(Math.Abs(sound.Where.Right) < 0.02f));
            double firstGap = toTheBend[1].Seconds - toTheBend[0].Seconds;
            double lastGap = toTheBend[toTheBend.Count - 1].Seconds - toTheBend[toTheBend.Count - 2].Seconds;
            Assert.True(firstGap > 2.5 * lastGap, $"first gap {firstGap:F2} s, last gap {lastGap:F2} s");

            // Past the bend: the path goes off to the right, and the tick says so from there within a beat.
            List<PlayedSound> afterTheBend = sounds.Where(sound => sound.Seconds > walk.BendAt).ToList();
            Assert.True(afterTheBend[0].Seconds - walk.BendAt < 0.25);
            Assert.True(afterTheBend[0].Where.Right > 0.9f);

            // While the walker has not turned yet, it stays on the right.
            Assert.All(afterTheBend.Where(sound => sound.Seconds <= walk.TurnFrom), sound => Assert.True(sound.Where.Right > 0.9f));

            // The turn brings it around to the front, never back out again, and there it stays.
            int firstAhead = afterTheBend.FindIndex(sound => Math.Abs(sound.Where.Right) <= onCourse);
            Assert.True(firstAhead > 0);
            Assert.True(afterTheBend[firstAhead].Seconds > walk.TurnFrom);
            for (int i = 1; i <= firstAhead; i++)
            {
                Assert.True(afterTheBend[i].Where.Right <= afterTheBend[i - 1].Where.Right + 0.01f);
            }

            Assert.All(afterTheBend.Skip(firstAhead), sound => Assert.True(Math.Abs(sound.Where.Right) <= stillOnCourse));

            // On course is heard at once: within the step of turning the beacon watches for, and the gap it keeps between sounds.
            double onCourseAt = Enumerable.Range(0, walk.Frames.Count)
                .Select(frame => (Seconds: (double)frame / BeaconScript.FramesASecond, Moment: walk.Frames[frame]))
                .First(frame => frame.Seconds > walk.TurnFrom && Math.Abs(BannerlordAccess.Services.NavBearingComposer.SignedAngleDegrees(
                    frame.Moment.HeadingX, frame.Moment.HeadingY,
                    BeaconWalk.Target.X - frame.Moment.X, BeaconWalk.Target.Y - frame.Moment.Y)) <= PathBeacon.OnCourseDegrees).Seconds;
            double atMost = PathBeacon.TurnedDegrees / BeaconWalk.TurnRate + PathBeacon.MinimumGap.TotalSeconds + 2.0 / BeaconScript.FramesASecond;
            Assert.InRange(afterTheBend[firstAhead].Seconds - onCourseAt, 0, atMost);

            // Nothing after the target is reached, and never two sounds too close together.
            Assert.DoesNotContain(sounds, sound => sound.Seconds > walk.ReachedAt + 0.02);
            for (int i = 1; i < sounds.Count; i++)
            {
                Assert.True(sounds[i].Seconds - sounds[i - 1].Seconds >= PathBeacon.MinimumGap.TotalSeconds - 1e-9);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void The_walk_reaches_the_ears_as_the_beacon_played_it(int layout)
        {
            BeaconWalk walk = BeaconWalk.Simulate();
            List<PlayedSound> sounds = BeaconScript.Run(walk.Seconds, walk.At, SharedCues.Bank);
            Audition audition = Named("14");
            float[] samples = Render(audition, layout);
            (int from, int to) = audition.Scene.Segment(Auditions.BeaconWalkStart);
            int At(double seconds) => from + (int)Math.Round(seconds * SoundScene.Rate);

            // As many sounds as the beacon played, and each where it played it.
            Assert.Equal(sounds.Count, Onsets(samples, (from, to)).Count);

            // To the bend both ears alike; between the bend and the turn the right ear has it.
            // Straight to one side a single tone is at its weakest between the ears (the
            // head's bright spot, round 104): the tick measured 5.8 dB there through the
            // library's ear data, where the ping had more than six.
            Assert.InRange(RightOverLeftDb(samples, (from, At(walk.BendAt))), -1, 1);
            Assert.True(RightOverLeftDb(samples, (At(walk.BendAt + 0.05), At(walk.TurnFrom))) > 4);

            // Once the target is reached there is nothing but the last sound dying away.
            double whole = Energy(samples, 0, (from, to)) + Energy(samples, 1, (from, to));
            (int, int) after = (At(walk.ReachedAt + 0.2), to);
            Assert.True(Energy(samples, 0, after) + Energy(samples, 1, after) < whole * 1e-6);
        }

        // ---- the sweep (round 111) -----------------------------------------------------------------

        /// <summary>Each sound of a stretch by itself: from its onset, for as long as a ping and its ringing in the ears last.</summary>
        private static List<(int From, int To)> Sounds(float[] stereo, (int From, int To) frames)
        {
            int length = (int)(0.15 * SoundScene.Rate);
            return Onsets(stereo, frames)
                .Select(onset => frames.From + (int)(onset * SoundScene.Rate))
                .Select(from => (from, Math.Min(frames.To, from + length)))
                .ToList();
        }

        [Fact]
        public void A_sweep_is_one_ping_for_each_thing_a_step_apart_from_left_to_right_and_then_its_line()
        {
            StageResult result = StageScript.Run(Auditions.Standing(Auditions.SweepFiveThings), SharedCues.Bank);

            Assert.Equal(5, result.Sounds.Count);
            Assert.All(result.Sounds, sound => Assert.Equal(CueSounds.PingName, sound.Cue));
            Assert.Equal(0.0, result.Sounds[0].Seconds); // the first on the frame of the key
            for (int i = 1; i < result.Sounds.Count; i++)
            {
                Assert.True(result.Sounds[i].Where.Right > result.Sounds[i - 1].Where.Right, "sound " + i + " is not further right");
                Assert.InRange(
                    result.Sounds[i].Seconds - result.Sounds[i - 1].Seconds,
                    SurroundSweep.Step.TotalSeconds - 1.0 / StageScript.FramesASecond - 1e-6,
                    SurroundSweep.Step.TotalSeconds + 1.0 / StageScript.FramesASecond + 1e-6);
            }

            KeyValuePair<double, string> line = Assert.Single(result.Lines);
            Assert.Equal("Objects: 5 targets.", line.Value);
            Assert.True(line.Key >= result.Sounds.Last().Seconds + SurroundSweep.LineAfter.TotalSeconds - 1e-6);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void A_sweep_reaches_the_ears_from_left_to_right(int layout)
        {
            Audition audition = Named("15");
            float[] samples = Render(audition, layout);

            List<(int From, int To)> three = Sounds(samples, audition.Scene.Segment(Auditions.SweepThree));
            Assert.Equal(3, three.Count);
            Assert.True(RightOverLeftDb(samples, three[0]) < -3, $"the first: {RightOverLeftDb(samples, three[0]):F1} dB");
            Assert.InRange(RightOverLeftDb(samples, three[1]), -1, 1);
            Assert.True(RightOverLeftDb(samples, three[2]) > 3, $"the last: {RightOverLeftDb(samples, three[2]):F1} dB");

            // Five: each one further to the right in the ears than the one before, up to
            // the last pair, where a single-toned sound straight to the side is no
            // further to that side than one ahead of the side line (the head's bright spot).
            List<(int From, int To)> five = Sounds(samples, audition.Scene.Segment(Auditions.SweepUntold));
            Assert.Equal(5, five.Count);
            double[] sides = five.Select(sound => RightOverLeftDb(samples, sound)).ToArray();
            Assert.True(sides[0] < -3 && sides[1] < -3, $"the two on the left: {sides[0]:F1} and {sides[1]:F1} dB");
            Assert.InRange(sides[2], -1, 1);
            Assert.True(sides[3] > 3 && sides[4] > 3, $"the two on the right: {sides[3]:F1} and {sides[4]:F1} dB");
        }

        [Fact]
        public void What_is_behind_is_played_after_the_pause()
        {
            StageResult result = StageScript.Run(Auditions.Standing(Auditions.SweepTwoAndTwoThings), SharedCues.Bank);

            Assert.Equal(4, result.Sounds.Count);
            Assert.True(result.Sounds[0].Where.Ahead > 0 && result.Sounds[1].Where.Ahead > 0);
            Assert.True(result.Sounds[2].Where.Ahead < 0 && result.Sounds[3].Where.Ahead < 0);
            Assert.True(result.Sounds[2].Where.Right < result.Sounds[3].Where.Right); // left to right again
            Assert.InRange(
                result.Sounds[2].Seconds - result.Sounds[1].Seconds,
                SurroundSweep.BehindPause.TotalSeconds - 1.0 / StageScript.FramesASecond - 1e-6,
                SurroundSweep.BehindPause.TotalSeconds + 1.0 / StageScript.FramesASecond + 1e-6);
            Assert.Equal("Objects: 4 targets, 2 of them behind you.", result.Lines.Single().Value);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void What_is_behind_reaches_the_ears_later_and_duller(int layout)
        {
            Audition audition = Named("16");
            float[] samples = Render(audition, layout);
            (int From, int To) frames = audition.Scene.Segment(Auditions.SweepTwoAndTwo);

            List<double> onsets = Onsets(samples, frames);
            Assert.Equal(4, onsets.Count);
            Assert.True(onsets[2] - onsets[1] > 2.5 * (onsets[1] - onsets[0]), "the pause before what is behind is not heard as one");

            List<(int From, int To)> sounds = Sounds(samples, frames);
            double corner = PingAt(6).DarkenCornerHz;
            double ahead = (ShareAbove(samples, sounds[0], corner) + ShareAbove(samples, sounds[1], corner)) / 2;
            double behind = (ShareAbove(samples, sounds[2], corner) + ShareAbove(samples, sounds[3], corner)) / 2;
            Assert.True(behind < 0.6 * ahead, $"above {corner:F0} Hz: {ahead:P0} ahead, {behind:P0} behind");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void In_a_sweep_a_near_thing_is_the_higher_and_louder_sound(int layout)
        {
            Audition audition = Named("17");
            float[] samples = Render(audition, layout);
            double Level((int From, int To) sound) => 10 * Math.Log10(Energy(samples, 0, sound) + Energy(samples, 1, sound));
            double Pitch((int From, int To) sound) => StrongestHz(Mono(samples, sound.From, (int)(0.08 * SoundScene.Rate)), 600, 1400);

            // Far, near, far.
            List<(int From, int To)> first = Sounds(samples, audition.Scene.Segment(Auditions.SweepNearFar));
            Assert.Equal(3, first.Count);
            Assert.True(Semitones(Pitch(first[0]), Pitch(first[1])) > 4, $"left {Pitch(first[0]):F0} Hz, ahead {Pitch(first[1]):F0} Hz");
            Assert.True(Semitones(Pitch(first[2]), Pitch(first[1])) > 4);
            Assert.True(Level(first[1]) > Level(first[0]) + 3);
            Assert.True(Level(first[1]) > Level(first[2]) + 3);

            // Near, far, near.
            List<(int From, int To)> second = Sounds(samples, audition.Scene.Segment(Auditions.SweepFarNear));
            Assert.Equal(3, second.Count);
            Assert.True(Semitones(Pitch(second[1]), Pitch(second[0])) > 4);
            Assert.True(Semitones(Pitch(second[1]), Pitch(second[2])) > 4);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void A_sweep_of_twelve_is_twelve_sounds_that_can_be_told_apart_in_time(int layout)
        {
            Audition audition = Named("18");
            float[] samples = Render(audition, layout);

            List<double> onsets = Onsets(samples, audition.Scene.Segment(Auditions.SweepTwelve));

            Assert.Equal(12, onsets.Count);
            double longest = Enumerable.Range(1, 11).Max(i => onsets[i] - onsets[i - 1]);
            Assert.InRange(longest, SurroundSweep.BehindPause.TotalSeconds - 0.03, SurroundSweep.BehindPause.TotalSeconds + 0.05);
            Assert.InRange(onsets[11] - onsets[0], 2.55, 2.65); // twelve things in two and a half seconds and a bit
        }

        [Fact]
        public void While_a_sweep_plays_the_beacon_rests_and_it_is_back_the_moment_the_line_is_said()
        {
            StageResult result = StageScript.Run(
                Auditions.StandingWithTheBeacon(), SharedCues.Bank, afterLastLine: Auditions.SweepBeaconAfter);
            double frame = 1.0 / StageScript.FramesASecond;
            double pressed = Auditions.SweepBeaconPressAt;
            double line = result.Lines.Single().Key;
            List<PlayedSound> pings = result.Sounds.Where(sound => sound.Cue == CueSounds.PingName).ToList();
            List<PlayedSound> ticks = result.Sounds.Where(sound => sound.Cue == CueSounds.TickName).ToList();

            // Before the key: the beacon alone.
            Assert.True(ticks.Count(tick => tick.Seconds < pressed) >= 4);
            Assert.DoesNotContain(pings, ping => ping.Seconds < pressed - 1e-9);

            // The key: the sweep's first sound on that very frame, and all five of them.
            Assert.Equal(Auditions.SweepWithBeaconThings.Count, pings.Count);
            Assert.InRange(pings[0].Seconds - pressed, -1e-9, frame + 1e-9);

            // From the key to the line: no tick at all.
            Assert.DoesNotContain(ticks, tick => tick.Seconds >= pressed - 1e-9 && tick.Seconds < line - 1e-9);
            Assert.Equal("Objects: 5 targets, 1 of them behind you.", result.Lines.Single().Value);

            // The line is said, the stage is free, and the beacon ticks again on the next frame.
            PlayedSound back = ticks.First(tick => tick.Seconds >= line - 1e-9);
            Assert.InRange(back.Seconds - line, -1e-9, frame + 1e-9);
            Assert.True(ticks.Count(tick => tick.Seconds > line) >= 4);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void The_sweep_with_the_beacon_reaches_the_ears_as_the_two_played_it(int layout)
        {
            StageResult result = StageScript.Run(
                Auditions.StandingWithTheBeacon(), SharedCues.Bank, afterLastLine: Auditions.SweepBeaconAfter);
            Audition audition = Named("19");
            float[] samples = Render(audition, layout);
            (int from, int _) = audition.Scene.Segment(Auditions.SweepWithBeacon);
            int to = samples.Length / 2;

            // As many sounds as the two systems played, each a sound of its own.
            Assert.Equal(result.Sounds.Count, Onsets(samples, (from, to)).Count);
        }

        // ---- the sounds of people (round 121) ------------------------------------------------------

        /// <summary>One sound as both ears together get it, from the moment it is played, as a picture to compare.</summary>
        private static double[] Heard(float[] stereo, int fromFrame) => SoundPicture.Of(Mono(stereo, fromFrame, (int)(0.19 * SoundScene.Rate)));

        /// <summary>A cue as it is made for a place, before any rendering, as a picture to compare.</summary>
        private static double[] Made(string cue, double degrees, double meters)
        {
            Spot spot = Spot.At(degrees, meters);
            PlacedCue placed = Placement.Place(spot.Right, spot.Up, spot.Ahead, Coding);
            return SoundPicture.Of(SharedCues.Bank.Cue(cue).Samples(placed.Glide, placed.Darkness, placed.Lowering));
        }

        /// <summary>Which of the candidates a sound is closest to, by its name.</summary>
        private static string Closest(double[] heard, IEnumerable<KeyValuePair<string, double[]>> candidates)
        {
            return candidates.OrderBy(candidate => SoundPicture.Apart(heard, candidate.Value)).First().Key;
        }

        /// <summary>
        /// How strong a cue's tones above its corner are beside those below it, as both ears
        /// together get them, in decibels. Tone by tone: the coo's own pitch lies so close
        /// below its corner that a filter would let it through.
        /// </summary>
        private static double BrightnessDb(float[] stereo, int fromFrame, CueSpec recipe)
        {
            short[] heard = Mono(stereo, fromFrame, (int)(recipe.Milliseconds * SoundScene.Rate / 1000));
            double Power(bool above) => recipe.Tones()
                .Select(tone => tone.Multiple * recipe.FrequencyHz)
                .Distinct()
                .Where(hertz => hertz > recipe.DarkenCornerHz == above)
                .Sum(hertz => CueShapeTests.PowerAt(heard, hertz));
            return 10 * Math.Log10(Power(above: true) / Power(above: false));
        }

        /// <summary>The words that follow a label in a scene.</summary>
        private static string LabelAfter(Audition audition, string label)
        {
            List<string> texts = audition.Scene.Labels.Select(one => one.Text).ToList();
            return texts[texts.IndexOf(label) + 1];
        }

        [Fact]
        public void The_untold_people_are_each_kind_once_near_and_once_far_and_each_once_ahead_and_once_behind()
        {
            foreach (SweepKind kind in Auditions.People)
            {
                Assert.Equal(new[] { false, true }, Auditions.PeopleUntold.Where(one => one.Kind == kind).Select(Auditions.IsFar).OrderBy(far => far));
                Assert.Equal(new[] { false, true }, Auditions.PeopleBehindUntold.Where(one => one.Kind == kind).Select(Auditions.IsBehind).OrderBy(behind => behind));
            }

            // Near and far do not give ahead and behind away: both come ahead, and both come behind.
            foreach (bool behind in new[] { false, true })
            {
                Assert.Equal(2, Auditions.PeopleBehindUntold.Where(one => Auditions.IsBehind(one) == behind).Select(Auditions.IsFar).Distinct().Count());
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Each_untold_person_reaches_the_ears_as_the_kind_the_answer_names(int layout)
        {
            Audition audition = Named("20");
            float[] samples = Render(audition, layout);
            for (int i = 0; i < Auditions.PeopleUntold.Count; i++)
            {
                Someone someone = Auditions.PeopleUntold[i];
                (int From, int To) stretch = audition.Scene.Segment(Auditions.Numbers[i]);
                Assert.Single(Onsets(samples, stretch));

                string taken = Closest(
                    Heard(samples, stretch.From),
                    Auditions.People.Select(kind => new KeyValuePair<string, double[]>(Auditions.NameOf(kind), Made(kind.DefaultCue, someone.Degrees, someone.Meters))));
                Assert.Equal(Auditions.NameOf(someone.Kind), taken);
                Assert.Equal(taken, LabelAfter(audition, Auditions.Numbers[i]));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Each_kind_of_person_is_duller_and_quieter_behind_than_ahead(int layout)
        {
            foreach (SweepKind kind in Auditions.People)
            {
                (double quieter, double duller) = BehindAgainstAhead((RenderLayout)layout, kind);
                Assert.True(quieter >= 3 && duller >= 3, $"{Auditions.NameOf(kind)} {quieter:F1} dB quieter, {duller:F1} dB duller");
            }
        }

        /// <summary>How much quieter and how much duller a kind of person is behind than ahead, as it reaches the ears, in decibels.</summary>
        private static (double Quieter, double Duller) BehindAgainstAhead(RenderLayout layout, SweepKind kind)
        {
            // Two sounds ahead, then two behind.
            Audition audition = Named("21");
            float[] samples = Render(audition, layout);
            List<(int From, int To)> sounds = Sounds(samples, audition.Scene.Segment(Auditions.NameOf(kind)));
            Assert.Equal(4, sounds.Count);

            CueSpec recipe = SharedCues.Bank.Cue(kind.DefaultCue).RecipeAt(Placement.Place(0f, 0f, (float)Auditions.PeopleMeters, Coding).Lowering);
            double Level((int From, int To) sound) => 10 * Math.Log10(Energy(samples, 0, sound) + Energy(samples, 1, sound));
            return (
                Math.Min(Level(sounds[0]) - Level(sounds[2]), Level(sounds[1]) - Level(sounds[3])),
                Math.Min(
                    BrightnessDb(samples, sounds[0].From, recipe) - BrightnessDb(samples, sounds[2].From, recipe),
                    BrightnessDb(samples, sounds[1].From, recipe) - BrightnessDb(samples, sounds[3].From, recipe)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Each_untold_person_reaches_the_ears_from_where_the_answer_says(int layout)
        {
            Audition audition = Named("21");
            float[] samples = Render(audition, layout);
            for (int i = 0; i < Auditions.PeopleBehindUntold.Count; i++)
            {
                Someone someone = Auditions.PeopleBehindUntold[i];
                (int From, int To) stretch = audition.Scene.Segment(Auditions.Numbers[i]);
                Assert.Single(Onsets(samples, stretch));

                string taken = Closest(
                    Heard(samples, stretch.From),
                    from degrees in new[] { 0.0, 180.0 }
                    from meters in new[] { Auditions.NearPerson, Auditions.FarPerson }
                    select new KeyValuePair<string, double[]>(
                        Auditions.WhereIs(new Someone(someone.Kind, degrees, meters)), Made(someone.Kind.DefaultCue, degrees, meters)));
                Assert.Equal(Auditions.WhereIs(someone), taken);
                Assert.Equal(taken, LabelAfter(audition, Auditions.Numbers[i]));
            }
        }

        [Fact]
        public void In_the_town_square_the_growl_is_where_the_answer_says_and_nowhere_else()
        {
            StageResult quiet = StageScript.Run(Auditions.TownSquare(Auditions.SquareWithoutEnemy), SharedCues.Bank);
            Assert.DoesNotContain(quiet.Sounds, sound => sound.Cue == CueSounds.GrowlName);
            Assert.Equal("1 friendly, 6 neutral, 2 things.", quiet.Lines.Single().Value);

            StageResult right = StageScript.Run(Auditions.TownSquare(Auditions.SquareWithEnemyRight), SharedCues.Bank);
            PlayedSound enemy = right.Sounds.Single(sound => sound.Cue == CueSounds.GrowlName);
            Assert.True(enemy.Where.Ahead > 0.3 && enemy.Where.Right > 0.3, "not ahead and to the right");
            Assert.Equal("1 hostile, 1 friendly, 5 neutral, 2 things.", right.Lines.Single().Value);

            StageResult behind = StageScript.Run(Auditions.TownSquare(Auditions.SquareWithEnemyBehind), SharedCues.Bank);
            enemy = behind.Sounds.Single(sound => sound.Cue == CueSounds.GrowlName);
            Assert.True(enemy.Where.Ahead < -0.3 && enemy.Where.Right < -0.3, "not behind and to the left");
            Assert.Equal("1 hostile, 1 friendly, 5 neutral, 1 thing. 2 of them behind you.", behind.Lines.Single().Value);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void In_a_sweep_of_a_town_square_every_sound_reaches_the_ears_as_its_own_kind(int layout)
        {
            Audition audition = Named("22");
            float[] samples = Render(audition, layout);
            foreach (KeyValuePair<string, IReadOnlyList<Someone>> sweep in new[]
            {
                new KeyValuePair<string, IReadOnlyList<Someone>>(Auditions.FirstSweep, Auditions.SquareWithoutEnemy),
                new KeyValuePair<string, IReadOnlyList<Someone>>(Auditions.SecondSweep, Auditions.SquareWithEnemyRight),
                new KeyValuePair<string, IReadOnlyList<Someone>>(Auditions.ThirdSweep, Auditions.SquareWithEnemyBehind),
            })
            {
                // The lists are written in the order a sweep plays them: so the sounds are held to them one by one.
                StageResult played = StageScript.Run(Auditions.TownSquare(sweep.Value), SharedCues.Bank);
                Assert.Equal(sweep.Value.Select(one => one.Kind.DefaultCue), played.Sounds.Select(sound => sound.Cue));

                int from = audition.Scene.Segment(sweep.Key).From;
                for (int i = 0; i < played.Sounds.Count; i++)
                {
                    Someone someone = sweep.Value[i];
                    string taken = Closest(
                        Heard(samples, from + (int)Math.Round(played.Sounds[i].Seconds * SoundScene.Rate)),
                        SweepKind.All.Select(kind => new KeyValuePair<string, double[]>(kind.DefaultCue, Made(kind.DefaultCue, someone.Degrees, someone.Meters))));
                    Assert.True(taken == someone.Kind.DefaultCue, $"{sweep.Key} Sound {i + 1}, a {someone.Kind.DefaultCue}, is closest to the {taken}");
                }
            }
        }

        [Fact]
        public void With_the_option_on_the_beacon_ticks_right_through_the_sweep()
        {
            StageResult result = StageScript.Run(
                Auditions.StandingWithTheBeacon(goesOn: true), SharedCues.Bank, afterLastLine: Auditions.SweepBeaconAfter);
            double pressed = Auditions.SweepBeaconPressAt;
            double line = result.Lines.Single().Key;
            List<double> ticks = result.Sounds.Where(sound => sound.Cue == CueSounds.TickName).Select(sound => sound.Seconds).ToList();

            // Never longer between two ticks during the sweep than before it.
            double Longest(IEnumerable<double> times) => times.Zip(times.Skip(1), (one, next) => next - one).Max();
            Assert.True(ticks.Count(tick => tick > pressed && tick < line) >= 3);
            Assert.InRange(Longest(ticks), 0, Longest(ticks.Where(tick => tick < pressed)) + 1.0 / StageScript.FramesASecond + 1e-6);

            // And the sweep is whole.
            Assert.Equal(Auditions.SweepWithBeaconThings.Count, result.Sounds.Count(sound => sound.Cue == CueSounds.PingName));
            Assert.Equal("Objects: 5 targets, 1 of them behind you.", result.Lines.Single().Value);
        }

        // ---- pulses (round 144) --------------------------------------------------------------------

        private const double Frame = 1.0 / StageScript.FramesASecond;

        private static List<double> Gaps(IEnumerable<PlayedSound> sounds)
        {
            List<double> times = sounds.Select(sound => sound.Seconds).ToList();
            return times.Zip(times.Skip(1), (one, next) => next - one).ToList();
        }

        /// <summary>Where a sound was played from: degrees clockwise from straight ahead.</summary>
        private static double DegreesOf(PlayedSound sound) => Math.Atan2(sound.Where.Right, sound.Where.Ahead) * 180 / Math.PI;

        /// <summary>The sounds of one of the people of a stretch: those played from where that one stands.</summary>
        private static List<PlayedSound> Of(IEnumerable<PlayedSound> sounds, Someone someone)
        {
            return sounds.Where(sound => Math.Abs(DegreesOf(sound) - someone.Degrees) < 0.5).ToList();
        }

        private static double PaceAt(double meters) => Placement.PeriodAt((float)meters, Coding);

        /// <summary>The identity the stage gives one of the people of a group: by their place in it.</summary>
        private static string IdIn(IReadOnlyList<Someone> group, Someone someone) => Auditions.PersonId(group.ToList().IndexOf(someone));

        /// <summary>
        /// The pace of one of the people of a group, as the mod has it: for whoever is no
        /// enemy a calm pace (round 145) that is a little their own, worked out from who
        /// they are (round 146); for an enemy the pace of the distance.
        /// </summary>
        private static double PaceOf(IReadOnlyList<Someone> group, Someone someone)
        {
            return PulsePace.Calm.SecondsFor(someone.Kind, IdIn(group, someone), PaceAt(someone.Meters));
        }

        /// <summary>
        /// Someone's sounds came when their own beat says (round 146): the first after
        /// their share of their pace, counted from the stretch's first frame, and then one
        /// every such pace, each in the first frame after it was due. One that fell on
        /// another sound of its kind came forty milliseconds after that one, and its beat
        /// stayed where it was.
        /// </summary>
        private static void AssertOnTheirOwnBeat(IReadOnlyList<PlayedSound> theirs, string id, double pace, double seconds)
        {
            double first = IdentityShare.Of(id) * pace;
            int fit = first < seconds ? 1 + (int)((seconds - first - 1e-9) / pace) : 0;
            Assert.InRange(theirs.Count, fit - 1, fit);
            for (int sound = 0; sound < theirs.Count; sound++)
            {
                double due = first + sound * pace;
                Assert.InRange(theirs[sound].Seconds, due - 1e-9, due + PulseBeat.Apart.TotalSeconds + 2 * Frame + 1e-3);
            }
        }

        /// <summary>By how many steps a played sound is lowered: the step whose version of its cue was played. The farther, the more.</summary>
        private static int LoweringOf(PlayedSound sound)
        {
            CueVersions cue = SharedCues.Bank.Cue(sound.Cue);
            for (int lowering = 0; lowering < cue.PitchSteps; lowering++)
            {
                foreach (CueGlide glide in new[] { CueGlide.Falling, CueGlide.Level, CueGlide.Rising })
                {
                    for (int darkness = 0; darkness < cue.DarknessSteps; darkness++)
                    {
                        if (cue.Samples(glide, darkness, lowering).SequenceEqual(sound.Samples))
                        {
                            return lowering;
                        }
                    }
                }
            }

            throw new InvalidOperationException($"The sound at {sound.Seconds:F2} seconds is no version of the {sound.Cue}.");
        }

        /// <summary>When the last of these sounds is over, in seconds into the stretch: the one that ends last, not the one that began last.</summary>
        private static double EndOfTheLast(IEnumerable<PlayedSound> sounds)
        {
            return sounds.Max(sound => sound.Seconds + (double)sound.Samples.Length / CueSynth.SampleRate);
        }

        /// <summary>How much sound a stretch holds for its length, both ears together.</summary>
        private static double MeanPower(float[] stereo, (int From, int To) frames)
        {
            return (Energy(stereo, 0, frames) + Energy(stereo, 1, frames)) / (frames.To - frames.From);
        }

        /// <summary>
        /// How strong the growl's three highest tones are in one ear over a stretch, for a
        /// growl from so far away. Nothing else that pulses reaches that high, and up
        /// there one ear gets clearly more than the other. Window by window: a tone that
        /// sounds again and again comes back at another phase each time, and one long
        /// measure would let the sounds cancel each other.
        /// </summary>
        private static double GrowlPower(float[] stereo, int channel, (int From, int To) frames, double meters)
        {
            CueSpec growl = SharedCues.Bank.Cue(CueSounds.GrowlName).RecipeAt(Placement.Place(0f, 0f, (float)meters, Coding).Lowering);
            double[] highest = growl.Tones().Select(tone => tone.Multiple * growl.FrequencyHz).Distinct().OrderByDescending(hertz => hertz).Take(3).ToArray();
            int window = SoundScene.Rate / 20;
            var one = new short[window];
            double power = 0;
            for (int start = frames.From; start + window <= frames.To; start += window)
            {
                for (int i = 0; i < window; i++)
                {
                    one[i] = (short)Math.Round(stereo[2 * (start + i) + channel] * short.MaxValue);
                }

                power += highest.Sum(hertz => CueShapeTests.PowerAt(one, hertz));
            }

            return power;
        }

        /// <summary>
        /// Round 145: a townsman keeps a calm pace wherever he stands. Until then this
        /// scene showed the pace of the distance, slow far away and fast beside the
        /// listener; an enemy still has it, and the tests of pulses hold that. Round 146:
        /// the pace is his own, and his first sound comes by his own share of it.
        /// </summary>
        [Fact]
        public void A_townsman_who_comes_closer_keeps_his_own_calm_pace_and_his_sound_gets_louder_and_higher()
        {
            StageResult far = StageScript.Run(Auditions.OnePulsing(_ => Auditions.PulseFarMeters), SharedCues.Bank, seconds: Auditions.PulseStandSeconds);
            StageResult walk = StageScript.Run(Auditions.OnePulsing(Auditions.PulseWalkMeters), SharedCues.Bank, seconds: Auditions.PulseWalkSeconds);
            StageResult near = StageScript.Run(Auditions.OnePulsing(_ => Auditions.PulseNearMeters), SharedCues.Bank, seconds: Auditions.PulseStandSeconds);

            // His own pace, within a tenth of the calm one. 2.03 seconds, worked out apart from the mod's code.
            double pace = PulsePace.Calm.SecondsFor(SweepKind.Neutral, "townsman", 0.3);
            Assert.InRange(pace, 2.02, 2.04);

            // A townsman and nobody else: the coo, from ahead and to the right, and never a word.
            // Wherever he stands and while he walks, that pace, to a frame.
            foreach ((StageResult part, double seconds) in new[]
            {
                (far, Auditions.PulseStandSeconds), (walk, Auditions.PulseWalkSeconds), (near, Auditions.PulseStandSeconds),
            })
            {
                Assert.Empty(part.Lines);
                Assert.All(part.Sounds, sound => Assert.Equal(CueSounds.CooName, sound.Cue));
                Assert.All(part.Sounds, sound => Assert.InRange(DegreesOf(sound), Auditions.PulseDegrees - 0.5, Auditions.PulseDegrees + 0.5));
                AssertOnTheirOwnBeat(part.Sounds, "townsman", pace, seconds);
                Assert.Equal(1 + (int)((seconds - IdentityShare.Of("townsman") * pace) / pace), part.Sounds.Count);
                Assert.All(Gaps(part.Sounds), gap => Assert.InRange(gap, pace - Frame - 1e-9, pace + Frame + 1e-9));
            }

            // By the distance he would be four times as fast beside the listener as far away.
            Assert.True(PaceAt(Auditions.PulseFarMeters) > 4 * PaceAt(Auditions.PulseNearMeters));

            // How near he is, is in the sound itself: on the way each one is louder and
            // higher than the one before it.
            Assert.True(walk.Sounds.Count >= 4, $"{walk.Sounds.Count} sounds on the way");
            for (int i = 1; i < walk.Sounds.Count; i++)
            {
                Assert.True(walk.Sounds[i].Where.Gain > walk.Sounds[i - 1].Where.Gain, $"sound {i} is no louder than the one before it");
                Assert.True(LoweringOf(walk.Sounds[i]) < LoweringOf(walk.Sounds[i - 1]), $"sound {i} is no higher than the one before it");
            }

            // And beside the listener he is far louder and higher than thirty meters away.
            Assert.True(near.Sounds[0].Where.Gain > 2 * far.Sounds[0].Where.Gain);
            Assert.True(LoweringOf(far.Sounds[0]) - LoweringOf(near.Sounds[0]) >= 8);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void The_pulse_that_comes_closer_reaches_the_ears_from_the_right_and_beside_you_louder(int layout)
        {
            Audition audition = Named("24");
            float[] samples = Render(audition, layout);
            (int From, int To) far = audition.Scene.Segment(Auditions.PulseFar);
            (int From, int To) walk = audition.Scene.Segment(Auditions.PulseComing);
            (int From, int To) near = audition.Scene.Segment(Auditions.PulseNear);

            // Far away each sound stands by itself: as many as pulses played.
            StageResult played = StageScript.Run(Auditions.OnePulsing(_ => Auditions.PulseFarMeters), SharedCues.Bank, seconds: Auditions.PulseStandSeconds);
            Assert.Equal(played.Sounds.Count, Onsets(samples, far).Count);

            // From the right, in every part. So low a sound gives the two ears nearly the same
            // through real ears: 3.5 dB measured with the library's ear data, 8.6 dB with the
            // mod's own head model.
            foreach ((int From, int To) part in new[] { far, walk, near })
            {
                Assert.True(RightOverLeftDb(samples, part) > 2, $"the right ear has {RightOverLeftDb(samples, part):F1} dB more than the left");
            }

            // Beside you there is more of him in the same time, though he sounds no more
            // often (round 145): each sound is louder. 5 to 7 times measured.
            Assert.True(MeanPower(samples, near) > 3 * MeanPower(samples, far), $"near {MeanPower(samples, near):E2}, far {MeanPower(samples, far):E2}");
        }

        [Fact]
        public void Among_four_who_pulse_the_growl_is_where_the_answer_says_and_nowhere_else()
        {
            Assert.Equal(
                new[] { "The enemy was ahead and to the left.", "There was no enemy.", "The enemy was behind you, on the right." },
                Auditions.PulsesOfFour.Select(Auditions.EnemyAnswer));

            Audition audition = Named("25");
            for (int i = 0; i < Auditions.PulsesOfFour.Count; i++)
            {
                IReadOnlyList<Someone> group = Auditions.PulsesOfFour[i];
                StageResult played = StageScript.Run(Auditions.Pulsing(group), SharedCues.Bank, seconds: Auditions.PulsesGroupSeconds);
                Assert.Empty(played.Lines);
                Assert.Equal(4, group.Count);

                // Every one of the four is heard: with the sound of their kind, from where
                // they stand, as often as their pace says. And nobody else is.
                foreach (Someone someone in group)
                {
                    List<PlayedSound> theirs = Of(played.Sounds, someone);
                    int fit = (int)(Auditions.PulsesGroupSeconds / PaceOf(group, someone));
                    Assert.InRange(theirs.Count, fit - 1, fit + 1);
                    Assert.All(theirs, sound => Assert.Equal(someone.Kind.DefaultCue, sound.Cue));
                }

                Assert.Equal(played.Sounds.Count, group.Sum(someone => Of(played.Sounds, someone).Count));

                // So the growl is the enemy's alone, and where there is no enemy there is no growl.
                Assert.Equal(
                    group.Where(someone => someone.Kind == SweepKind.Hostile).Sum(someone => Of(played.Sounds, someone).Count),
                    played.Sounds.Count(sound => sound.Cue == CueSounds.GrowlName));

                // The answer is said after the group, and it is the one made from the group.
                Assert.Equal(Auditions.EnemyAnswer(group), LabelAfter(audition, Auditions.Numbers[i]));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void The_enemy_among_four_reaches_the_ears_on_the_side_the_answer_names(int layout)
        {
            Audition audition = Named("25");
            float[] samples = Render(audition, layout);
            (int From, int To) left = audition.Scene.Segment(Auditions.Numbers[0]);
            (int From, int To) none = audition.Scene.Segment(Auditions.Numbers[1]);
            (int From, int To) right = audition.Scene.Segment(Auditions.Numbers[2]);
            double leftMeters = Auditions.PulsesEnemyAheadLeft.Single(one => one.Kind == SweepKind.Hostile).Meters;
            double rightMeters = Auditions.PulsesEnemyBehindRight.Single(one => one.Kind == SweepKind.Hostile).Meters;

            // Ahead and to the left: the left ear has more of the growl. Behind and on the right: the right ear.
            // Measured: 9 to 18 times as much on the left, 4 to 35 times on the right.
            double inLeftEar = GrowlPower(samples, 0, left, leftMeters), inRightEar = GrowlPower(samples, 1, left, leftMeters);
            Assert.True(inLeftEar > 2 * inRightEar, $"first group: left {inLeftEar:E2}, right {inRightEar:E2}");
            double behindLeftEar = GrowlPower(samples, 0, right, rightMeters), behindRightEar = GrowlPower(samples, 1, right, rightMeters);
            Assert.True(behindRightEar > 2 * behindLeftEar, $"third group: left {behindLeftEar:E2}, right {behindRightEar:E2}");

            // Without an enemy there is next to nothing up there, at either growl's pitch: a seventieth at the most, measured.
            double noneAtFirst = GrowlPower(samples, 0, none, leftMeters) + GrowlPower(samples, 1, none, leftMeters);
            double noneAtThird = GrowlPower(samples, 0, none, rightMeters) + GrowlPower(samples, 1, none, rightMeters);
            Assert.True(noneAtFirst < 0.05 * (inLeftEar + inRightEar), $"second group {noneAtFirst:E2} against {inLeftEar + inRightEar:E2}");
            Assert.True(noneAtThird < 0.05 * (behindLeftEar + behindRightEar), $"second group {noneAtThird:E2} against {behindLeftEar + behindRightEar:E2}");
        }

        [Fact]
        public void A_crowd_is_played_as_two_then_four_each_on_a_beat_of_their_own()
        {
            // Until round 145 a third part played six. Four is the most that pulse at
            // once since then: it is what this very scene found by ear.
            Assert.Equal(new[] { 2, 4 }, Auditions.PulsesCrowdSizes);
            Assert.Equal(PulseChoice.MostThings, Auditions.PulsesCrowd.Count);
            Assert.All(Auditions.PulsesCrowd, someone => Assert.Equal(SweepKind.Neutral, someone.Kind));

            var parts = new List<StageResult>();
            foreach (int size in Auditions.PulsesCrowdSizes)
            {
                List<Someone> people = Auditions.PulsesCrowd.Take(size).ToList();
                StageResult played = StageScript.Run(Auditions.Pulsing(people), SharedCues.Bank, seconds: Auditions.PulsesGroupSeconds);
                parts.Add(played);

                // Everyone of the part is heard, and nobody else.
                Assert.All(played.Sounds, sound => Assert.Equal(CueSounds.CooName, sound.Cue));
                Assert.Equal(played.Sounds.Count, people.Sum(someone => Of(played.Sounds, someone).Count));

                // Townspeople keep a calm pace, each on a beat of their own (round 146):
                // everyone's sounds come by their own share and their own pace. Round 145
                // had laid them into one bar, a half or a quarter of it apart.
                foreach (Someone someone in people)
                {
                    List<PlayedSound> theirs = Of(played.Sounds, someone);
                    Assert.True(theirs.Count >= 4, $"{IdIn(people, someone)} sounded {theirs.Count} times");
                    AssertOnTheirOwnBeat(theirs, IdIn(people, someone), PaceOf(people, someone), Auditions.PulsesGroupSeconds);
                }
            }

            // Nobody makes room for a newcomer: the first two sound at the same moments
            // with two more around as without them.
            foreach (Someone someone in Auditions.PulsesCrowd.Take(Auditions.PulsesCrowdSizes[0]))
            {
                Assert.Equal(Of(parts[0].Sounds, someone).Select(sound => sound.Seconds), Of(parts[1].Sounds, someone).Select(sound => sound.Seconds));
            }

            // More people, more sounds.
            Assert.True(parts[0].Sounds.Count < parts[1].Sounds.Count, $"{parts[0].Sounds.Count}, {parts[1].Sounds.Count}");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void In_the_crowd_each_part_has_more_sound_than_the_part_before(int layout)
        {
            Audition audition = Named("26");
            float[] samples = Render(audition, layout);
            List<double> loudness = Auditions.PulsesCrowdLabels.Select(label => MeanPower(samples, audition.Scene.Segment(label))).ToList();

            Assert.Equal(Auditions.PulsesCrowdSizes.Count, loudness.Count);
            Assert.True(loudness[0] < loudness[1], string.Join(", ", loudness.Select(one => one.ToString("E2"))));
        }

        [Fact]
        public void Beside_pulses_the_beacon_ticks_as_it_does_alone_and_everyone_pulses_as_without_it()
        {
            double seconds = Auditions.PulsesGroupSeconds + 2;
            StageResult together = StageScript.Run(Auditions.PulsingWithTheBeacon(), SharedCues.Bank, seconds: seconds);
            StageWorld onlyBeacon = Auditions.PulsingWithTheBeacon();
            onlyBeacon.PulsesOn = false;
            StageResult beaconAlone = StageScript.Run(onlyBeacon, SharedCues.Bank, seconds: seconds);
            StageResult pulsesAlone = StageScript.Run(Auditions.Pulsing(Auditions.PulsesBesideTheBeacon), SharedCues.Bank, seconds: seconds);

            // The tick: from straight ahead, at the pace of the path's distance, and not one moved by the pulses.
            List<PlayedSound> ticks = together.Sounds.Where(sound => sound.Cue == CueSounds.TickName).ToList();
            Assert.True(ticks.Count >= (int)(seconds / PaceAt(Auditions.BeaconMeters)) - 1);
            Assert.All(ticks, tick => Assert.InRange(DegreesOf(tick), -0.5, 0.5));
            Assert.Equal(beaconAlone.Sounds.Select(sound => sound.Seconds), ticks.Select(tick => tick.Seconds));
            Assert.All(beaconAlone.Sounds, sound => Assert.Equal(CueSounds.TickName, sound.Cue));

            // The people: each with their own sound, and not one moved by the beacon.
            List<PlayedSound> pulses = together.Sounds.Where(sound => sound.Cue != CueSounds.TickName).ToList();
            Assert.Equal(pulsesAlone.Sounds.Select(sound => (sound.Seconds, sound.Cue)), pulses.Select(sound => (sound.Seconds, sound.Cue)));
            foreach (Someone someone in Auditions.PulsesBesideTheBeacon)
            {
                List<PlayedSound> theirs = Of(pulses, someone);
                Assert.True(theirs.Count >= (int)(seconds / PaceOf(Auditions.PulsesBesideTheBeacon, someone)) - 1);
                Assert.All(theirs, sound => Assert.Equal(someone.Kind.DefaultCue, sound.Cue));
            }

            Assert.Empty(together.Lines);
        }

        [Fact]
        public void While_a_sweep_plays_no_pulse_sounds_and_when_its_line_is_said_they_are_back()
        {
            StageResult result = StageScript.Run(Auditions.PulsingWithASweep(), SharedCues.Bank, afterLastLine: Auditions.PulsesAfterSweep);
            double pressed = Auditions.PulsesSweepPressAt;
            double line = result.Lines.Single().Key;
            List<Someone> people = Auditions.PulsesAroundASweep.Where(one => one.Kind.IsPerson).ToList();
            List<PlayedSound> before = result.Sounds.Where(sound => sound.Seconds < pressed - 1e-9).ToList();
            List<PlayedSound> during = result.Sounds.Where(sound => sound.Seconds >= pressed - 1e-9 && sound.Seconds < line - 1e-9).ToList();
            List<PlayedSound> after = result.Sounds.Where(sound => sound.Seconds >= line - 1e-9).ToList();

            // Before the key: the three people pulse. The two things do not: things start switched off.
            Assert.Equal(3, people.Count);
            Assert.DoesNotContain(before, sound => sound.Cue == CueSounds.PingName);
            Assert.All(people, someone => Assert.True(Of(before, someone).Count >= (int)(pressed / PaceOf(Auditions.PulsesAroundASweep, someone)) - 1));

            // From the key to the line: the sweep, whole and in its own order, and not one pulse.
            Assert.Equal(Auditions.PulsesAroundASweep.Select(one => one.Kind.DefaultCue), during.Select(sound => sound.Cue));
            Assert.Equal("1 hostile, 1 friendly, 1 neutral, 2 things. 1 of them behind you.", result.Lines.Single().Value);

            // Its first sound waits until the last pulse is over, and a quiet longer (round
            // 145). At the key it lay on top of that pulse, and was one more pulse to the ear.
            double quiet = during[0].Seconds - EndOfTheLast(before);
            Assert.InRange(quiet, SurroundSweep.QuietBefore.TotalSeconds - 1e-9, SurroundSweep.QuietBefore.TotalSeconds + Frame + 1e-9);
            Assert.True(EndOfTheLast(before) > pressed, "a pulse was still sounding at the key: the scene shows what the quiet is for");

            // That pulse and the sweep's first sound are the same townsman's coo, from the
            // same place: the pair that was one sound to the ear in the owner's session.
            PlayedSound lastPulse = before.OrderBy(sound => sound.Seconds + (double)sound.Samples.Length / CueSynth.SampleRate).Last();
            Assert.Equal(CueSounds.CooName, lastPulse.Cue);
            Assert.Equal(CueSounds.CooName, during[0].Cue);
            Assert.Equal(DegreesOf(lastPulse), DegreesOf(during[0]), 3);

            // The line is said, the stage is free, and they are back: nobody in that very
            // frame, everyone within their own pace, and again no thing.
            Assert.DoesNotContain(after, sound => sound.Cue == CueSounds.PingName);
            Assert.True(after[0].Seconds > line + 1e-9);
            foreach (Someone someone in people)
            {
                List<PlayedSound> theirs = Of(after, someone);
                double pace = PaceOf(Auditions.PulsesAroundASweep, someone);
                Assert.InRange(theirs[0].Seconds - line, Frame - 1e-9, pace + Pulses.LookEvery.TotalSeconds + Frame);
                Assert.True(theirs.Count >= (int)(Auditions.PulsesAfterSweep / pace) - 1);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void The_sweep_among_pulses_reaches_the_ears_by_itself(int layout)
        {
            StageResult result = StageScript.Run(Auditions.PulsingWithASweep(), SharedCues.Bank, afterLastLine: Auditions.PulsesAfterSweep);
            Audition audition = Named("28");
            float[] samples = Render(audition, layout);
            int from = audition.Scene.Segment(Auditions.PulsesBeforeSweep).From;
            int At(double seconds) => from + (int)Math.Round(seconds * SoundScene.Rate);
            double line = result.Lines.Single().Key;

            // When the last pulse has died away, a quiet follows. From there to the line
            // each sound stands by itself, and they are the sweep's, the first one too
            // (round 145: until then it lay on top of the last pulse).
            double lastPulseOver = EndOfTheLast(result.Sounds.Where(sound => sound.Seconds < Auditions.PulsesSweepPressAt - 1e-9));
            double quietFrom = lastPulseOver + 0.02; // what the ear data still rings out
            List<PlayedSound> sweeps = result.Sounds.Where(sound => sound.Seconds > quietFrom && sound.Seconds < line - 1e-9).ToList();
            Assert.Equal(Auditions.PulsesAroundASweep.Count, sweeps.Count);
            Assert.Equal(sweeps.Count, Onsets(samples, (At(quietFrom), At(line))).Count);

            // The quiet before the sweep's first sound is one: next to nothing against the sweep itself.
            double during = MeanPower(samples, (At(sweeps[0].Seconds), At(line)));
            double quiet = MeanPower(samples, (At(quietFrom), At(sweeps[0].Seconds - 0.01)));
            Assert.True(quiet < 0.001 * during, $"the quiet {quiet:E2}, the sweep {during:E2}");

            // Before the key and after the line the pulses are there: no quiet like the one
            // before the sweep. Since round 145 they are sparser than a sweep, so there is
            // no longer more sound in them than in it.
            Assert.True(MeanPower(samples, (from, At(Auditions.PulsesSweepPressAt))) > 100 * quiet);
            Assert.True(MeanPower(samples, (At(line + 0.5), At(line + Auditions.PulsesAfterSweep))) > 100 * quiet);
        }

        // ---- a pace of one's own, two ways (round 146) ---------------------------------------------

        private static readonly PulsePace OnePaceForAll = new PulsePace(PulsePace.CalmSeconds, ownPaceWithin: 0);

        private static Comparison ComparisonNamed(string start) =>
            Compared.Single(comparison => comparison.FileName.StartsWith(start, StringComparison.Ordinal));

        private static StageResult TogetherAt(PulsePace pace) =>
            StageScript.Run(Auditions.PulsingTogether(pace), SharedCues.Bank, seconds: Auditions.PulsesOwnPaceSeconds);

        /// <summary>The sounds of one of the four people of round 146's comparison.</summary>
        private static List<PlayedSound> OfThe(StageResult played, int person) => Of(played.Sounds, Auditions.PulsesBeginTogether[person].Value);

        private static double OwnPaceOfThe(int person)
        {
            KeyValuePair<string, Someone> one = Auditions.PulsesBeginTogether[person];
            return PulsePace.Calm.SecondsFor(one.Value.Kind, one.Key, 0.3);
        }

        /// <summary>How many sounds of a stretch began less than a tenth of a second after the sound before them.</summary>
        private static int RightAfterAnother(StageResult played)
        {
            List<double> times = played.Sounds.Select(sound => sound.Seconds).OrderBy(seconds => seconds).ToList();
            return Enumerable.Range(1, times.Count - 1).Count(index => times[index] - times[index - 1] < 0.1);
        }

        /// <summary>
        /// How unlike two stretches of a rendering are, sample by sample and both ears:
        /// nothing for the same sound again, about one for two sounds that have nothing
        /// to do with each other.
        /// </summary>
        private static double Unlike(float[] stereo, int one, int other, int frames)
        {
            double difference = 0, power = 0;
            for (int sample = 0; sample < 2 * frames; sample++)
            {
                double a = stereo[2 * one + sample], b = stereo[2 * other + sample];
                difference += (a - b) * (a - b);
                power += a * a + b * b;
            }

            return difference / power;
        }

        [Fact]
        public void The_people_of_the_two_ways_are_four_who_are_no_enemies_and_two_townspeople_begin_together()
        {
            IReadOnlyList<KeyValuePair<string, Someone>> people = Auditions.PulsesBeginTogether;
            Assert.Equal(PulseChoice.MostThings, people.Count);
            Assert.Equal(3, people.Count(one => one.Value.Kind == SweepKind.Neutral));
            Assert.Equal(1, people.Count(one => one.Value.Kind == SweepKind.Friendly));

            // The pair: townspeople both, so theirs is the same sound, on the listener's two
            // sides. Their shares of a round are nearly the same, and their own paces are not.
            Assert.Same(SweepKind.Neutral, people[0].Value.Kind);
            Assert.Same(SweepKind.Neutral, people[1].Value.Kind);
            Assert.True(people[0].Value.Degrees < -45 && people[1].Value.Degrees > 45);
            double[] begins = people.Select(one => IdentityShare.Of(one.Key) * PulsePace.CalmSeconds).ToArray();
            Assert.InRange(begins[1] - begins[0], 0, 0.005);
            Assert.InRange(OwnPaceOfThe(1) - OwnPaceOfThe(0), 0.2, 0.3);

            // The other two begin elsewhere in the round: half a second and more from the pair and from each other.
            Assert.True(begins[2] - begins[1] > 0.5 && begins[3] - begins[2] > 0.5 && begins[0] + PulsePace.CalmSeconds - begins[3] > 0.5);
        }

        [Fact]
        public void One_pace_for_all_is_a_round_that_comes_back_the_same_with_its_double()
        {
            StageResult played = TogetherAt(OnePaceForAll);
            int rounds = (int)(Auditions.PulsesOwnPaceSeconds / PulsePace.CalmSeconds);

            Assert.Empty(played.Lines);
            for (int person = 0; person < Auditions.PulsesBeginTogether.Count; person++)
            {
                List<PlayedSound> theirs = OfThe(played, person);
                Assert.Equal(rounds, theirs.Count);
                Assert.All(theirs, sound => Assert.Equal(Auditions.PulsesBeginTogether[person].Value.Kind.DefaultCue, sound.Cue));
                Assert.All(Gaps(theirs), gap => Assert.InRange(gap, PulsePace.CalmSeconds - 1e-9, PulsePace.CalmSeconds + 1e-9));
            }

            Assert.Equal(rounds * Auditions.PulsesBeginTogether.Count, played.Sounds.Count);

            // Nobody else falls together with anybody: the double is the pair's, once a round.
            Assert.Equal(rounds, RightAfterAnother(played));

            // The pair, at every round: the second waits the forty milliseconds that lie
            // between two sounds of one kind, to a frame.
            List<PlayedSound> one = OfThe(played, 0), other = OfThe(played, 1);
            for (int round = 0; round < rounds; round++)
            {
                Assert.InRange(other[round].Seconds - one[round].Seconds, PulseBeat.Apart.TotalSeconds - 1e-9, PulseBeat.Apart.TotalSeconds + Frame + 1e-9);
            }
        }

        [Fact]
        public void With_a_pace_of_ones_own_everyone_goes_by_their_own_beat_and_the_two_part_again()
        {
            StageResult played = TogetherAt(PulsePace.Calm);

            Assert.Empty(played.Lines);
            for (int person = 0; person < Auditions.PulsesBeginTogether.Count; person++)
            {
                List<PlayedSound> theirs = OfThe(played, person);
                Assert.True(theirs.Count >= 7, $"person {person} sounded {theirs.Count} times");
                Assert.InRange(OwnPaceOfThe(person), 1.8, 2.2); // what the key beside the file says
                Assert.All(theirs, sound => Assert.Equal(Auditions.PulsesBeginTogether[person].Value.Kind.DefaultCue, sound.Cue));
                AssertOnTheirOwnBeat(theirs, Auditions.PulsesBeginTogether[person].Key, OwnPaceOfThe(person), Auditions.PulsesOwnPaceSeconds);
            }

            Assert.Equal(played.Sounds.Count, Enumerable.Range(0, Auditions.PulsesBeginTogether.Count).Sum(person => OfThe(played, person).Count));

            // The pair begins as a double here too. From then on their own paces take
            // them apart, by the 0.27 seconds that those differ, round after round.
            List<PlayedSound> one = OfThe(played, 0), other = OfThe(played, 1);
            Assert.InRange(other[0].Seconds - one[0].Seconds, PulseBeat.Apart.TotalSeconds - 1e-9, PulseBeat.Apart.TotalSeconds + Frame + 1e-9);
            double begins = (IdentityShare.Of(Auditions.PulsesBeginTogether[1].Key) * OwnPaceOfThe(1)) - (IdentityShare.Of(Auditions.PulsesBeginTogether[0].Key) * OwnPaceOfThe(0));
            double held = PulseBeat.Apart.TotalSeconds + 2 * Frame; // either may wait for the third townsperson's sound
            for (int round = 1; round <= 4; round++)
            {
                double apart = begins + round * (OwnPaceOfThe(1) - OwnPaceOfThe(0));
                Assert.InRange(other[round].Seconds - one[round].Seconds, apart - held - 1e-3, apart + held + 1e-3);
            }

            Assert.True(other[4].Seconds - one[4].Seconds > 1.0, "four rounds on they are more than a second apart");

            // Now and then two of the four fall together for a moment, as the key beside
            // the file says: five times in the stretch, the pair's beginning among them,
            // against once in every round with one pace for all.
            Assert.Equal(5, RightAfterAnother(played));
        }

        [Fact]
        public void To_the_ears_one_pace_for_all_is_the_same_round_again_and_a_pace_of_ones_own_never_is()
        {
            Comparison comparison = ComparisonNamed("two who begin together");
            float[] own = Render(comparison, 0), same = Render(comparison, 1);
            int ownFrom = comparison.Parts[0].Value.Segment(Auditions.PulsesBeginTogetherLabel).From;
            int sameFrom = comparison.Parts[1].Value.Segment(Auditions.PulsesBeginTogetherLabel).From;
            int round = (int)Math.Round(PulsePace.CalmSeconds * SoundScene.Rate);
            int rounds = (int)(Auditions.PulsesOwnPaceSeconds / PulsePace.CalmSeconds);

            // Both ways sound through the whole stretch, about as much: 33 sounds against 32.
            double ownPower = MeanPower(own, (ownFrom, ownFrom + rounds * round)), samePower = MeanPower(same, (sameFrom, sameFrom + rounds * round));
            Assert.InRange(ownPower / samePower, 0.7, 1.4);

            for (int index = 1; index + 1 < rounds; index++)
            {
                // Way two: a round is the round before it, sample for sample.
                double unlikeSame = Unlike(same, sameFrom + index * round, sameFrom + (index + 1) * round, round);
                Assert.True(unlikeSame < 0.01, $"way two, round {index} against the next: {unlikeSame:F4}");

                // Way one: it never is.
                double unlikeOwn = Unlike(own, ownFrom + index * round, ownFrom + (index + 1) * round, round);
                Assert.True(unlikeOwn > 0.5, $"way one, round {index} against the next: {unlikeOwn:F4}");
            }
        }

        [Fact]
        public void A_scene_renders_the_same_every_time()
        {
            Audition audition = Named("02");

            Assert.Equal(audition.Scene.Render(RenderLayout.Binaural), audition.Scene.Render(RenderLayout.Binaural));
        }

        [Fact]
        public void A_written_file_is_one_any_player_opens()
        {
            string path = Path.Combine(Path.GetTempPath(), "bannerlord-access-" + Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                WaveFile.Write(path, new[] { 0f, 0.5f, -0.5f, 1f, -1f, 0.25f }, channels: 2, sampleRate: 48000);
                byte[] bytes = File.ReadAllBytes(path);

                Assert.Equal(44 + 12, bytes.Length);
                Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
                Assert.Equal(36 + 12, BitConverter.ToInt32(bytes, 4));
                Assert.Equal("WAVEfmt ", Encoding.ASCII.GetString(bytes, 8, 8));
                Assert.Equal(1, BitConverter.ToInt16(bytes, 20));       // plain samples
                Assert.Equal(2, BitConverter.ToInt16(bytes, 22));       // channels
                Assert.Equal(48000, BitConverter.ToInt32(bytes, 24));
                Assert.Equal(192000, BitConverter.ToInt32(bytes, 28));  // bytes a second
                Assert.Equal(4, BitConverter.ToInt16(bytes, 32));       // bytes a frame
                Assert.Equal(16, BitConverter.ToInt16(bytes, 34));
                Assert.Equal("data", Encoding.ASCII.GetString(bytes, 36, 4));
                Assert.Equal(12, BitConverter.ToInt32(bytes, 40));
                Assert.Equal(new short[] { 0, 16384, -16384, 32767, -32767, 8192 },
                    Enumerable.Range(0, 6).Select(i => BitConverter.ToInt16(bytes, 44 + 2 * i)).ToArray());
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void A_file_is_never_written_with_clipping()
        {
            string path = Path.Combine(Path.GetTempPath(), "bannerlord-access-" + Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                Assert.Throws<InvalidOperationException>(() => WaveFile.Write(path, new[] { 0f, 1.2f }, channels: 2, sampleRate: 48000));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Writes the audition files, when <see cref="FolderVariable"/> names a folder:
        /// each scene in each rendering, with the spoken labels laid into their slots, and
        /// a list of what each file holds. <c>tools\render-auditions.ps1</c> runs this.
        /// Without the variable there is nothing to write, and the test says so by passing.
        /// </summary>
        [Fact]
        public void The_audition_files_are_written_when_a_folder_is_named()
        {
            string? folder = Environment.GetEnvironmentVariable(FolderVariable);
            if (string.IsNullOrWhiteSpace(folder))
            {
                return;
            }

            var index = new StringBuilder();
            index.AppendLine("Bannerlord Access: sound auditions");
            index.AppendLine();
            index.AppendLine("Listen with headphones. Each file says in words what comes next, then plays it.");
            index.AppendLine("Three folders hold the same scenes in three renderings, to compare:");
            index.AppendLine("  \"binaural\": for headphones, with the sound library's own ear data, measured on a model of a head.");
            index.AppendLine("  \"head model\": for headphones, with the mod's own simpler model: one ear louder and earlier, the other a little duller.");
            index.AppendLine("  \"stereo\": plain left and right.");
            index.AppendLine("In all three, behind is the duller sound, height is the pitch gliding up or down inside one sound,");
            index.AppendLine("and a nearer sound is faster, louder and higher in pitch: those are made in the cue itself.");
            index.AppendLine();

            Dictionary<string, float[]> spoken = SpokenLabels.Speak(
                All.SelectMany(audition => audition.Scene.Labels)
                    .Concat(Compared.SelectMany(comparison => comparison.Parts).SelectMany(part => part.Value.Labels))
                    .Select(label => label.Text),
                out string voiceName);

            foreach (KeyValuePair<string, RenderLayout> rendering in Renderings)
            {
                string into = Path.Combine(folder!, rendering.Key);
                Directory.CreateDirectory(into);
                foreach (Audition audition in All)
                {
                    float[] samples = (float[])Render(audition, rendering.Value).Clone();
                    foreach (SceneLabel label in audition.Scene.Labels)
                    {
                        LayIn(samples, spoken[label.Text], label);
                    }

                    WaveFile.Write(Path.Combine(into, audition.FileName + ".wav"), samples, channels: 2, sampleRate: SoundScene.Rate);
                }
            }

            foreach (Audition audition in All)
            {
                index.AppendLine($"{audition.FileName}.wav ({audition.Scene.Seconds:F0} seconds)");
                index.AppendLine("  To judge: " + audition.Question);
                foreach (SceneLabel label in audition.Scene.Labels)
                {
                    index.AppendLine($"  At {(int)label.StartSeconds / 60}:{(int)label.StartSeconds % 60:D2}: {label.Text}");
                }

                index.AppendLine();
            }

            // The comparisons: each scene in two renderings, back to back in one file.
            string compareInto = Path.Combine(folder!, "compare");
            Directory.CreateDirectory(compareInto);
            var keys = new StringBuilder();
            keys.AppendLine("Which way is which in the comparison files. Read this after listening.");
            keys.AppendLine();
            index.AppendLine("The folder \"compare\" holds one scene played two ways, back to back in one file.");
            index.AppendLine("The file says only \"Way one.\" and \"Way two.\"; which is which stands in \"which is which.txt\" beside it.");
            index.AppendLine();
            foreach (Comparison comparison in Compared)
            {
                var whole = new List<float>();
                index.AppendLine($"compare\\{comparison.FileName}.wav ({comparison.Seconds:F0} seconds)");
                index.AppendLine("  To judge: " + comparison.Question);
                for (int part = 0; part < comparison.Parts.Count; part++)
                {
                    float[] samples = (float[])Render(comparison, part).Clone();
                    double startsAt = whole.Count / 2.0 / SoundScene.Rate;
                    foreach (SceneLabel label in comparison.Parts[part].Value.Labels)
                    {
                        LayIn(samples, spoken[label.Text], label);
                        int at = (int)(startsAt + label.StartSeconds);
                        index.AppendLine($"  At {at / 60}:{at % 60:D2}: {label.Text}");
                    }

                    whole.AddRange(samples);
                }

                WaveFile.Write(Path.Combine(compareInto, comparison.FileName + ".wav"), whole.ToArray(), channels: 2, sampleRate: SoundScene.Rate);
                keys.AppendLine($"{comparison.FileName}.wav");
                keys.AppendLine("  " + comparison.Key);
                index.AppendLine();
            }

            File.WriteAllText(Path.Combine(compareInto, "which is which.txt"), keys.ToString(), new UTF8Encoding(false));

            index.AppendLine($"The labels are spoken by the Windows voice \"{voiceName}\". The cue sounds are made by the mod's own code.");

            File.WriteAllText(Path.Combine(folder!, "index.txt"), index.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder!, "measurements.txt"), Measurements(), new UTF8Encoding(false));
        }

        /// <summary>The scenes' numbers as they were rendered, without the labels: what the tests hold them to, written beside the files.</summary>
        private static string Measurements()
        {
            var text = new StringBuilder();
            text.AppendLine("The cue sounds as made, before any rendering.");
            foreach (CueVersions cue in CueSounds.All.Select(cue => SharedCues.Bank.Cue(cue.Key)))
            {
                int lowest = cue.PitchSteps - 1, darkest = cue.DarknessSteps - 1;
                double Sharp(int darkness, int lowering) => Sharpness.Acum(cue.Samples(CueGlide.Level, darkness, lowering), CueSynth.SampleRate);
                double Peak(int lowering) => cue.Samples(CueGlide.Level, 0, lowering).Max(sample => Math.Abs((int)sample)) / (double)short.MaxValue;
                text.AppendLine(
                    $"  {cue.Name}: {cue.Recipe.FrequencyHz:F0} Hz near, {cue.RecipeAt(lowest).FrequencyHz:F0} Hz at the far end. " +
                    $"Sharpness {Sharp(0, 0):F2} acum near and ahead, {Sharp(darkest, 0):F2} near and behind, {Sharp(0, lowest):F2} far and ahead. " +
                    $"Strongest sample at the common loudness: {Peak(0):F2} of full scale near, {Peak(lowest):F2} far.");
            }

            text.AppendLine($"  For comparison, the plain tick of the sound check: {Sharpness.Acum(CueSynth.Tick(), CueSynth.SampleRate):F2} acum.");
            text.AppendLine();
            text.AppendLine("The sound check's tick as a cue (the scene \"12 ping or tick\"): one tone, no overtones.");
            text.AppendLine(
                $"  {Tick.Recipe.FrequencyHz:F0} Hz near, {Tick.RecipeAt(Tick.PitchSteps - 1).FrequencyHz:F0} Hz at the far end. " +
                $"Behind, it keeps its sound and is {Loudness.Momentary(Tick.Samples(CueGlide.Level, 0), CueSynth.SampleRate) - Loudness.Momentary(Tick.Samples(CueGlide.Level, Tick.DarknessSteps - 1), CueSynth.SampleRate):F1} dB quieter; " +
                $"the ping behind is {Loudness.Momentary(Ping.Samples(CueGlide.Level, 0), CueSynth.SampleRate) - Loudness.Momentary(Ping.Samples(CueGlide.Level, Ping.DarknessSteps - 1), CueSynth.SampleRate):F1} dB quieter and duller.");
            foreach (KeyValuePair<string, RenderLayout> rendering in Renderings)
            {
                var places = new SoundScene(Coding);
                var labels = new[] { Auditions.AheadRight, Auditions.Right, Auditions.BehindRight };
                var degrees = new[] { 45.0, 90.0, 135.0 };
                for (int i = 0; i < labels.Length; i++)
                {
                    places.Say(labels[i]);
                    places.Cue(Tick, Spot.At(degrees[i], 5));
                    places.Wait(0.4);
                }

                float[] heard = places.Render(rendering.Value);
                int tickFrames = (int)((Auditions.TickSpec.Milliseconds + 3) * SoundScene.Rate / 1000);
                foreach (string label in labels)
                {
                    int from = places.Segment(label).From;
                    text.AppendLine($"  {rendering.Key}, the tick: {label} {DescribeEars(heard, from, from + tickFrames)}");
                }
            }

            text.AppendLine();
            text.AppendLine("Measured on the scenes as rendered, without the spoken labels.");
            foreach (KeyValuePair<string, RenderLayout> rendering in Renderings)
            {
                text.AppendLine();
                text.AppendLine(rendering.Key);

                // What tells an ear left from right, for each of the eight directions:
                // how much louder and how much earlier the sound is in the nearer ear.
                Audition eight = Named("02");
                float[] around = Render(eight, rendering.Value);
                int cueFrames = (int)((CueSounds.Ping.Milliseconds + 3) * SoundScene.Rate / 1000);
                foreach (SceneLabel label in eight.Scene.Labels)
                {
                    int from = eight.Scene.Segment(label.Text).From;
                    text.AppendLine($"  {label.Text} {DescribeEars(around, from, from + cueFrames)}");
                }

                foreach (Audition audition in All)
                {
                    float[] samples = Render(audition, rendering.Value);
                    text.AppendLine($"  {audition.FileName}: loudest sample {samples.Max(sample => Math.Abs(sample)):F3} of full scale");
                }

                Audition both = Named("03");
                float[] rendered = Render(both, rendering.Value);
                foreach (string label in new[] { Auditions.Ahead, Auditions.Behind })
                {
                    (int From, int To) frames = both.Scene.Segment(label);
                    double level = 10 * Math.Log10((Energy(rendered, 0, frames) + Energy(rendered, 1, frames)) / (2.0 * (frames.To - frames.From)));
                    double corner = PingAt(5).DarkenCornerHz;
                    text.AppendLine($"  {label} {ShareAbove(rendered, frames, corner):P0} of the energy above {corner:F0} Hz, level {level:F1} dB");
                }

                foreach (SweepKind kind in Auditions.People)
                {
                    (double quieter, double duller) = BehindAgainstAhead(rendering.Value, kind);
                    text.AppendLine($"  {Auditions.NameOf(kind)} Behind, the {CueSounds.SpokenWord(kind.DefaultCue)} is {quieter:F1} dB quieter and {duller:F1} dB duller than ahead.");
                }
            }

            return text.ToString();
        }

        /// <summary>What tells left from right in a stretch, in words: which ear gets the sound louder, and which earlier.</summary>
        private static string DescribeEars(float[] stereo, int fromFrame, int toFrame)
        {
            string Ear(double towardTheRight) => towardTheRight > 0 ? "right" : "left";

            double louder = EarDifference.LevelDb(stereo, fromFrame, toFrame);
            if (Math.Abs(louder) > 60)
            {
                return $"Only the {Ear(louder)} ear gets the sound.";
            }

            double earlier = EarDifference.LeadMicroseconds(stereo, fromFrame, toFrame, SoundScene.Rate);
            string level = Math.Abs(louder) < 0.05 ? "As loud in both ears" : $"Louder in the {Ear(louder)} ear by {Math.Abs(louder):F1} dB";
            string time = Math.Abs(earlier) < 5 ? "at the same time in both" : $"earlier in the {Ear(earlier)} ear by {Math.Abs(earlier):F0} millionths of a second";
            return level + ", " + time + ".";
        }

        /// <summary>Lays a spoken label into its quiet slot, the same in both ears, and refuses words longer than the slot.</summary>
        private static void LayIn(float[] stereo, float[] words, SceneLabel label)
        {
            const double lead = 0.15, room = 0.2;
            double seconds = words.Length / (double)SoundScene.Rate;
            if (seconds + lead + room > label.SlotSeconds)
            {
                throw new InvalidOperationException(
                    $"The label '{label.Text}' takes {seconds:F2} seconds to say and its slot is {label.SlotSeconds:F2}. Give labels more room in SoundScene.Say.");
            }

            float loudest = words.Length == 0 ? 1f : words.Max(sample => Math.Abs(sample));
            float gain = loudest > 0 ? 0.4f / loudest : 0f;
            int from = (int)Math.Round((label.StartSeconds + lead) * SoundScene.Rate);
            for (int i = 0; i < words.Length; i++)
            {
                stereo[2 * (from + i)] += words[i] * gain;
                stereo[2 * (from + i) + 1] += words[i] * gain;
            }
        }

        private static short[] Mono(float[] stereo, int fromFrame, int frames)
        {
            var mono = new short[frames];
            for (int i = 0; i < frames; i++)
            {
                mono[i] = (short)Math.Round((stereo[2 * (fromFrame + i)] + stereo[2 * (fromFrame + i) + 1]) * 0.5 * short.MaxValue);
            }

            return mono;
        }
    }
}
