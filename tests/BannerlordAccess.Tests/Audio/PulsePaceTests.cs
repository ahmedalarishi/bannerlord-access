using System;
using System.Globalization;
using System.Linq;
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
    /// Since round 146 the calm pace of a person is a little their own, worked out from
    /// who they are: each has a beat of their own then, and two beats that fall together
    /// do not stay together.
    /// </summary>
    public class PulsePaceTests
    {
        private const string AThing = "a thing";

        /// <summary>Someone's pace with the mod's own calm pace, wherever they stand.</summary>
        private static double Own(string id, SweepKind? kind = null) => PulsePace.Calm.SecondsFor(kind ?? SweepKind.Neutral, id, 0.3);

        private static string[] AThousandPeople => Enumerable.Range(0, 1000).Select(index => "agent:" + index).ToArray();

        [Theory]
        [InlineData(NavTargetCategories.Friendly)]
        [InlineData(NavTargetCategories.Neutral)]
        public void Someone_who_is_no_enemy_keeps_one_pace_however_near_they_are(string category)
        {
            SweepKind kind = SweepKind.Of(category);

            Assert.True(PulsePace.Calm.KeepsOnePace(kind));
            Assert.Equal(PulsePace.Calm.SecondsFor(kind, "agent:7", 0.16), PulsePace.Calm.SecondsFor(kind, "agent:7", 1.0));
        }

        [Theory]
        [InlineData(NavTargetCategories.Hostile)]
        [InlineData(AThing)]
        public void An_enemy_and_a_thing_go_by_how_near_they_are(string category)
        {
            SweepKind kind = SweepKind.Of(category);

            Assert.False(PulsePace.Calm.KeepsOnePace(kind));
            Assert.Equal(0.16, PulsePace.Calm.SecondsFor(kind, "agent:7", 0.16));
            Assert.Equal(1.0, PulsePace.Calm.SecondsFor(kind, "agent:7", 1.0));
        }

        [Fact]
        public void The_calm_pace_the_mod_starts_with_is_two_seconds_and_a_persons_own_lies_within_a_tenth_of_it()
        {
            // The owner's word of round 146: about once in two seconds, each by themselves.
            Assert.Equal(2.0, PulsePace.CalmSeconds);
            Assert.Equal(0.1, PulsePace.OwnPaceWithin);

            double[] paces = AThousandPeople.Select(id => Own(id)).ToArray();

            Assert.All(paces, pace => Assert.InRange(pace, 1.8, 2.2));

            // And the whole width is used, evenly: each fifth of it by about a fifth of the people.
            int[] fifths = new int[5];
            foreach (double pace in paces)
            {
                fifths[Math.Min(4, (int)((pace - 1.8) / 0.08))]++;
            }

            Assert.All(fifths, count => Assert.InRange(count, 150, 250));
        }

        [Theory]
        [InlineData("agent:0", 2.14115983992815)]
        [InlineData("agent:1", 2.062983271945268)]
        [InlineData("agent:2", 1.9389686215668918)]
        [InlineData("agent:12", 1.8108948012813926)]
        [InlineData("agent:13", 2.1650927075184883)]
        [InlineData("", 1.8376457162201405)]
        public void A_persons_own_pace_is_worked_out_from_who_they_are_the_same_on_every_machine(string id, double seconds)
        {
            // The numbers were worked out apart from the mod's code, in another language.
            Assert.Equal(seconds, Own(id), 12);
        }

        [Fact]
        public void A_person_keeps_their_own_pace_whichever_side_they_are_on()
        {
            // A townsman who joins the player is of another kind then, and still the same person.
            foreach (string id in AThousandPeople.Take(50))
            {
                Assert.Equal(Own(id, SweepKind.Neutral), Own(id, SweepKind.Friendly));
            }
        }

        [Fact]
        public void Two_whose_first_beats_fall_together_do_not_keep_the_same_pace()
        {
            // The start of a beat is a share of the first period, worked out from who the
            // person is (PulseBeat). Were the pace worked out from that same number, two
            // who begin together would keep nearly the same pace, and stay together for
            // minutes: the very thing a pace of one's own is against.
            string[] people = AThousandPeople;
            double[] start = people.Select(id => IdentityShare.Of(id)).ToArray();
            double[] pace = people.Select(id => Own(id)).ToArray();

            int pairs = 0;
            double apart = 0;
            for (int one = 0; one < people.Length; one++)
            {
                for (int two = one + 1; two < people.Length; two++)
                {
                    double distance = Math.Abs(start[one] - start[two]);
                    if (Math.Min(distance, 1 - distance) < 0.02)
                    {
                        pairs++;
                        apart += Math.Abs(pace[one] - pace[two]);
                    }
                }
            }

            // Any two people lie a third of the width apart on average: 0.133 seconds.
            // Counted apart from the mod's code: 0.134 for these pairs. From one number
            // for both it would be 0.008.
            Assert.True(pairs > 10000, $"{pairs} pairs begin together");
            Assert.InRange(apart / pairs, 0.12, 0.15);
        }

        [Theory]
        [InlineData(1.5)]
        [InlineData(1.0)]
        [InlineData(2.8)]
        public void With_another_calm_pace_each_person_is_as_much_quicker_or_slower_than_it_as_before(double seconds)
        {
            // The options screen's row for the calm pace: the same person is the quick one
            // or the slow one at every length.
            var pace = new PulsePace(seconds);

            foreach (string id in AThousandPeople.Take(50))
            {
                Assert.Equal(Own(id) / PulsePace.CalmSeconds, pace.SecondsFor(SweepKind.Neutral, id, 0.3) / seconds, 12);
            }

            Assert.Equal(0.16, pace.SecondsFor(SweepKind.Hostile, "agent:7", 0.16));
        }

        [Fact]
        public void With_no_width_everyone_keeps_exactly_the_calm_pace()
        {
            // The other way of the listening file of round 146.
            var pace = new PulsePace(2.0, ownPaceWithin: 0);

            Assert.All(AThousandPeople.Take(50), id => Assert.Equal(2.0, pace.SecondsFor(SweepKind.Friendly, id, 0.3)));
            Assert.True(pace.KeepsOnePace(SweepKind.Friendly));
        }

        [Fact]
        public void A_wider_width_spreads_the_paces_wider()
        {
            var pace = new PulsePace(2.0, ownPaceWithin: 0.25);
            double[] paces = AThousandPeople.Select(id => pace.SecondsFor(SweepKind.Neutral, id, 0.3)).ToArray();

            Assert.All(paces, seconds => Assert.InRange(seconds, 1.5, 2.5));
            Assert.True(paces.Min() < 1.52 && paces.Max() > 2.48, $"from {paces.Min()} to {paces.Max()}");
        }

        [Fact]
        public void The_calm_pace_the_mod_starts_with_is_slower_than_an_enemy_ever_is()
        {
            // "Not as fast": whoever keeps it never sounds as often as an enemy does, not
            // even the quickest of them against an enemy at the far end of the reach.
            Assert.True(PulsePace.CalmSeconds * (1 - PulsePace.OwnPaceWithin) > new CueCoding().FarPeriodSeconds);
        }

        [Fact]
        public void With_the_pace_of_round_144_every_kind_goes_by_how_near_it_is()
        {
            foreach (SweepKind kind in SweepKind.All)
            {
                Assert.False(PulsePace.ByDistance.KeepsOnePace(kind));
                Assert.Equal(0.3, PulsePace.ByDistance.SecondsFor(kind, "agent:7", 0.3));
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

            // Each person as much quicker or slower than it as with the mod's own.
            Assert.True(pace.KeepsOnePace(SweepKind.Neutral));
            Assert.Equal(Own("agent:7") / PulsePace.CalmSeconds * seconds, pace.SecondsFor(SweepKind.Neutral, "agent:7", 0.3), 12);
            Assert.Equal(0.3, pace.SecondsFor(SweepKind.Hostile, "agent:7", 0.3));
        }

        [Theory]
        [InlineData("de-DE")] // writes a comma in numbers
        [InlineData("fa-IR")]
        public void The_calm_pace_of_the_settings_is_read_the_same_in_every_language_of_the_computer(string culture)
        {
            double expected = Own("agent:7") / PulsePace.CalmSeconds * 1.5;
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                // Read by the computer's own rules, "1.5" would be no number there, or
                // fifteen, and the row would leave two seconds without a word.
                Assert.Equal(expected, PulsePace.FromSetting("1.5").SecondsFor(SweepKind.Neutral, "agent:7", 0.3), 12);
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

        [Theory]
        [InlineData(-0.1)]
        [InlineData(1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void A_width_that_would_leave_someone_without_a_pace_is_refused(double within)
        {
            // At a width of the whole pace the quickest person's sounds would follow each
            // other without end.
            Assert.Throws<ArgumentOutOfRangeException>(() => new PulsePace(2.0, within));
        }
    }
}
