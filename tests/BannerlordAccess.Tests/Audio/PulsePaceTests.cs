using System;
using System.Globalization;
using System.Threading;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The pace of a pulse by what kind of thing it is (round 145, the owner's word after
    /// the first session with pulses): people who are no enemies need no pace that speeds
    /// up as they come near. They keep a calm pace, and only an enemy and a thing go by
    /// how near they are.
    ///
    /// Round 147, by the owner's ear: everybody who keeps it keeps exactly the same. Round
    /// 146 had given each person a pace a little their own, and played the two against
    /// each other.
    /// </summary>
    public class PulsePaceTests
    {
        private const string AThing = "a thing";

        [Theory]
        [InlineData(NavTargetCategories.Friendly)]
        [InlineData(NavTargetCategories.Neutral)]
        public void Whoever_is_no_enemy_keeps_exactly_the_calm_pace_however_near_they_are(string category)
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
        public void The_calm_pace_the_mod_starts_with_is_two_seconds()
        {
            // The owner's word of round 146: about once in two seconds, each by themselves.
            Assert.Equal(2.0, PulsePace.CalmSeconds);
        }

        [Theory]
        [InlineData(1.5)]
        [InlineData(1.0)]
        [InlineData(2.8)]
        public void Another_calm_pace_is_everybodys_and_leaves_an_enemys_as_it_is(double seconds)
        {
            // The options screen's row for the calm pace.
            var pace = new PulsePace(seconds);

            Assert.Equal(seconds, pace.SecondsFor(SweepKind.Neutral, 0.3));
            Assert.Equal(seconds, pace.SecondsFor(SweepKind.Friendly, 0.3));
            Assert.Equal(0.16, pace.SecondsFor(SweepKind.Hostile, 0.16));
        }

        [Fact]
        public void The_calm_pace_the_mod_starts_with_is_slower_than_an_enemy_ever_is()
        {
            // "Not as fast": whoever keeps it never sounds as often as an enemy does, not
            // even as an enemy at the far end of the reach.
            Assert.True(PulsePace.CalmSeconds > new CueCoding().FarPeriodSeconds);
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

        [Theory]
        [InlineData("2", 2.0)]
        [InlineData("1.5", 1.5)]
        [InlineData("1", 1.0)]
        [InlineData(" 1.5 ", 1.5)]
        public void The_calm_pace_of_the_settings_is_read_as_seconds(string setting, double seconds)
        {
            PulsePace pace = PulsePace.FromSetting(setting);

            Assert.True(pace.KeepsOnePace(SweepKind.Neutral));
            Assert.Equal(seconds, pace.SecondsFor(SweepKind.Neutral, 0.3));
            Assert.Equal(0.3, pace.SecondsFor(SweepKind.Hostile, 0.3));
        }

        [Theory]
        [InlineData("de-DE")] // writes a comma in numbers
        [InlineData("fa-IR")]
        public void The_calm_pace_of_the_settings_is_read_the_same_in_every_language_of_the_computer(string culture)
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                // Read by the computer's own rules, "1.5" would be no number there, or
                // fifteen, and the row would leave two seconds without a word.
                Assert.Equal(1.5, PulsePace.FromSetting("1.5").SecondsFor(SweepKind.Neutral, 0.3));
                Assert.Same(PulsePace.Calm, PulsePace.FromSetting("1,5"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("soon")]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("1,5")]
        public void A_setting_that_is_no_length_of_time_leaves_the_mods_own_calm_pace(string? setting)
        {
            // The settings store hands on one of the row's choices only. This is for whatever else may ask.
            Assert.Same(PulsePace.Calm, PulsePace.FromSetting(setting));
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
