using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The pace of a pulse by what kind of thing it is (round 145, the owner's word after
    /// the first session with pulses): people who are no enemies need no pace that speeds
    /// up as they come near. They keep one calm pace, and only an enemy and a thing go by
    /// how near they are.
    /// </summary>
    public class PulsePaceTests
    {
        private const string AThing = "a thing";

        [Theory]
        [InlineData(NavTargetCategories.Friendly)]
        [InlineData(NavTargetCategories.Neutral)]
        public void Someone_who_is_no_enemy_keeps_one_pace_however_near_they_are(string category)
        {
            SweepKind kind = SweepKind.Of(category);

            Assert.True(PulsePace.Calm.KeepsOnePace(kind));
            Assert.Equal(PulsePace.CalmSeconds, PulsePace.Calm.SecondsFor(kind, 0.16));
            Assert.Equal(PulsePace.CalmSeconds, PulsePace.Calm.SecondsFor(kind, 1.0));
        }

        [Theory]
        [InlineData(NavTargetCategories.Hostile)]
        [InlineData(AThing)]
        public void An_enemy_and_a_thing_go_by_how_near_they_are(string category)
        {
            SweepKind kind = SweepKind.Of(category);

            Assert.False(PulsePace.Calm.KeepsOnePace(kind));
            Assert.Equal(0.16, PulsePace.Calm.SecondsFor(kind, 0.16));
            Assert.Equal(1.0, PulsePace.Calm.SecondsFor(kind, 1.0));
        }

        [Fact]
        public void The_calm_pace_is_slower_than_an_enemy_ever_is()
        {
            // "Not as fast": whoever keeps the calm pace never sounds as often as an
            // enemy does, not even as an enemy at the far end of the reach.
            Assert.True(PulsePace.CalmSeconds > new CueCoding().FarPeriodSeconds);
        }

        [Fact]
        public void With_as_many_as_pulse_at_once_a_full_bar_leaves_a_quiet_after_every_sound()
        {
            // They sound one after the other, evenly. Each has its own share of the bar,
            // and even the longest cue is over before half of that share has passed.
            double share = PulsePace.CalmSeconds / PulseChoice.MostThings;
            double longest = CueSounds.All.Max(cue => cue.Value.Milliseconds) / 1000.0;

            Assert.True(share >= 2 * longest, $"a share of {share} seconds for a cue of {longest} seconds");
        }

        [Fact]
        public void With_the_pace_of_round_144_every_kind_goes_by_how_near_it_is()
        {
            foreach (SweepKind kind in SweepKind.All)
            {
                Assert.False(PulsePace.ByDistance.KeepsOnePace(kind));
                Assert.Equal(0.3, PulsePace.ByDistance.SecondsFor(kind, 0.3));
            }
        }

        [Fact]
        public void A_calm_pace_of_another_length_is_that_length()
        {
            var pace = new PulsePace(1.4);

            Assert.Equal(1.4, pace.SecondsFor(SweepKind.Neutral, 0.16));
            Assert.Equal(0.16, pace.SecondsFor(SweepKind.Hostile, 0.16));
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void A_calm_pace_that_is_no_length_of_time_is_refused(double seconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PulsePace(seconds));
        }
    }
}
