using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The audition scenes held to what they are written for, with nothing rendered: that what
    /// follows the voice's words is what they say, what the real systems play in them, from
    /// where and when, and that every answer that a scene speaks is the right one. All of it is
    /// read off the scene itself: a listener would take a mirrored scene for a mirrored code.
    ///
    /// How a code sounds as it leaves the library is held by <see cref="RenderedCodesTests"/>,
    /// on a few short sounds. Whether a scene is fit to be heard is held where its file is
    /// written, by <see cref="AuditionFiles"/>.
    /// </summary>
    public class AuditionTests
    {
        private static readonly CueCoding Coding = SharedCues.Bank.Coding;
        private static readonly IReadOnlyList<Audition> All = Auditions.All(SharedCues.Bank);
        private static readonly IReadOnlyList<Comparison> Compared = Auditions.Comparisons(SharedCues.Bank);

        private static Audition Named(string start) => All.Single(audition => audition.FileName.StartsWith(start, StringComparison.Ordinal));

        /// <summary>
        /// What a scene plays after these words of the voice, and what the mod says meanwhile,
        /// each with its time from the end of the words: up to the voice's next words, or to the
        /// scene's end.
        /// </summary>
        private static StageResult After(SoundScene scene, string words)
        {
            SceneLabel said = scene.Labels.First(label => label.Text == words);
            double from = said.StartSeconds + said.SlotSeconds;
            double to = scene.Labels.Where(label => !label.IsALine && label.StartSeconds >= from - 1e-9)
                .Select(label => label.StartSeconds).DefaultIfEmpty(scene.Seconds).First();
            bool Within(double seconds) => seconds >= from - 1e-9 && seconds < to - 1e-9;
            double Into(double seconds) => Math.Round(seconds - from, 9);

            var stretch = new StageResult { Seconds = to - from };
            stretch.Sounds.AddRange(scene.Sounds.Where(sound => Within(sound.Seconds))
                .Select(sound => new PlayedSound(Into(sound.Seconds), sound.Cue, sound.Samples, sound.Where)));
            stretch.Lines.AddRange(scene.Labels.Where(label => label.IsALine && Within(label.StartSeconds))
                .Select(label => new KeyValuePair<double, string>(Into(label.StartSeconds), label.Text)));
            return stretch;
        }

        private static StageResult After(string scene, string words) => After(Named(scene).Scene, words);

        /// <summary>The voice's next words after these: where a scene tests its listener, the answer.</summary>
        private static string WordsAfter(string scene, string words) =>
            Named(scene).Scene.Labels.SkipWhile(label => label.Text != words).Skip(1).First(label => !label.IsALine).Text;

        /// <summary>Where a sound was played from: degrees clockwise from straight ahead.</summary>
        private static double DegreesOf(PlayedSound sound) => Math.Atan2(sound.Where.Right, sound.Where.Ahead) * 180 / Math.PI;

        /// <summary>How far away a sound says that it is, by the code of the volume: from the coding's near end to its far end.</summary>
        private static double MetersOf(PlayedSound sound) =>
            Coding.NearMeters * Math.Pow(Coding.FarMeters / Coding.NearMeters, Math.Log(sound.Where.Gain) / Math.Log(Coding.FarGain));

        /// <summary>The direction that a sound was played from, in the words that the voice has for it.</summary>
        private static string DirectionOf(PlayedSound sound)
        {
            double degrees = DegreesOf(sound), off = Math.Abs(degrees);
            string side = degrees < 0 ? "left" : "right", half = off < 90 ? "ahead" : "behind";
            return off < 20 || off > 160 ? half : off > 55 && off < 110 ? side : half + " and to the " + side;
        }

        private static string NearOrFar(PlayedSound sound) => MetersOf(sound) < 10 ? "near" : "far";

        /// <summary>These words as the voice says them: with a capital letter, a comma between two of them, and a full stop.</summary>
        private static string Spoken(IEnumerable<string> words)
        {
            string all = string.Join(", ", words);
            return char.ToUpperInvariant(all[0]) + all.Substring(1) + ".";
        }

        private static string Spoken(params string[] words) => Spoken((IEnumerable<string>)words);

        /// <summary>When the last of these sounds is over, in seconds into the stretch: the one that ends last, not the one that began last.</summary>
        private static double EndOfTheLast(IEnumerable<PlayedSound> sounds)
        {
            return sounds.Max(sound => sound.Seconds + (double)sound.Samples.Length / CueSynth.SampleRate);
        }

        /// <summary>
        /// Each of these sounds is over, and a moment of quiet has followed, before the next
        /// one begins: so an ear can take them as so many.
        /// </summary>
        private static void AssertEachStandsByItself(IReadOnlyList<PlayedSound> sounds)
        {
            const double quiet = 0.02; // longer than the ear data rings on
            for (int i = 1; i < sounds.Count; i++)
            {
                double after = sounds[i].Seconds - EndOfTheLast(sounds.Take(i));
                Assert.True(after >= quiet, $"sound {i + 1} begins {after:F3} seconds after the one before it is over");
            }
        }

        [Fact]
        public void Every_distance_that_the_voice_says_has_a_pitch_a_volume_and_a_pace_of_its_own()
        {
            // Round 105, a listener's ask: to judge the pitch that says the distance, the
            // file has to say the meters with each ping. Round 106: every ten meters from
            // sixty down to twenty, then the nearer ones.
            Assert.Equal(
                "Sixty. 60, Fifty. 50, Forty. 40, Thirty. 30, Twenty. 20, Fifteen. 15, Ten. 10, Six. 6, Four. 4, Two. 2",
                string.Join(", ", Auditions.SpokenDistances.Select(spoken => $"{spoken.Key} {spoken.Value}")));

            // Nearer than the number before: higher, louder, and the pings closer together.
            List<PlacedCue> pings = Auditions.SpokenDistances.Select(spoken => Placement.Place(0f, 0f, (float)spoken.Value, Coding)).ToList();
            for (int i = 1; i < pings.Count; i++)
            {
                string spoken = Auditions.SpokenDistances[i].Key;
                Assert.True(pings[i].Lowering < pings[i - 1].Lowering, $"{spoken} is no higher than the number before");
                Assert.True(pings[i].Sound.Gain > pings[i - 1].Sound.Gain, $"{spoken} is no louder than the number before");
                Assert.True(pings[i].PeriodSeconds < pings[i - 1].PeriodSeconds - 0.01, $"{spoken} is no faster than the number before");
            }
        }

        [Fact]
        public void While_the_voice_speaks_nothing_else_sounds()
        {
            foreach (Audition audition in All)
            {
                foreach (SceneLabel label in audition.Scene.Labels.Where(label => !label.IsALine))
                {
                    Assert.DoesNotContain(
                        audition.Scene.Sounds,
                        sound => sound.Seconds < label.StartSeconds + label.SlotSeconds - 1e-9 && EndOfTheLast(new[] { sound }) > label.StartSeconds + 1e-9);
                }
            }
        }

        [Fact]
        public void Where_the_voice_names_a_direction_what_follows_comes_from_there()
        {
            // The scenes with the names of directions, and both ways of the comparison.
            string[] directions = { "ahead", "ahead and to the right", "right", "behind and to the right", "behind", "behind and to the left", "left", "ahead and to the left" };
            var named = new List<string>();
            foreach (SoundScene scene in All.Select(audition => audition.Scene).Concat(Compared.SelectMany(comparison => comparison.Parts.Select(part => part.Value))))
            {
                foreach (string words in scene.Labels.Select(label => label.Text).Where(directions.Select(direction => Spoken(direction)).Contains))
                {
                    List<PlayedSound> sounds = After(scene, words).Sounds;
                    Assert.Equal(3, sounds.Count);
                    Assert.All(sounds, sound => Assert.Equal((CueSounds.PingName, words), (sound.Cue, Spoken(DirectionOf(sound)))));
                    named.Add(words);
                }
            }

            // Two in the first scene, eight in the second, two in the third, and three in each way of the comparison.
            Assert.Equal(2 + 8 + 2 + 3 + 3, named.Count);
            Assert.Equal(directions.Length, named.Distinct().Count());
        }

        [Fact]
        public void Taking_turns_the_places_come_in_the_order_that_the_voice_says()
        {
            List<string> Turns(string scene, string words) => After(scene, words).Sounds.Select(DirectionOf).ToList();
            IEnumerable<string> Times(int times, params string[] turn) => Enumerable.Repeat(turn, times).SelectMany(one => one);

            Assert.Equal(Times(3, "left", "right"), Turns("01", "Left and right, taking turns."));
            Assert.Equal(Times(4, "ahead", "behind"), Turns("03", "Ahead and behind, taking turns."));
            Assert.Equal(
                Times(4, "ping on the left", "knock on the right"),
                After("07", "A ping on the left and a knock on the right, taking turns.").Sounds.Select(sound => $"{CueSounds.SpokenWord(sound.Cue)} on the {DirectionOf(sound)}"));

            // "Each plays around you: ahead, right, behind, left, and again."
            foreach ((string words, string cue) in new[] { (Auditions.PingAround, CueSounds.PingName), (Auditions.TickAround, CueSounds.TickName) })
            {
                Assert.Equal(Times(2, "ahead", "right", "behind", "left"), Turns("12", words));
                Assert.All(After("12", words).Sounds, sound => Assert.Equal(cue, sound.Cue));
            }

            Assert.Equal(
                Times(4, "ping ahead", "tick ahead"),
                After("12", "Ping, then tick, taking turns, ahead of you.").Sounds.Select(sound => $"{CueSounds.SpokenWord(sound.Cue)} {DirectionOf(sound)}"));

            foreach (Comparison comparison in Compared)
            {
                Assert.All(comparison.Parts, part =>
                    Assert.Equal(Times(4, "ahead and to the right", "right"), After(part.Value, Auditions.DiagonalThenSide).Sounds.Select(DirectionOf)));
            }
        }

        [Fact]
        public void Above_is_played_from_above_and_below_from_below_and_all_three_from_equally_far()
        {
            // As far away as each other, so that only the glide tells them apart.
            double Up(PlayedSound sound) => Math.Round(sound.Where.Up * MetersOf(sound), 2);
            foreach ((string words, double up) in new[] { (Auditions.Level, 0.0), (Auditions.Above, 6.0), (Auditions.Below, -6.0) })
            {
                List<PlayedSound> sounds = After("04", words).Sounds;
                Assert.Equal(3, sounds.Count);
                Assert.All(sounds, sound => Assert.Equal((up, 10.0), (Up(sound), Math.Round(MetersOf(sound), 2))));
            }

            Assert.Equal(new[] { 6.0, 0, -6, 6, 0, -6 }, After("04", "Above, level, below, taking turns.").Sounds.Select(Up));
        }

        [Theory]
        [InlineData("05", Auditions.ComingCloser, CueSounds.PingName, 60.0, 2.0)]
        [InlineData("05", Auditions.GoingAway, CueSounds.PingName, 2.0, 60.0)]
        [InlineData("12", Auditions.PingCloser, CueSounds.PingName, 60.0, 2.0)]
        [InlineData("12", Auditions.TickCloser, CueSounds.TickName, 60.0, 2.0)]
        public void What_comes_closer_does_so_from_sixty_meters_to_two_and_what_goes_away_the_other_way(
            string scene, string words, string cue, double fromMeters, double toMeters)
        {
            List<PlayedSound> sounds = After(scene, words).Sounds;
            List<double> meters = sounds.Select(MetersOf).ToList();

            Assert.All(sounds, sound => Assert.Equal((cue, "ahead"), (sound.Cue, DirectionOf(sound))));
            Assert.Equal(fromMeters, meters[0], 2);
            for (int i = 1; i < meters.Count; i++)
            {
                Assert.True((meters[i] - meters[i - 1]) * (toMeters - fromMeters) > 0, $"sound {i + 1}: {meters[i - 1]:F1} meters, then {meters[i]:F1}");
            }

            // The last one begins less than its own pace before the end, where the way is all but done.
            Assert.InRange(meters.Last() / toMeters, 0.55, 1.25);
        }

        [Theory]
        [InlineData(Auditions.TurnRight, "left", "right")]
        [InlineData(Auditions.TurnLeft, "right", "left")]
        public void In_a_turn_the_sound_goes_around_the_other_way(string words, string afterAQuarter, string afterThree)
        {
            List<PlayedSound> sounds = After("06", words).Sounds;
            string At(double quarters) => DirectionOf(sounds.OrderBy(sound => Math.Abs(sound.Seconds - quarters * Auditions.TurnSeconds / 4)).First());

            Assert.Equal(new[] { "ahead", afterAQuarter, "behind", afterThree, "ahead" }, new[] { At(0), At(1), At(2), At(3), At(4) });
            Assert.All(sounds, sound => Assert.Equal(5, MetersOf(sound), 2));
        }

        [Fact]
        public void Two_kinds_at_once_are_the_near_ping_and_the_far_knock_and_the_crowds_ping_goes_from_left_to_right()
        {
            IEnumerable<string> Heard(IEnumerable<PlayedSound> sounds) => sounds.Select(sound => $"{CueSounds.SpokenWord(sound.Cue)}, {NearOrFar(sound)}").Distinct();
            Assert.Equal(
                new[] { "ping, near", "knock, far" },
                Heard(After("07", "Both at once, each at its own pace. The ping is near, the knock is far.").Sounds));

            ILookup<string, PlayedSound> crowd = After(
                "08", "Six knocks around you, near and far. One ping moves from your left to your right, in front of you.").Sounds.ToLookup(sound => sound.Cue);
            Assert.Equal(6, crowd[CueSounds.TockName].Select(sound => Math.Round(DegreesOf(sound))).Distinct().Count());
            Assert.Equal(new[] { "knock, far", "knock, near" }, Heard(crowd[CueSounds.TockName]).OrderBy(heard => heard));
            List<double> way = crowd[CueSounds.PingName].Select(DegreesOf).ToList();
            Assert.Equal(way.OrderBy(degrees => degrees), way);
            Assert.True(way[0] < -55 && way.Last() > 45, $"from {way[0]:F0} degrees to {way.Last():F0}");
        }

        [Fact]
        public void Near_and_far_ahead_and_behind_are_each_where_the_voice_says()
        {
            string[] places = { Auditions.NearAhead, Auditions.FarAhead, Auditions.NearBehind, Auditions.FarBehind };
            string Said(PlayedSound sound) => Spoken(NearOrFar(sound), DirectionOf(sound));

            Assert.All(places, words => Assert.Equal(new[] { words, words, words }, After("10", words).Sounds.Select(Said)));
            Assert.Equal(places.Concat(places), After("10", "All four, taking turns, in the same order.").Sounds.Select(Said));
        }

        [Fact]
        public void After_each_number_the_ping_plays_from_as_many_meters_and_then_once_from_each_in_a_row()
        {
            foreach (KeyValuePair<string, double> spoken in Auditions.SpokenDistances)
            {
                List<PlayedSound> sounds = After("11", spoken.Key).Sounds;
                Assert.True(sounds.Count >= 2, $"{sounds.Count} after \"{spoken.Key}\"");
                Assert.All(sounds, sound => Assert.Equal((CueSounds.PingName, "ahead", spoken.Value), (sound.Cue, DirectionOf(sound), Math.Round(MetersOf(sound), 2))));
            }

            Assert.Equal(
                Auditions.SpokenDistances.Select(spoken => spoken.Value),
                After("11", Auditions.AllEightAgain).Sounds.Select(sound => Math.Round(MetersOf(sound), 2)));
        }

        [Fact]
        public void The_tick_is_the_sound_checks_tick()
        {
            // "Try out the ping from the F11 test" (round 105): the tick is that very sound,
            // sample for sample, before the codes are laid on it.
            Assert.Equal(CueSynth.Tick(), CueSynth.Cue(CueSounds.Tick.With(spec => spec.Peak = 0.5)));
        }

        [Fact]
        public void The_tick_is_the_less_sharp_sound_and_as_loud_as_the_ping()
        {
            short[] tick = SharedCues.Bank.Cue(CueSounds.TickName).Samples(CueGlide.Level, 0), ping = SharedCues.Bank.Cue(CueSounds.PingName).Samples(CueGlide.Level, 0);

            Assert.True(Sharpness.Acum(tick, CueSynth.SampleRate) < 0.85 * Sharpness.Acum(ping, CueSynth.SampleRate));
            Assert.InRange(Loudness.Momentary(tick, CueSynth.SampleRate) - Loudness.Momentary(ping, CueSynth.SampleRate), -0.2, 0.2);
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
        public void The_two_ways_of_the_diagonal_against_the_side_are_the_two_renderings_that_its_key_names()
        {
            // The comparison exists because of one measured difference between the two (round
            // 103), which the tests of the rendered codes hold.
            Comparison comparison = Compared.Single(c => c.FileName.StartsWith("ahead-right", StringComparison.Ordinal));

            Assert.Equal(new[] { RenderLayout.Binaural, RenderLayout.BinauralHeadModel }, comparison.Parts.Select(part => part.Key));
            Assert.Contains("Way one: the sound library's own ear data", comparison.Key);
            Assert.Contains("Way two: the mod's own head model", comparison.Key);
        }

        // ---- the path beacon (round 108; one sound ahead and to the sides since round 109) ----------

        [Fact]
        public void The_beacons_scene_plays_the_tick_wherever_the_path_is_ahead_or_to_a_side_and_the_knock_behind()
        {
            foreach (KeyValuePair<string, double> part in Auditions.BeaconParts)
            {
                double degrees = part.Value;
                string expected = Math.Abs(degrees) > PathBeacon.BehindDegrees ? CueSounds.TockName : CueSounds.TickName;
                List<PlayedSound> sounds = After("13", part.Key).Sounds;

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

            // Once more without the words, in the order that the voice said before.
            Assert.Equal(
                Auditions.BeaconParts.Select(part => part.Value),
                After("13", Auditions.BeaconAgain).Sounds.Select(sound => Math.Round(DegreesOf(sound))).Distinct());

            // The scene has the case the trial is about: off course, and close to on course.
            Assert.Contains(Auditions.BeaconParts, part => Math.Abs(part.Value) > PathBeacon.OnCourseLeaveDegrees && Math.Abs(part.Value) <= 30);
        }

        [Fact]
        public void The_beacons_two_sounds_lie_far_apart_in_pitch()
        {
            // By far more than a distance moves either of them, which is a fifth.
            double tick = CueSounds.Tick.FrequencyHz, tock = CueSounds.Tock.FrequencyHz;

            Assert.True(StereoMeasures.Semitones(tock, tick) > 16, $"the knock at {tock:F0} Hz, the tick at {tick:F0} Hz");
        }

        [Fact]
        public void A_walk_with_the_beacon_is_ticks_ahead_to_the_bend_ticks_on_the_right_ticks_ahead_again_and_then_silence()
        {
            BeaconWalk walk = BeaconWalk.Simulate();
            List<PlayedSound> sounds = After("14", Auditions.BeaconWalkStart).Sounds;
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

            AssertEachStandsByItself(sounds);
        }

        // ---- the sweep (round 111) -----------------------------------------------------------------

        [Fact]
        public void A_sweep_is_one_ping_for_each_thing_a_step_apart_from_left_to_right_and_then_its_line()
        {
            StageResult result = After("15", Auditions.SweepUntold);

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

            AssertEachStandsByItself(result.Sounds);
            KeyValuePair<double, string> line = Assert.Single(result.Lines);
            Assert.Equal("Objects: 5 targets.", line.Value);
            Assert.True(line.Key >= result.Sounds.Last().Seconds + SurroundSweep.LineAfter.TotalSeconds - 1e-6);
        }

        [Fact]
        public void What_is_behind_is_played_after_the_pause()
        {
            StageResult result = After("16", Auditions.SweepTwoAndTwo);

            Assert.Equal(4, result.Sounds.Count);
            Assert.True(result.Sounds[0].Where.Ahead > 0 && result.Sounds[1].Where.Ahead > 0);
            Assert.True(result.Sounds[2].Where.Ahead < 0 && result.Sounds[3].Where.Ahead < 0);
            Assert.True(result.Sounds[2].Where.Right < result.Sounds[3].Where.Right); // left to right again
            Assert.InRange(
                result.Sounds[2].Seconds - result.Sounds[1].Seconds,
                SurroundSweep.BehindPause.TotalSeconds - 1.0 / StageScript.FramesASecond - 1e-6,
                SurroundSweep.BehindPause.TotalSeconds + 1.0 / StageScript.FramesASecond + 1e-6);
            double step = result.Sounds[1].Seconds - result.Sounds[0].Seconds, pause = result.Sounds[2].Seconds - result.Sounds[1].Seconds;
            Assert.True(pause > 2.5 * step, "the pause before what is behind is not heard as one");
            AssertEachStandsByItself(result.Sounds);
            Assert.Equal("Objects: 4 targets, 2 of them behind you.", result.Lines.Single().Value);
        }

        [Fact]
        public void What_the_voice_says_of_a_sweep_is_what_the_sweep_plays()
        {
            string Directions(string scene, string words) =>
                Spoken(After(scene, words).Sounds.Select(DirectionOf)).Replace("behind and to the right", "and one behind you on the right");
            string NearAndFar(string words) => Spoken(After("17", words).Sounds.Select(sound => $"{DirectionOf(sound)} {NearOrFar(sound)}"));
            const string answer = "They were.";

            Assert.Equal(Auditions.SweepThree, "Three things: " + Directions("15", Auditions.SweepThree).ToLowerInvariant());
            Assert.Equal(WordsAfter("15", answer), Directions("15", Auditions.SweepUntold));
            Assert.Equal(WordsAfter("16", answer), Directions("16", Auditions.SweepUntold));
            Assert.Equal(Auditions.SweepNearFar, NearAndFar(Auditions.SweepNearFar));
            Assert.Equal(Auditions.SweepFarNear, NearAndFar(Auditions.SweepFarNear));
            Assert.Equal(WordsAfter("17", answer), Spoken(After("17", Auditions.SweepUntold).Sounds.Select(NearOrFar)));
        }

        [Theory]
        [InlineData("15", Auditions.SweepThree)]
        [InlineData("16", Auditions.SweepTwoAndTwo)]
        [InlineData("18", Auditions.SweepTwelve)]
        public void Where_the_voice_says_the_same_again_it_is(string scene, string words)
        {
            StageResult first = After(scene, words), again = After(scene, "The same again.");

            Assert.NotEmpty(first.Sounds);
            Assert.Equal(first.Sounds.Select(sound => (sound.Seconds, sound.Cue, sound.Where)), again.Sounds.Select(sound => (sound.Seconds, sound.Cue, sound.Where)));
            Assert.Equal(first.Lines, again.Lines);
        }

        [Fact]
        public void A_sweep_of_twelve_is_twelve_sounds_that_can_be_told_apart_in_time()
        {
            List<PlayedSound> sounds = After("18", Auditions.SweepTwelve).Sounds;

            Assert.Equal(12, sounds.Count);
            AssertEachStandsByItself(sounds);
            Assert.InRange(sounds[11].Seconds - sounds[0].Seconds, 2.55, 2.65); // twelve things in two and a half seconds and a bit

            // "Nine around you, then three behind you."
            Assert.Equal(
                Enumerable.Repeat(false, 9).Concat(Enumerable.Repeat(true, 3)),
                sounds.Select(sound => DirectionOf(sound).StartsWith("behind", StringComparison.Ordinal)));
        }

        [Fact]
        public void While_a_sweep_plays_the_beacon_rests_and_it_is_back_the_moment_the_line_is_said()
        {
            StageResult result = After("19", Auditions.SweepWithBeacon);
            double frame = 1.0 / StageScript.FramesASecond;
            double pressed = Auditions.SweepBeaconPressAt;
            double line = result.Lines.Single().Key;
            List<PlayedSound> pings = result.Sounds.Where(sound => sound.Cue == CueSounds.PingName).ToList();
            List<PlayedSound> ticks = result.Sounds.Where(sound => sound.Cue == CueSounds.TickName).ToList();

            // Before the key: the beacon alone.
            Assert.True(ticks.Count(tick => tick.Seconds < pressed) >= 4);
            Assert.All(ticks, tick => Assert.Equal("ahead", DirectionOf(tick)));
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
            AssertEachStandsByItself(result.Sounds);
        }

        [Fact]
        public void With_the_option_on_the_beacon_ticks_right_through_the_sweep()
        {
            StageResult result = After("23", Auditions.BeaconGoesOn);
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

        // ---- the sounds of people (round 121) ------------------------------------------------------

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

        [Fact]
        public void After_the_name_of_a_kind_of_person_comes_that_kinds_sound()
        {
            foreach (SweepKind kind in Auditions.People)
            {
                foreach ((string scene, string[] places) in new[] { ("20", new[] { "ahead", "ahead", "ahead" }), ("21", new[] { "ahead", "ahead", "behind", "behind" }) })
                {
                    List<PlayedSound> sounds = After(scene, Auditions.NameOf(kind)).Sounds;
                    Assert.Equal(places, sounds.Select(DirectionOf));
                    Assert.All(sounds, sound => Assert.Equal(kind.DefaultCue, sound.Cue));
                }
            }

            Assert.Equal(Auditions.People.Select(kind => kind.DefaultCue), After("20", "Again, in the same order.").Sounds.Select(sound => sound.Cue));
        }

        [Fact]
        public void Each_untold_person_plays_alone_after_their_number_and_the_answer_is_theirs()
        {
            foreach ((string scene, IReadOnlyList<Someone> people, Func<Someone, string> answer) in new (string, IReadOnlyList<Someone>, Func<Someone, string>)[]
            {
                ("20", Auditions.PeopleUntold, someone => Auditions.NameOf(someone.Kind)),
                ("21", Auditions.PeopleBehindUntold, Auditions.WhereIs),
            })
            {
                for (int i = 0; i < people.Count; i++)
                {
                    Someone someone = people[i];
                    PlayedSound sound = Assert.Single(After(scene, Auditions.Numbers[i]).Sounds);

                    Assert.Equal((someone.Kind.DefaultCue, someone.Degrees), (sound.Cue, Math.Round(DegreesOf(sound), 1)));
                    Assert.Equal(someone.Meters, MetersOf(sound), 2);
                    Assert.Equal(answer(someone), WordsAfter(scene, Auditions.Numbers[i]));
                }
            }
        }

        [Fact]
        public void In_the_town_square_the_growl_is_where_the_answer_says_and_nowhere_else()
        {
            StageResult quiet = After("22", Auditions.FirstSweep);
            Assert.DoesNotContain(quiet.Sounds, sound => sound.Cue == CueSounds.GrowlName);
            Assert.Equal("1 friendly, 6 neutral, 2 things.", quiet.Lines.Single().Value);
            Assert.Equal("There was no enemy.", WordsAfter("22", Auditions.FirstSweep));

            StageResult right = After("22", Auditions.SecondSweep);
            PlayedSound enemy = right.Sounds.Single(sound => sound.Cue == CueSounds.GrowlName);
            Assert.True(enemy.Where.Ahead > 0.3 && enemy.Where.Right > 0.3, "not ahead and to the right");
            Assert.Equal("1 hostile, 1 friendly, 5 neutral, 2 things.", right.Lines.Single().Value);
            Assert.Equal("The enemy was ahead and to the right.", WordsAfter("22", Auditions.SecondSweep));

            StageResult behind = After("22", Auditions.ThirdSweep);
            enemy = behind.Sounds.Single(sound => sound.Cue == CueSounds.GrowlName);
            Assert.True(enemy.Where.Ahead < -0.3 && enemy.Where.Right < -0.3, "not behind and to the left");
            Assert.Equal("1 hostile, 1 friendly, 5 neutral, 1 thing. 2 of them behind you.", behind.Lines.Single().Value);
            Assert.Equal("The enemy was behind you, on the left.", WordsAfter("22", Auditions.ThirdSweep));
        }

        [Fact]
        public void A_sweep_of_a_town_square_plays_everyone_in_turn_with_their_own_sound_from_where_they_stand()
        {
            foreach ((string sweep, IReadOnlyList<Someone> square) in new[]
            {
                (Auditions.FirstSweep, Auditions.SquareWithoutEnemy), (Auditions.SecondSweep, Auditions.SquareWithEnemyRight), (Auditions.ThirdSweep, Auditions.SquareWithEnemyBehind),
            })
            {
                // The lists are written in the order a sweep plays them: so the sounds are held to them one by one.
                List<PlayedSound> sounds = After("22", sweep).Sounds;

                Assert.Equal(square.Select(someone => someone.Kind.DefaultCue), sounds.Select(sound => sound.Cue));
                Assert.Equal(square.Select(someone => someone.Degrees), sounds.Select(sound => Math.Round(DegreesOf(sound), 1)));
                AssertEachStandsByItself(sounds);
            }
        }

        // ---- pulses (round 144) --------------------------------------------------------------------

        private const double Frame = 1.0 / StageScript.FramesASecond;

        private static List<double> Times(IEnumerable<PlayedSound> sounds) => sounds.Select(sound => Math.Round(sound.Seconds, 9)).ToList();

        private static List<double> Gaps(IEnumerable<PlayedSound> sounds)
        {
            List<double> times = Times(sounds);
            return times.Zip(times.Skip(1), (one, next) => next - one).ToList();
        }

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
        /// enemy the calm pace (round 145), and for an enemy the pace of the distance.
        /// </summary>
        private static double PaceOf(Someone someone)
        {
            return PulsePace.Calm.SecondsFor(someone.Kind, PaceAt(someone.Meters));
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

        /// <summary>
        /// Round 145: a townsman keeps a calm pace wherever he stands. Until then this
        /// scene showed the pace of the distance, slow far away and fast beside the
        /// listener; an enemy still has it, and the tests of pulses hold that. His first
        /// sound comes by his own share of the pace.
        /// </summary>
        [Fact]
        public void A_townsman_who_comes_closer_keeps_the_calm_pace_and_his_sound_gets_louder_and_higher()
        {
            StageResult far = After("24", Auditions.PulseFar), walk = After("24", Auditions.PulseComing), near = After("24", Auditions.PulseNear);

            const double pace = PulsePace.CalmSeconds;

            // A townsman and nobody else: the coo, from ahead and to the right, and never a word.
            // Wherever he stands and while he walks, the calm pace, to a frame.
            foreach ((StageResult part, double seconds) in new[]
            {
                (far, Auditions.PulseStandSeconds), (walk, Auditions.PulseWalkSeconds), (near, Auditions.PulseStandSeconds),
            })
            {
                Assert.Empty(part.Lines);
                Assert.All(part.Sounds, sound => Assert.Equal(CueSounds.CooName, sound.Cue));
                Assert.All(part.Sounds, sound => Assert.InRange(DegreesOf(sound), Auditions.PulseDegrees - 0.5, Auditions.PulseDegrees + 0.5));
                Assert.All(part.Sounds, sound => Assert.Equal("ahead and to the right", DirectionOf(sound)));
                AssertOnTheirOwnBeat(part.Sounds, "townsman", pace, seconds);
                Assert.Equal(1 + (int)((seconds - IdentityShare.Of("townsman") * pace) / pace), part.Sounds.Count);
                Assert.All(Gaps(part.Sounds), gap => Assert.InRange(gap, pace - Frame - 1e-9, pace + Frame + 1e-9));
            }

            // "Thirty meters away." And after his walk: "Now he stands two meters away."
            Assert.All(far.Sounds, sound => Assert.Equal(30, MetersOf(sound), 2));
            Assert.All(near.Sounds, sound => Assert.Equal(2, MetersOf(sound), 2));

            // By the distance he would be four times as fast beside the listener as far away.
            Assert.True(PaceAt(Auditions.PulseFarMeters) > 4 * PaceAt(Auditions.PulseNearMeters));

            // How near he is, is in the sound itself: on the way each one is louder than the
            // one before it, and none is lower. Far out, what he walks from one sound to the
            // next can be less than a step of the pitch; by the end it is many.
            Assert.True(walk.Sounds.Count >= 6, $"{walk.Sounds.Count} sounds on the way");
            for (int i = 1; i < walk.Sounds.Count; i++)
            {
                Assert.True(walk.Sounds[i].Where.Gain > walk.Sounds[i - 1].Where.Gain, $"sound {i} is no louder than the one before it");
                Assert.True(LoweringOf(walk.Sounds[i]) <= LoweringOf(walk.Sounds[i - 1]), $"sound {i} is lower than the one before it");
            }

            Assert.True(LoweringOf(walk.Sounds[0]) - LoweringOf(walk.Sounds.Last()) >= 5, "he is hardly higher at the end of the way");

            // And beside the listener he is far louder and higher than thirty meters away.
            Assert.True(near.Sounds[0].Where.Gain > 2 * far.Sounds[0].Where.Gain);
            Assert.True(LoweringOf(far.Sounds[0]) - LoweringOf(near.Sounds[0]) >= 8);
        }

        [Fact]
        public void Among_four_who_pulse_the_growl_is_where_the_answer_says_and_nowhere_else()
        {
            Assert.Equal(
                new[] { "The enemy was ahead and to the left.", "There was no enemy.", "The enemy was behind you, on the right." },
                Auditions.PulsesOfFour.Select(Auditions.EnemyAnswer));

            for (int i = 0; i < Auditions.PulsesOfFour.Count; i++)
            {
                IReadOnlyList<Someone> group = Auditions.PulsesOfFour[i];
                StageResult played = After("25", Auditions.Numbers[i]);
                Assert.Empty(played.Lines);
                Assert.Equal(4, group.Count);

                // Every one of the four is heard: with the sound of their kind, from where
                // they stand, as often as their pace says. And nobody else is.
                foreach (Someone someone in group)
                {
                    List<PlayedSound> theirs = Of(played.Sounds, someone);
                    int fit = (int)(Auditions.PulsesGroupSeconds / PaceOf(someone));
                    Assert.InRange(theirs.Count, fit - 1, fit + 1);
                    Assert.All(theirs, sound => Assert.Equal(someone.Kind.DefaultCue, sound.Cue));
                }

                Assert.Equal(played.Sounds.Count, group.Sum(someone => Of(played.Sounds, someone).Count));

                // So the growl is the enemy's alone, and where there is no enemy there is no growl.
                Assert.Equal(
                    group.Where(someone => someone.Kind == SweepKind.Hostile).Sum(someone => Of(played.Sounds, someone).Count),
                    played.Sounds.Count(sound => sound.Cue == CueSounds.GrowlName));

                // The answer is said after the group, and it is the one made from the group.
                Assert.Equal(Auditions.EnemyAnswer(group), WordsAfter("25", Auditions.Numbers[i]));
            }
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
            for (int part = 0; part < Auditions.PulsesCrowdSizes.Count; part++)
            {
                List<Someone> people = Auditions.PulsesCrowd.Take(Auditions.PulsesCrowdSizes[part]).ToList();
                StageResult played = After("26", Auditions.PulsesCrowdLabels[part]);
                parts.Add(played);

                // Everyone of the part is heard, and nobody else.
                Assert.All(played.Sounds, sound => Assert.Equal(CueSounds.CooName, sound.Cue));
                Assert.Equal(played.Sounds.Count, people.Sum(someone => Of(played.Sounds, someone).Count));

                // Townspeople keep the calm pace, each on a beat of their own (round 146):
                // everyone's sounds come by their own share of it. Round 145 had laid them
                // into one bar, a half or a quarter of it apart.
                foreach (Someone someone in people)
                {
                    List<PlayedSound> theirs = Of(played.Sounds, someone);
                    Assert.True(theirs.Count >= 4, $"{IdIn(people, someone)} sounded {theirs.Count} times");
                    AssertOnTheirOwnBeat(theirs, IdIn(people, someone), PaceOf(someone), Auditions.PulsesGroupSeconds);
                }
            }

            // Nobody makes room for a newcomer: the first two sound at the same moments
            // with two more around as without them.
            foreach (Someone someone in Auditions.PulsesCrowd.Take(Auditions.PulsesCrowdSizes[0]))
            {
                Assert.Equal(Times(Of(parts[0].Sounds, someone)), Times(Of(parts[1].Sounds, someone)));
            }

            // More people, more sounds.
            Assert.True(parts[0].Sounds.Count < parts[1].Sounds.Count, $"{parts[0].Sounds.Count}, {parts[1].Sounds.Count}");
        }

        [Fact]
        public void Beside_pulses_the_beacon_ticks_as_it_does_alone_and_everyone_pulses_as_without_it()
        {
            double seconds = Auditions.PulsesGroupSeconds + 2;
            StageResult together = After("27", Auditions.PulsesAroundBeacon);
            StageWorld onlyBeacon = Auditions.PulsingWithTheBeacon();
            onlyBeacon.PulsesOn = false;
            StageResult beaconAlone = StageScript.Run(onlyBeacon, SharedCues.Bank, seconds: seconds);
            StageResult pulsesAlone = StageScript.Run(Auditions.Pulsing(Auditions.PulsesBesideTheBeacon), SharedCues.Bank, seconds: seconds);

            // The tick: from straight ahead, at the pace of the path's distance, and not one moved by the pulses.
            List<PlayedSound> ticks = together.Sounds.Where(sound => sound.Cue == CueSounds.TickName).ToList();
            Assert.True(ticks.Count >= (int)(seconds / PaceAt(Auditions.BeaconMeters)) - 1);
            Assert.All(ticks, tick => Assert.InRange(DegreesOf(tick), -0.5, 0.5));
            Assert.Equal(Times(beaconAlone.Sounds), Times(ticks));
            Assert.All(beaconAlone.Sounds, sound => Assert.Equal(CueSounds.TickName, sound.Cue));

            // The people: each with their own sound, and not one moved by the beacon.
            List<PlayedSound> pulses = together.Sounds.Where(sound => sound.Cue != CueSounds.TickName).ToList();
            Assert.Equal(Times(pulsesAlone.Sounds), Times(pulses));
            Assert.Equal(pulsesAlone.Sounds.Select(sound => sound.Cue), pulses.Select(sound => sound.Cue));
            foreach (Someone someone in Auditions.PulsesBesideTheBeacon)
            {
                List<PlayedSound> theirs = Of(pulses, someone);
                Assert.True(theirs.Count >= (int)(seconds / PaceOf(someone)) - 1);
                Assert.All(theirs, sound => Assert.Equal(someone.Kind.DefaultCue, sound.Cue));
            }

            Assert.Empty(together.Lines);
        }

        [Fact]
        public void While_a_sweep_plays_no_pulse_sounds_and_when_its_line_is_said_they_are_back()
        {
            StageResult result = After("28", Auditions.PulsesBeforeSweep);
            double pressed = Auditions.PulsesSweepPressAt;
            double line = result.Lines.Single().Key;
            List<Someone> people = Auditions.PulsesAroundASweep.Where(one => one.Kind.IsPerson).ToList();
            List<PlayedSound> before = result.Sounds.Where(sound => sound.Seconds < pressed - 1e-9).ToList();
            List<PlayedSound> during = result.Sounds.Where(sound => sound.Seconds >= pressed - 1e-9 && sound.Seconds < line - 1e-9).ToList();
            List<PlayedSound> after = result.Sounds.Where(sound => sound.Seconds >= line - 1e-9).ToList();

            // Before the key: the three people pulse. The two things do not: things start switched off.
            Assert.Equal(3, people.Count);
            Assert.DoesNotContain(before, sound => sound.Cue == CueSounds.PingName);
            Assert.All(people, someone => Assert.True(Of(before, someone).Count >= (int)(pressed / PaceOf(someone)) - 1));

            // From the key to the line: the sweep, whole and in its own order, and not one pulse.
            Assert.Equal(Auditions.PulsesAroundASweep.Select(one => one.Kind.DefaultCue), during.Select(sound => sound.Cue));
            Assert.Equal("1 hostile, 1 friendly, 1 neutral, 2 things. 1 of them behind you.", result.Lines.Single().Value);

            // Its first sound waits until the last pulse is over, and a quiet longer (round
            // 145). At the key it lay on top of that pulse, and was one more pulse to the ear.
            double quiet = during[0].Seconds - EndOfTheLast(before);
            Assert.InRange(quiet, SurroundSweep.QuietBefore.TotalSeconds - 1e-9, SurroundSweep.QuietBefore.TotalSeconds + Frame + 1e-9);
            Assert.True(EndOfTheLast(before) > pressed, "a pulse was still sounding at the key: the scene shows what the quiet is for");
            AssertEachStandsByItself(during);

            // That pulse and the sweep's first sound are the same townsman's coo, from the
            // same place: the pair that was one sound to the ear in the owner's session.
            PlayedSound lastPulse = before.OrderBy(sound => sound.Seconds + (double)sound.Samples.Length / CueSynth.SampleRate).Last();
            Assert.Equal(CueSounds.CooName, lastPulse.Cue);
            Assert.Equal(CueSounds.CooName, during[0].Cue);
            Assert.Equal(DegreesOf(lastPulse), DegreesOf(during[0]), 3);

            // The line is said, the stage is free, and they are back: nobody in that very
            // frame, everyone within their pace, and again no thing.
            Assert.DoesNotContain(after, sound => sound.Cue == CueSounds.PingName);
            Assert.True(after[0].Seconds > line + 1e-9);
            foreach (Someone someone in people)
            {
                List<PlayedSound> theirs = Of(after, someone);
                double pace = PaceOf(someone);
                Assert.InRange(theirs[0].Seconds - line, Frame - 1e-9, pace + Pulses.LookEvery.TotalSeconds + Frame);
                Assert.True(theirs.Count >= (int)(Auditions.PulsesAfterSweep / pace) - 1);
            }
        }
    }
}
