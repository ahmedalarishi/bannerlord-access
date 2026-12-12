using System;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// One code for each thing a sound tells about a place: the direction goes to the
    /// device, behind is a darker version, above and below are a glide, near and far are
    /// the rate, with the volume and the pitch as its second and third sign. Places are
    /// given from the listener, in meters: to the right, up, and ahead.
    /// </summary>
    public class PlacementTests
    {
        private static readonly CueCoding Coding = new CueCoding();

        private static PlacedCue Place(float right, float up, float ahead) => Placement.Place(right, up, ahead, Coding);

        [Fact]
        public void The_device_gets_the_direction_at_one_meter()
        {
            PlacedCue cue = Place(right: 3f, up: 0f, ahead: 4f);

            Assert.True(cue.IsValid);
            Assert.Equal(0.6f, cue.Sound.Right, 5);
            Assert.Equal(0f, cue.Sound.Up, 5);
            Assert.Equal(0.8f, cue.Sound.Ahead, 5);
            Assert.Equal(5f, cue.Meters, 4);
        }

        [Fact]
        public void Height_is_part_of_the_direction()
        {
            PlacedCue cue = Place(right: 0f, up: 3f, ahead: 4f);

            Assert.Equal(0.6f, cue.Sound.Up, 5);
            Assert.Equal(0.8f, cue.Sound.Ahead, 5);
        }

        [Theory]
        [InlineData(0f, 5f, 0)]     // ahead
        [InlineData(5f, 5f, 0)]     // ahead and to the right
        [InlineData(5f, 0f, 0)]     // to the right
        [InlineData(-5f, 0f, 0)]    // to the left
        [InlineData(5f, -1f, 1)]    // a little behind the side line
        [InlineData(5f, -5f, 3)]    // behind and to the right
        [InlineData(-5f, -5f, 3)]   // behind and to the left
        [InlineData(0f, -5f, 4)]    // straight behind: the darkest
        public void Only_what_lies_behind_is_darker(float right, float ahead, int darkness)
        {
            Assert.Equal(darkness, Place(right, 0f, ahead).Darkness);
        }

        [Fact]
        public void Behind_is_judged_on_the_ground_plan_so_height_does_not_brighten_it()
        {
            Assert.Equal(4, Place(right: 0f, up: 50f, ahead: -1f).Darkness);
            Assert.Equal(1f, Place(right: 0f, up: 50f, ahead: -1f).Rearness, 4);
        }

        [Fact]
        public void Straight_above_is_not_behind()
        {
            Assert.Equal(0, Place(right: 0f, up: 5f, ahead: 0f).Darkness);
        }

        [Theory]
        [InlineData(5f, 10f, +1)]     // well above: rising
        [InlineData(-5f, 10f, -1)]   // well below: falling
        [InlineData(0.5f, 1f, 0)]     // steep, but only half a meter: a step
        [InlineData(2f, 30f, 0)]      // two meters up, far away: under four degrees
        [InlineData(0f, 10f, 0)]
        [InlineData(5f, 0f, +1)]      // straight above
        [InlineData(-5f, 0f, -1)]    // straight below
        public void Above_rises_below_falls_and_near_level_does_neither(float up, float ahead, int glide)
        {
            Assert.Equal((CueGlide)glide, Place(0f, up, ahead).Glide);
        }

        [Fact]
        public void A_glide_is_the_same_whichever_way_the_place_lies()
        {
            Assert.Equal(CueGlide.Rising, Place(right: -10f, up: 5f, ahead: 0f).Glide);
            Assert.Equal(CueGlide.Rising, Place(right: 0f, up: 5f, ahead: -10f).Glide);
        }

        [Fact]
        public void Nearer_repeats_faster()
        {
            Assert.Equal(Coding.NearPeriodSeconds, Place(0f, 0f, 1f).PeriodSeconds, 5);
            Assert.Equal(Coding.NearPeriodSeconds, Place(0f, 0f, Coding.NearMeters).PeriodSeconds, 5);
            Assert.Equal(Coding.FarPeriodSeconds, Place(0f, 0f, Coding.FarMeters).PeriodSeconds, 5);
            Assert.Equal(Coding.FarPeriodSeconds, Place(0f, 0f, 600f).PeriodSeconds, 5);

            float before = Coding.NearPeriodSeconds;
            for (float meters = Coding.NearMeters * 1.2f; meters < Coding.FarMeters; meters *= 1.2f)
            {
                float period = Place(0f, 0f, meters).PeriodSeconds;
                Assert.True(period > before, $"at {meters} meters");
                before = period;
            }
        }

        [Fact]
        public void Each_doubling_of_the_distance_slows_the_repeat_by_the_same_factor()
        {
            float middle = (float)Math.Sqrt(Coding.NearMeters * Coding.FarMeters);

            Assert.Equal(Math.Sqrt(Coding.NearPeriodSeconds * Coding.FarPeriodSeconds), Place(0f, 0f, middle).PeriodSeconds, 4);
            Assert.Equal(
                Place(0f, 0f, 8f).PeriodSeconds / Place(0f, 0f, 4f).PeriodSeconds,
                Place(0f, 0f, 32f).PeriodSeconds / Place(0f, 0f, 16f).PeriodSeconds,
                4);
        }

        [Fact]
        public void The_rate_follows_the_distance_not_the_direction()
        {
            Assert.Equal(Place(0f, 0f, 20f).PeriodSeconds, Place(12f, 0f, -16f).PeriodSeconds, 5);
            Assert.Equal(Place(0f, 0f, 20f).PeriodSeconds, Place(0f, 16f, 12f).PeriodSeconds, 5);
        }

        [Theory]
        [InlineData(0.5f)]
        [InlineData(2f)]
        [InlineData(7f)]
        [InlineData(33f)]
        [InlineData(60f)]
        [InlineData(200f)]
        public void The_rate_at_a_distance_is_the_rate_of_a_cue_placed_that_far_away(float meters)
        {
            // Asked by itself by whoever has a distance and no place yet (pulses, round 144).
            Assert.Equal(Place(0f, 0f, meters).PeriodSeconds, Placement.PeriodAt(meters, Coding));
        }

        [Fact]
        public void Volume_follows_the_distance_as_the_second_sign_and_never_falls_to_nothing()
        {
            float middle = (float)Math.Sqrt(Coding.NearMeters * Coding.FarMeters);

            Assert.Equal(1f, Place(0f, 0f, 1f).Sound.Gain, 5);
            Assert.Equal(1f, Place(0f, 0f, Coding.NearMeters).Sound.Gain, 5);
            Assert.Equal(Math.Sqrt(Coding.FarGain), Place(0f, 0f, middle).Sound.Gain, 4);
            Assert.Equal(Coding.FarGain, Place(0f, 0f, Coding.FarMeters).Sound.Gain, 5);
            Assert.Equal(Coding.FarGain, Place(0f, 0f, 5000f).Sound.Gain, 5);
        }

        [Fact]
        public void Pitch_follows_the_distance_as_the_third_sign_and_nearer_is_higher()
        {
            float middle = (float)Math.Sqrt(Coding.NearMeters * Coding.FarMeters);
            int last = Coding.PitchSteps - 1;

            Assert.True(last >= 1);
            Assert.Equal(0, Place(0f, 0f, 1f).Lowering);
            Assert.Equal(0, Place(0f, 0f, Coding.NearMeters).Lowering);
            Assert.Equal(last, Place(0f, 0f, Coding.FarMeters).Lowering);
            Assert.Equal(last, Place(0f, 0f, 5000f).Lowering);

            // Half of the way by doublings is half of the way down.
            Assert.InRange(Place(0f, 0f, middle).Lowering, last / 2, (last + 1) / 2);
        }

        [Fact]
        public void The_pitch_never_rises_with_the_distance_and_every_doubling_counts_the_same()
        {
            int before = 0;
            for (float meters = 1f; meters <= 100f; meters *= 1.1f)
            {
                int lowering = Place(0f, 0f, meters).Lowering;
                Assert.True(lowering >= before, $"{meters} meters");
                before = lowering;
            }

            // From 3 to 6 meters, 6 to 12, 12 to 24 and 24 to 48: the same drop, give or
            // take the one step that rounding can move.
            int Drop(float from) => Place(0f, 0f, 2 * from).Lowering - Place(0f, 0f, from).Lowering;
            int[] drops = { Drop(3f), Drop(6f), Drop(12f), Drop(24f) };

            Assert.True(drops.Max() - drops.Min() <= 1, string.Join(", ", drops));
            Assert.True(drops.Min() >= 1);
        }

        [Fact]
        public void The_pitch_is_for_the_distance_alone()
        {
            // Twenty meters ahead, behind and to the right, and high above: one pitch.
            Assert.Equal(Place(0f, 0f, 20f).Lowering, Place(12f, 0f, -16f).Lowering);
            Assert.Equal(Place(0f, 0f, 20f).Lowering, Place(0f, 16f, 12f).Lowering);
        }

        [Fact]
        public void The_pitch_steps_follow_the_coding()
        {
            float middle = (float)Math.Sqrt(Coding.NearMeters * Coding.FarMeters);
            var coarse = new CueCoding { PitchSteps = 3 };
            var single = new CueCoding { PitchSteps = 1 };

            Assert.Equal(2, Placement.Place(0f, 0f, 5000f, coarse).Lowering);
            Assert.Equal(1, Placement.Place(0f, 0f, middle, coarse).Lowering);
            Assert.Equal(0, Placement.Place(0f, 0f, 5000f, single).Lowering);
        }

        [Fact]
        public void The_callers_own_volume_scales_what_the_distance_leaves()
        {
            Assert.Equal(0.5f, Placement.Place(0f, 0f, 1f, Coding, gain: 0.5f).Sound.Gain, 5);
            Assert.Equal(0.5f * Coding.FarGain, Placement.Place(0f, 0f, 5000f, Coding, gain: 0.5f).Sound.Gain, 5);
        }

        [Fact]
        public void A_place_on_the_listener_itself_is_said_as_ahead_level_and_near()
        {
            PlacedCue cue = Place(0f, 0f, 0f);

            Assert.True(cue.IsValid);
            Assert.Equal(1f, cue.Sound.Ahead, 5);
            Assert.Equal(0f, cue.Sound.Right, 5);
            Assert.Equal(0, cue.Darkness);
            Assert.Equal(CueGlide.Level, cue.Glide);
            Assert.Equal(0, cue.Lowering);
            Assert.Equal(Coding.NearPeriodSeconds, cue.PeriodSeconds, 5);
        }

        /// <summary>
        /// Round 106, by a listener's ear: with eight steps, sixty and fifty meters were one
        /// pitch, and so were forty and thirty, which left 20 meters misjudged for something
        /// that comes closer quickly. Every ten meters at the far end has a step to itself
        /// now, and so has each of the nearer distances the approach audition names.
        /// </summary>
        [Fact]
        public void Every_ten_meters_at_the_far_end_has_a_step_of_pitch_to_itself()
        {
            int before = int.MaxValue;
            foreach (float meters in new[] { 60f, 50f, 40f, 30f, 20f, 15f, 10f, 6f, 4f, 2f })
            {
                int lowering = Placement.Place(0f, 0f, meters, Coding).Lowering;
                Assert.True(lowering < before, $"{meters} meters has the same step of pitch as the distance before it ({lowering})");
                before = lowering;
            }

            Assert.Equal(0, before);
        }

        [Theory]
        [InlineData(float.NaN, 0f, 1f)]
        [InlineData(0f, float.NaN, 1f)]
        [InlineData(0f, 0f, float.PositiveInfinity)]
        public void A_place_that_is_not_a_number_is_no_place(float right, float up, float ahead)
        {
            Assert.False(Place(right, up, ahead).IsValid);
        }

        [Fact]
        public void The_darkness_steps_follow_the_coding()
        {
            var coarse = new CueCoding { DarknessSteps = 3 };
            var single = new CueCoding { DarknessSteps = 1 };

            Assert.Equal(2, Placement.Place(0f, 0f, -5f, coarse).Darkness);
            Assert.Equal(1, Placement.Place(5f, 0f, -5f, coarse).Darkness);
            Assert.Equal(0, Placement.Place(0f, 0f, -5f, single).Darkness);
        }

        [Fact]
        public void Placing_takes_no_memory()
        {
            long bytes = Allocations.During(() =>
            {
                float sum = 0;
                for (int i = 0; i < 100000; i++)
                {
                    sum += Placement.Place(i % 7 - 3f, i % 5 - 2f, i % 11 - 5f, Coding).PeriodSeconds;
                }

                Assert.True(sum > 0);
            });

            Assert.True(bytes < 1024, $"{bytes} bytes for a hundred thousand placements");
        }
    }
}
