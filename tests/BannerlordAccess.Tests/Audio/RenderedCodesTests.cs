using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;
using static BannerlordAccess.Tests.Audio.StereoMeasures;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The mod's own codes as they leave the sound library: on which side a cue lies, how far
    /// away, whether behind, above or below, and which cue it is. Each test renders the few
    /// cues that it looks at, and no whole audition scene: those are many minutes of sound,
    /// and every run would pay for them.
    ///
    /// What the codes are is held as numbers by the tests of <see cref="Placement"/>, of the
    /// cues and of the head model. Here the library has to hand them on, in each rendering
    /// a player can have. The renderings are named by their number (0 plain left and right,
    /// 1 the library's own ear data, 3 the mod's own head model), because the type is not
    /// public. What the sound device does, and what a person perceives, no test here can
    /// prove: the audition files and, after them, the quiz are for that.
    /// </summary>
    public class RenderedCodesTests
    {
        private const string Ping = CueSounds.PingName;

        private static readonly CueCoding Coding = SharedCues.Bank.Coding;

        /// <summary>
        /// These cues one after the other, as one rendering gives them to the two ears, and
        /// the stretch of each: from the moment it is played to the moment the next one is.
        /// The longest cue lasts 0.16 seconds, so each has died away before the next begins.
        /// </summary>
        private static (float[] Heard, (int From, int To)[] Each) Play(int layout, params (string Cue, Spot Where)[] cues)
        {
            const double apart = 0.2;
            var scene = new SoundScene(Coding);
            foreach ((string cue, Spot where) in cues)
            {
                scene.Cue(SharedCues.Bank.Cue(cue), where);
                scene.Wait(apart);
            }

            int each = (int)(apart * SoundScene.Rate);
            return (scene.Render((RenderLayout)layout), Enumerable.Range(0, cues.Length).Select(i => (i * each, (i + 1) * each)).ToArray());
        }

        /// <summary>How much louder a stretch is in the right ear than in the left, in decibels.</summary>
        private static double RightOverLeftDb(float[] heard, (int From, int To) frames) => EarDifference.LevelDb(heard, frames.From, frames.To);

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Left_is_on_the_left_and_right_is_on_the_right(int layout)
        {
            (float[] heard, (int From, int To)[] each) = Play(layout, (Ping, Spot.At(-90, 5)), (Ping, Spot.At(90, 5)));

            Assert.True(Energy(heard, 0, each[0]) > 2 * Energy(heard, 1, each[0]));
            Assert.True(Energy(heard, 1, each[1]) > 2 * Energy(heard, 0, each[1]));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Ahead_and_behind_reach_both_ears_alike_and_behind_is_the_duller(int layout)
        {
            (float[] heard, (int From, int To)[] each) = Play(layout, (Ping, Spot.At(0, 5)), (Ping, Spot.At(180, 5)));

            foreach ((int From, int To) one in each)
            {
                Assert.InRange(Energy(heard, 0, one) / Energy(heard, 1, one), 0.8, 1.25);
            }

            double corner = SharedCues.RecipeAt(Ping, 5).DarkenCornerHz; // it moves with the pitch, and so with the distance
            double ahead = ShareAbove(heard, each[0], corner), behind = ShareAbove(heard, each[1], corner);
            Assert.True(ahead > 2 * behind, $"share above the corner: ahead {ahead:P0}, behind {behind:P0}");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Above_and_below_keep_their_glide_through_the_rendering(int layout)
        {
            // The rendering must not undo the code. Measured in each cue's first and last
            // third: how strong it is at its own pitch, and at the two pitches that a
            // gliding cue passes through there. All three places are ten meters away.
            (float[] heard, (int From, int To)[] each) = Play(layout, (Ping, Spot.At(0, 10)), (Ping, Spot.At(0, 8, up: 6)), (Ping, Spot.At(0, 8, up: -6)));
            double pitch = SharedCues.RecipeAt(Ping, 10).FrequencyHz;
            double low = pitch * Math.Pow(2, -Coding.GlideSemitones / 36.0), high = pitch * Math.Pow(2, Coding.GlideSemitones / 36.0);
            int cue = (int)(CueSounds.Ping.Milliseconds * SoundScene.Rate / 1000), third = cue / 3;

            short[] Start(int which) => BothEars(heard, each[which].From, third);
            short[] End(int which) => BothEars(heard, each[which].From + cue - third, third);
            double At(short[] part, double frequency) => CueShapeTests.PowerAt(part, frequency);

            // Level: it stays at its own pitch from beginning to end.
            foreach (short[] part in new[] { Start(0), End(0) })
            {
                Assert.True(At(part, pitch) > 4 * At(part, low) && At(part, pitch) > 4 * At(part, high));
            }

            // Above: it begins low and ends high.
            Assert.True(At(Start(1), low) > 4 * At(Start(1), high));
            Assert.True(At(End(1), high) > 4 * At(End(1), low));

            // Below: it begins high and ends low.
            Assert.True(At(Start(2), high) > 4 * At(Start(2), low));
            Assert.True(At(End(2), low) > 4 * At(End(2), high));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Far_is_the_lower_and_quieter_sound_and_behind_the_duller_one(int layout)
        {
            // The codes are heard together, so they are measured together: each sign says
            // its own thing and only that. The two distances are the coding's two ends.
            Spot From(double degrees, double meters) => Spot.At(degrees, meters);
            (float[] heard, (int From, int To)[] each) = Play(
                layout,
                (Ping, From(0, Coding.NearMeters)), (Ping, From(0, Coding.FarMeters)),
                (Ping, From(180, Coding.NearMeters)), (Ping, From(180, Coding.FarMeters)));
            CueSpec near = SharedCues.RecipeAt(Ping, Coding.NearMeters), far = SharedCues.RecipeAt(Ping, Coding.FarMeters);
            const int nearAhead = 0, farAhead = 1, nearBehind = 2, farBehind = 3;
            int cue = (int)(CueSounds.Ping.Milliseconds * SoundScene.Rate / 1000);

            // The pitch says the distance and nothing else: behind keeps the pitch of its distance.
            double Pitch(int which) => StrongestHz(BothEars(heard, each[which].From, cue), far.FrequencyHz / 1.1, near.FrequencyHz * 1.1);
            Assert.True(Semitones(far.FrequencyHz, near.FrequencyHz) > 5);
            Assert.InRange(Semitones(near.FrequencyHz, Pitch(nearAhead)), -0.4, 0.4);
            Assert.InRange(Semitones(near.FrequencyHz, Pitch(nearBehind)), -0.4, 0.4);
            Assert.InRange(Semitones(far.FrequencyHz, Pitch(farAhead)), -0.4, 0.4);
            Assert.InRange(Semitones(far.FrequencyHz, Pitch(farBehind)), -0.4, 0.4);

            // The dullness says behind and nothing else: at each distance, behind has less
            // above the cue's corner there than ahead has.
            double Bright(int which, CueSpec recipe) => ShareAbove(heard, each[which], recipe.DarkenCornerHz);
            Assert.True(Bright(nearBehind, near) < 0.6 * Bright(nearAhead, near), $"near: ahead {Bright(nearAhead, near):P0}, behind {Bright(nearBehind, near):P0}");
            Assert.True(Bright(farBehind, far) < 0.6 * Bright(farAhead, far), $"far: ahead {Bright(farAhead, far):P0}, behind {Bright(farBehind, far):P0}");

            // The volume follows the distance, ahead and behind alike.
            double Loud(int which) => Energy(heard, 0, each[which]) + Energy(heard, 1, each[which]);
            Assert.True(Loud(farAhead) < 0.3 * Loud(nearAhead));
            Assert.True(Loud(farBehind) < 0.3 * Loud(nearBehind));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Each_kind_of_person_is_duller_and_quieter_behind_than_ahead(int layout)
        {
            foreach (string cue in new[] { CueSounds.CooName, CueSounds.ChimeName, CueSounds.GrowlName })
            {
                (float[] heard, (int From, int To)[] each) = Play(layout, (cue, Spot.At(0, 5)), (cue, Spot.At(180, 5)));
                CueSpec recipe = SharedCues.RecipeAt(cue, 5);

                double quieter = LevelDb(heard, each[0]) - LevelDb(heard, each[1]);
                double duller = BrightnessDb(heard, each[0].From, recipe) - BrightnessDb(heard, each[1].From, recipe);
                Assert.True(quieter >= 3 && duller >= 3, $"the {cue}: {quieter:F1} dB quieter, {duller:F1} dB duller");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void Each_cue_reaches_the_ears_as_itself_near_and_far(int layout)
        {
            // Of all the cues, as they are made for its place, a sound is closest to its own.
            // Near it comes from ahead and to one side, far from behind on the other.
            foreach (Spot where in new[] { Spot.At(40, 4), Spot.At(-150, 30) })
            {
                List<string> names = CueSounds.All.Select(cue => cue.Key).ToList();
                (float[] heard, (int From, int To)[] each) = Play(layout, names.Select(name => (name, where)).ToArray());
                PlacedCue placed = Placement.Place(where.Right, where.Up, where.Ahead, Coding);
                Dictionary<string, double[]> made = names.ToDictionary(
                    name => name, name => SoundPicture.Of(SharedCues.Bank.Cue(name).Samples(placed.Glide, placed.Darkness, placed.Lowering)));
                for (int i = 0; i < names.Count; i++)
                {
                    double[] picture = SoundPicture.Of(BothEars(heard, each[i].From, each[i].To - each[i].From));
                    string taken = names.OrderBy(name => SoundPicture.Apart(picture, made[name])).First();
                    Assert.True(taken == names[i], $"{placed.Meters:F0} meters away the {names[i]} is closest to the {taken}");
                }
            }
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
        public void The_beacons_sounds_reach_the_ears_from_where_the_words_say(int layout)
        {
            // The real beacon, once for each way of standing to the path, its first sound alone.
            const double each = 0.2;
            var scene = new SoundScene(Coding);
            foreach (KeyValuePair<string, double> part in Auditions.BeaconParts)
            {
                double degrees = part.Value;
                Assert.Single(BeaconScript.Add(scene, each, _ => BeaconScript.Standing(degrees, Auditions.BeaconMeters), SharedCues.Bank));
            }

            float[] heard = scene.Render((RenderLayout)layout);
            double Side(string words)
            {
                int part = Auditions.BeaconParts.ToList().FindIndex(one => one.Key == words);
                return RightOverLeftDb(heard, ((int)(part * each * SoundScene.Rate), (int)((part + 1) * each * SoundScene.Rate)));
            }

            Assert.InRange(Side(Auditions.BeaconOnCourse), -1, 1);
            Assert.InRange(Side(Auditions.BeaconBehind), -1, 1);

            // A little to one side is that side, and less so than far to that side.
            Assert.True(Side(Auditions.BeaconLittleRight) > LittleToOneSideDb, $"a little right: {Side(Auditions.BeaconLittleRight):F1} dB");
            Assert.True(Side(Auditions.BeaconLittleLeft) < -LittleToOneSideDb, $"a little left: {Side(Auditions.BeaconLittleLeft):F1} dB");
            Assert.True(Side(Auditions.BeaconRight) > Side(Auditions.BeaconLittleRight) + 2);
            Assert.True(Side(Auditions.BeaconLeft) < Side(Auditions.BeaconLittleLeft) - 2);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void The_coo_and_the_growl_too_are_louder_on_their_own_side(int layout)
        {
            // The two lowest of the sounds of people. So low a sound as the coo gives the two
            // ears nearly the same through real ears: 3.5 dB measured with the library's ear
            // data, 8.6 dB with the mod's own head model.
            (float[] heard, (int From, int To)[] each) = Play(
                layout,
                (CueSounds.CooName, Spot.At(40, 30)), (CueSounds.CooName, Spot.At(40, 2)),
                (CueSounds.GrowlName, Spot.At(-30, 12)), (CueSounds.GrowlName, Spot.At(140, 7)));
            double[] sides = each.Select(one => RightOverLeftDb(heard, one)).ToArray();

            Assert.True(sides[0] > 2 && sides[1] > 2, $"the coo on the right, far and near: {sides[0]:F1} and {sides[1]:F1} dB");
            Assert.True(sides[2] < -3, $"the growl ahead and to the left: {sides[2]:F1} dB");
            Assert.True(sides[3] > 3, $"the growl behind, on the right: {sides[3]:F1} dB");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void A_sweep_reaches_the_ears_from_left_to_right(int layout)
        {
            // The real sweep of five things, played through the library.
            var scene = new SoundScene(Coding);
            StageResult played = StageScript.Add(scene, Auditions.Standing(Auditions.SweepFiveThings), SharedCues.Bank);
            float[] heard = scene.Render((RenderLayout)layout);
            (int From, int To) whole = (0, heard.Length / 2);

            // As many sounds as the sweep played, each a sound of its own and at its time.
            List<double> onsets = Onsets(heard, whole);
            Assert.Equal(5, onsets.Count);
            for (int i = 0; i < onsets.Count; i++)
            {
                Assert.InRange(onsets[i] - played.Sounds[i].Seconds, -0.006, 0.006);
            }

            // From one side to the other. The last pair is about alike: straight to the side a
            // sound of so few tones is no further to that side than one ahead of the side
            // line (the head's bright spot).
            double[] sides = Sounds(heard, whole).Select(sound => RightOverLeftDb(heard, sound)).ToArray();
            Assert.True(sides[0] < -3 && sides[1] < -3, $"the two on the left: {sides[0]:F1} and {sides[1]:F1} dB");
            Assert.InRange(sides[2], -1, 1);
            Assert.True(sides[3] > 3 && sides[4] > 3, $"the two on the right: {sides[3]:F1} and {sides[4]:F1} dB");
        }

        [Fact]
        public void Through_the_mods_own_head_model_both_signs_of_a_side_grow_from_the_diagonal_to_the_side()
        {
            // Why there is a head model of the mod's own (round 103): from the diagonal to the
            // side it makes the nearer ear louder and earlier together, and the library's
            // ear data makes this cue's level difference smaller there.
            (float[] heard, (int From, int To)[] each) = Play((int)RenderLayout.BinauralHeadModel, (Ping, Spot.At(45, 5)), (Ping, Spot.At(90, 5)));
            double Earlier((int From, int To) one) => EarDifference.LeadMicroseconds(heard, one.From, one.To, SoundScene.Rate);

            Assert.True(RightOverLeftDb(heard, each[1]) > RightOverLeftDb(heard, each[0]) + 2, $"{RightOverLeftDb(heard, each[0]):F1} dB, then {RightOverLeftDb(heard, each[1]):F1} dB");
            Assert.True(Earlier(each[1]) > Earlier(each[0]) + 100, $"{Earlier(each[0]):F0} millionths of a second, then {Earlier(each[1]):F0}");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void A_crowd_that_sounds_at_once_has_a_voice_each_and_stays_below_full_scale(int layout)
        {
            // The crowd of the auditions, which is the loudest thing in them, and all of it at
            // one moment: six knocks near and far, and a ping. That comes to six tenths of
            // full scale. A sound that finds no voice free stops the rendering.
            var scene = new SoundScene(Coding);
            scene.Cue(SharedCues.Bank.Cue(Ping), Spot.At(-60, 6));
            foreach (KeyValuePair<double, double> knock in Auditions.CrowdOfKnocks)
            {
                scene.Cue(SharedCues.Bank.Cue(CueSounds.TockName), Spot.At(knock.Key, knock.Value));
            }

            scene.Wait(0.2);
            float loudest = scene.Render((RenderLayout)layout).Max(sample => Math.Abs(sample));
            Assert.True(loudest > 0.3f && loudest < AuditionFiles.FullScale, $"{loudest:F3} of full scale");
        }

        [Fact]
        public void A_scene_renders_the_same_every_time()
        {
            float[] Heard() => Play((int)RenderLayout.Binaural, (Ping, Spot.At(0, 5)), (CueSounds.GrowlName, Spot.At(45, 5)), (Ping, Spot.At(180, 9))).Heard;

            Assert.True(Heard().SequenceEqual(Heard()));
        }
    }
}
