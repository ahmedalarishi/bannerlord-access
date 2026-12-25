using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Which of the things around the listener pulse (round 144): the nearest four within
    /// the reach of the distance code (six until round 145, when the owner's ear said four), each kind that is switched on keeping a place for
    /// its nearest, as a sweep does. A thing on a person's own spot is theirs. What sounds
    /// already holds its place against one that is only a little nearer, so the set does
    /// not flicker at its edge.
    /// </summary>
    public class PulseChoiceTests
    {
        private readonly List<SweepThing> _things = new List<SweepThing>();
        private readonly HashSet<string> _sounding = new HashSet<string>();
        private readonly HashSet<SweepKind> _off = new HashSet<SweepKind>();
        private readonly CueCoding _coding = new CueCoding();

        /// <summary>The pace the choice is made with. The mod's own, unless a test says otherwise.</summary>
        private PulsePace _pace = PulsePace.Calm;

        // The listener: at the origin, on the ground, heading north.
        private readonly ListenerPose _listener = new ListenerPose(0f, 0f, 0f, 0f, 1f);

        /// <summary>A thing so many degrees clockwise from north, so far away.</summary>
        private void Put(string id, double meters, SweepKind? kind = null, double degrees = 0, double up = 0)
        {
            double radians = degrees * Math.PI / 180.0;
            _things.Add(new SweepThing(
                id, kind ?? SweepKind.Neutral, (float)(Math.Sin(radians) * meters), (float)(Math.Cos(radians) * meters), (float)up));
        }

        private List<PulseThing> Chosen()
        {
            return PulseChoice.Make(new PulseScene(_listener, _things), kind => !_off.Contains(kind), _sounding.Contains, _coding, _pace);
        }

        private string[] ChosenIds() => Chosen().Select(thing => thing.Id).ToArray();

        [Fact]
        public void The_nearest_four_pulse_nearest_first()
        {
            foreach (int meters in new[] { 50, 5, 45, 10, 40, 15, 35, 20, 30, 25 })
            {
                Put("at " + meters, meters, degrees: meters * 7);
            }

            // Four since round 145: in the listening file with two, four and six people,
            // four were the most that could still be told apart, each one and where.
            Assert.Equal(new[] { "at 5", "at 10", "at 15", "at 20" }, ChosenIds());
            Assert.Equal(4, PulseChoice.MostThings);
        }

        [Fact]
        public void With_nothing_around_nothing_pulses()
        {
            Assert.Empty(Chosen());
        }

        [Fact]
        public void Nothing_beyond_the_far_end_of_the_distance_code_pulses()
        {
            Put("at the end", 60);
            Put("beyond", 60.5);

            Assert.Equal(new[] { "at the end" }, ChosenIds());

            _coding.FarMeters = 80f;
            Assert.Equal(new[] { "at the end", "beyond" }, ChosenIds());
        }

        [Fact]
        public void Each_kind_keeps_a_place_for_its_nearest()
        {
            for (int index = 0; index < 8; index++)
            {
                Put("townsman " + index, 3 + index);
            }

            Put("enemy", 40, SweepKind.Hostile);
            Put("second enemy", 41, SweepKind.Hostile);
            Put("friend", 50, SweepKind.Friendly);

            // One place each for the nearest enemy and the nearest friend, far as they
            // are; the other two go to whatever is nearest.
            Assert.Equal(
                new[] { "townsman 0", "townsman 1", "enemy", "friend" },
                ChosenIds());
        }

        [Fact]
        public void A_kind_that_is_switched_off_does_not_pulse_and_keeps_no_place()
        {
            for (int index = 0; index < 8; index++)
            {
                Put("townsman " + index, 3 + index);
            }

            Put("enemy", 40, SweepKind.Hostile);
            Put("door", 1, SweepKind.Thing);
            _off.Add(SweepKind.Thing);
            _off.Add(SweepKind.Hostile);

            Assert.Equal(
                new[] { "townsman 0", "townsman 1", "townsman 2", "townsman 3" },
                ChosenIds());
        }

        [Fact]
        public void A_thing_on_a_persons_own_spot_is_theirs()
        {
            Put("townsman", 5);
            Put("the seat they sit on", 5.3, SweepKind.Thing);
            Put("an empty seat", 7, SweepKind.Thing);

            Assert.Equal(new[] { "townsman", "an empty seat" }, ChosenIds());
        }

        [Fact]
        public void A_thing_on_the_spot_of_a_person_whose_kind_is_off_pulses_for_itself()
        {
            Put("townsman", 5);
            Put("the seat they sit on", 5.3, SweepKind.Thing);
            _off.Add(SweepKind.Neutral);

            Assert.Equal(new[] { "the seat they sit on" }, ChosenIds());
        }

        [Fact]
        public void What_sounds_already_keeps_its_place_against_one_that_is_a_little_nearer()
        {
            for (int index = 0; index < 4; index++)
            {
                Put("old " + index, 6 + index);
                _sounding.Add("old " + index);
            }

            // The farthest of the four is at 9 meters, and counts as if at 7.2.
            Put("new", 7.5);
            Assert.DoesNotContain("new", ChosenIds());
            Assert.Contains("old 3", ChosenIds());
        }

        [Fact]
        public void What_sounds_already_gives_its_place_to_one_that_is_nearer_by_more_than_a_fifth()
        {
            for (int index = 0; index < 4; index++)
            {
                Put("old " + index, 6 + index);
                _sounding.Add("old " + index);
            }

            Put("new", 7);

            string[] chosen = ChosenIds();
            Assert.Contains("new", chosen);
            Assert.DoesNotContain("old 3", chosen);
            Assert.Equal(4, chosen.Length);
        }

        [Fact]
        public void What_sounds_already_stays_a_little_beyond_the_reach_and_a_new_thing_does_not_come_in_there()
        {
            Put("old", 70);
            _sounding.Add("old");
            Put("new", 61);

            Assert.Equal(new[] { "old" }, ChosenIds()); // 70 meters count as 56

            _things.Clear();
            Put("old", 76); // counts as 60.8
            Assert.Empty(Chosen());
        }

        [Fact]
        public void The_distance_is_given_as_it_is_also_for_what_holds_its_place()
        {
            Put("old", 20);
            _sounding.Add("old");

            Assert.Equal(20f, Chosen().Single().Meters, 3);
        }

        [Theory]
        [InlineData(1, 0.16)]
        [InlineData(2, 0.16)]
        [InlineData(10.954, 0.4)] // halfway from 2 to 60 meters, each doubling counting the same
        [InlineData(60, 1.0)]
        public void An_enemys_pace_goes_with_the_distance_by_the_code_every_cue_has(double meters, double period)
        {
            Put("one", meters, SweepKind.Hostile);

            PulseThing enemy = Chosen().Single();

            Assert.Equal(period, enemy.PeriodSeconds, 3);
            Assert.False(enemy.KeepsOnePace);
        }

        /// <summary>Round 145: people who are no enemies keep a calm pace, wherever they stand. Round 147: all the very same. Round 149: things too.</summary>
        [Theory]
        [InlineData(1)]
        [InlineData(10.954)]
        [InlineData(60)]
        public void Whoever_and_whatever_is_no_enemy_has_the_calm_pace_at_any_distance_and_is_marked_so(double meters)
        {
            Put("townsman", meters, SweepKind.Neutral, degrees: 20);
            Put("friend", meters, SweepKind.Friendly, degrees: -20);
            Put("door", meters, SweepKind.Thing, degrees: 70);

            List<PulseThing> chosen = Chosen();

            Assert.Equal(3, chosen.Count);
            Assert.All(chosen, one =>
            {
                Assert.Equal(PulsePace.CalmSeconds, one.PeriodSeconds);
                Assert.True(one.KeepsOnePace);
            });
        }

        [Fact]
        public void The_pace_is_the_one_the_choice_is_made_with()
        {
            _pace = PulsePace.ByDistance;
            Put("townsman", 60, SweepKind.Neutral);

            PulseThing townsman = Chosen().Single();

            Assert.Equal(1.0, townsman.PeriodSeconds, 3);
            Assert.False(townsman.KeepsOnePace);
        }

        [Fact]
        public void The_calm_pace_is_the_one_the_choice_is_made_with()
        {
            // The options screen's row for the calm pace.
            _pace = new PulsePace(2.0);
            Put("townsman", 5, SweepKind.Neutral);

            PulseThing townsman = Chosen().Single();

            Assert.Equal(2.0, townsman.PeriodSeconds);
            Assert.True(townsman.KeepsOnePace);
        }

        [Fact]
        public void The_height_counts_in_the_distance()
        {
            Put("upstairs", 30, up: 40); // 50 meters away
            Put("far", 55);

            List<PulseThing> chosen = Chosen();
            Assert.Equal(new[] { "upstairs", "far" }, chosen.Select(thing => thing.Id));
            Assert.Equal(50f, chosen[0].Meters, 3);
        }

        [Fact]
        public void A_place_that_is_no_number_is_no_place()
        {
            _things.Add(new SweepThing("nowhere", SweepKind.Neutral, float.NaN, 3f, 0f));
            _things.Add(new SweepThing("endless", SweepKind.Neutral, float.PositiveInfinity, 3f, 0f));
            Put("somewhere", 5);

            Assert.Equal(new[] { "somewhere" }, ChosenIds());
        }

        [Fact]
        public void Two_things_equally_far_go_by_their_identity()
        {
            foreach (string id in new[] { "g", "c", "a", "f", "b", "e", "d" })
            {
                Put(id, 10, degrees: id[0] * 13);
            }

            Assert.Equal(new[] { "a", "b", "c", "d" }, ChosenIds());
        }

        [Fact]
        public void The_kind_and_the_identity_are_the_things_own()
        {
            Put("enemy", 12, SweepKind.Hostile);

            PulseThing chosen = Chosen().Single();
            Assert.Equal("enemy", chosen.Id);
            Assert.Same(SweepKind.Hostile, chosen.Kind);
        }
    }
}
