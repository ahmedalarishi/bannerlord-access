using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The beat of pulses (round 144, the rest of step 3 of the sound engine): when each
    /// thing that sounds by itself has its next sound. The rules, as round 143 decided them:
    ///  - a new thing starts after a share of its first period that is worked out from
    ///    its identity, the same on every machine, and never in the frame that saw it;
    ///  - two sounds of one kind are never closer than forty milliseconds: the one that
    ///    was due first goes first, the other waits; different kinds are left alone;
    ///  - a beat is kept from when it was due, and a late one moves on by whole periods;
    ///  - a thing that drops out for a moment keeps its beat, one that was gone for
    ///    longer starts afresh, and so does every thing after a stand-still.
    /// And since round 146, by the owner's word: whoever keeps one pace wherever they are
    /// has a beat of their own like everything else. Round 145 had laid them into one
    /// bar, one after the other; that is gone. What is left of the two sorts of pace: a
    /// thing whose pace is of the other sort now starts afresh.
    /// The beat keeps identities and times, and nothing of where a thing is.
    /// </summary>
    public class PulseBeatTests
    {
        private static readonly DateTime Began = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>The share of its period after which each thing starts, for the tests that name one.</summary>
        private readonly Dictionary<string, double> _shares = new Dictionary<string, double>();
        private readonly PulseBeat _beat;
        private readonly List<string> _due = new List<string>();

        public PulseBeatTests()
        {
            _beat = new PulseBeat(id => _shares[id]);
        }

        private static DateTime At(double seconds) => Began.AddTicks((long)Math.Round(seconds * TimeSpan.TicksPerSecond));

        private static PulseThing Thing(string id, SweepKind kind, double period)
        {
            return new PulseThing(id, kind, meters: 10f, periodSeconds: period);
        }

        /// <summary>A look at a time: these things sound from now on, and no others.</summary>
        private void See(double seconds, params PulseThing[] things) => _beat.See(At(seconds), things);

        /// <summary>The things whose beat has come at a time.</summary>
        private string[] Due(double seconds)
        {
            _due.Clear();
            _beat.TakeDue(At(seconds), _due);
            return _due.ToArray();
        }

        /// <summary>One neutral thing, seen at the start: when its first beat comes, and its period.</summary>
        private void SeeOne(string id = "a", double first = 0.1, double period = 1.0)
        {
            _shares[id] = first / period;
            See(0, Thing(id, SweepKind.Neutral, period));
        }

        /// <summary>
        /// A neutral thing "a" sounded at a time, and then every thing was forgotten, as at
        /// a rest. A thing "b" that is seen after it starts at once, so nothing but the rule
        /// of <see cref="PulseBeat.Apart"/> can hold it back.
        /// </summary>
        private void ForgetRightAfterASound(double at)
        {
            _shares["a"] = 0.1;
            _shares["b"] = 0;
            See(at - 0.1, Thing("a", SweepKind.Neutral, 1.0));
            _beat.Sounded("a", At(at), 1.0);
            _beat.Forget();
        }

        // ---- the start -----------------------------------------------------------------------------

        [Fact]
        public void A_new_thing_first_sounds_after_its_own_share_of_its_period()
        {
            _shares["a"] = 0.25;
            _shares["b"] = 0.75;
            See(0, Thing("a", SweepKind.Neutral, 0.8), Thing("b", SweepKind.Hostile, 0.4));

            Assert.Empty(Due(0.199));
            Assert.Equal(new[] { "a" }, Due(0.2)); // a quarter of 0.8 seconds
            _beat.Sounded("a", At(0.2), 0.8);

            Assert.Empty(Due(0.299));
            Assert.Equal(new[] { "b" }, Due(0.3)); // three quarters of 0.4 seconds
        }

        [Fact]
        public void A_new_thing_does_not_sound_in_the_frame_that_saw_it_even_with_a_share_of_nothing()
        {
            SeeOne(first: 0);

            Assert.Empty(Due(0));
            Assert.Equal(new[] { "a" }, Due(1.0 / 60));
        }

        [Fact]
        public void Without_a_share_of_its_own_a_beat_starts_by_the_identity()
        {
            var beat = new PulseBeat();
            beat.See(At(0), new[] { Thing("agent:12", SweepKind.Neutral, 1.0) });
            var due = new List<string>();

            beat.TakeDue(At(0.862), due);
            Assert.Empty(due);

            beat.TakeDue(At(0.864), due);
            Assert.Equal(new[] { "agent:12" }, due);
        }

        // ---- one pace, each by themselves (round 146) ----------------------------------------------

        /// <summary>The calm pace in these tests.</summary>
        private const double CalmPace = 2.0;

        /// <summary>A thing whose pace is the same wherever it is.</summary>
        private static PulseThing Calm(string id, SweepKind? kind = null, double period = CalmPace)
        {
            return new PulseThing(id, kind ?? SweepKind.Neutral, meters: 10f, periodSeconds: period, keepsOnePace: true);
        }

        [Fact]
        public void One_who_keeps_one_pace_starts_after_their_own_share_of_it_like_everything_else()
        {
            _shares["a"] = 0.25;
            See(0, Calm("a"));

            Assert.Empty(Due(0.001)); // until round 146 the first of a pace sounded at once
            Assert.Empty(Due(0.499));
            Assert.Equal(new[] { "a" }, Due(0.5)); // a quarter of two seconds
        }

        [Fact]
        public void Those_who_keep_one_pace_take_no_turns_each_starts_by_their_own_share_and_goes_around_by_itself()
        {
            // Round 145 laid them into one bar: the first at once, the second half a bar
            // on, the third and the fourth in the middles of the halves. The owner's word
            // after hearing it: not one after the other, each by themselves.
            _shares["a"] = 0.30;
            _shares["b"] = 0.35;
            _shares["c"] = 0.80;
            _shares["d"] = 0.10;
            See(0, Calm("a"), Calm("b"), Calm("c"), Calm("d", SweepKind.Friendly));

            (string Id, double At)[] beats =
            {
                ("d", 0.2), ("a", 0.6), ("b", 0.7), ("c", 1.6),
                ("d", 2.2), ("a", 2.6), ("b", 2.7), ("c", 3.6),
            };
            foreach ((string id, double at) in beats)
            {
                Assert.Empty(Due(at - 0.001));
                Assert.Equal(new[] { id }, Due(at));
                _beat.Sounded(id, At(at), CalmPace);
            }
        }

        [Fact]
        public void A_newcomer_starts_by_their_own_share_whoever_is_there_already()
        {
            _shares["a"] = 0.5;
            _shares["b"] = 0.5;
            See(0, Calm("a")); // due one second in
            See(0.25, Calm("a"), Calm("b"));

            Assert.Equal(new[] { "a" }, Due(1.0));
            _beat.Sounded("a", At(1.0), CalmPace);

            // Half of two seconds after the look that first saw it: a quarter of a second
            // after the other one. In a bar it would have waited for the middle of the gap.
            Assert.Empty(Due(1.249));
            Assert.Equal(new[] { "b" }, Due(1.25));
        }

        [Fact]
        public void Two_who_begin_together_and_keep_different_paces_drift_apart()
        {
            // Each keeps the pace that was read for them. The pace of a person is a little
            // their own (PulsePace), so two beats that fall together do not stay together.
            _shares["a"] = 0.55; // of 1.8 seconds
            _shares["b"] = 0.45; // of 2.2 seconds: both 0.99 seconds in
            See(0, Calm("a", period: 1.8), Calm("b", period: 2.2));

            Assert.Empty(Due(0.989));
            Assert.Equal(new[] { "a" }, Due(0.99));
            _beat.Sounded("a", At(0.99), 1.8);
            Assert.Empty(Due(1.029)); // one kind: the other waits forty milliseconds
            Assert.Equal(new[] { "b" }, Due(1.03));
            _beat.Sounded("b", At(1.03), 2.2);

            Assert.Equal(new[] { "a" }, Due(2.79));
            _beat.Sounded("a", At(2.79), 1.8);
            Assert.Empty(Due(3.189));
            Assert.Equal(new[] { "b" }, Due(3.19)); // from when it was due, not from when it sounded: 0.4 seconds apart now
            _beat.Sounded("b", At(3.19), 2.2);

            Assert.Equal(new[] { "a" }, Due(4.59));
            _beat.Sounded("a", At(4.59), 1.8);
            Assert.Empty(Due(5.389));
            Assert.Equal(new[] { "b" }, Due(5.39)); // and 0.8 seconds
        }

        [Fact]
        public void Two_who_begin_together_and_keep_the_very_same_pace_stay_together()
        {
            // What a pace of each person's own is for. With one pace for all, a pair whose
            // shares are close sounds as a quick double at every round, for as long as both are there.
            _shares["a"] = 0.495;
            _shares["b"] = 0.495;
            See(0, Calm("a"), Calm("b"));

            foreach (double round in new[] { 0.0, 2.0, 4.0, 6.0 })
            {
                Assert.Empty(Due(round + 0.989));
                Assert.Equal(new[] { "a" }, Due(round + 0.99));
                _beat.Sounded("a", At(round + 0.99), CalmPace);
                Assert.Empty(Due(round + 1.029));
                Assert.Equal(new[] { "b" }, Due(round + 1.03));
                _beat.Sounded("b", At(round + 1.03), CalmPace);
            }
        }

        [Fact]
        public void Someone_of_one_pace_who_turns_into_an_enemy_starts_afresh_by_the_distance_and_does_not_wait_for_the_calm_beat()
        {
            // In an arena the fighters are neutral until the player joins a round. Left on
            // the calm beat, the first sound of an enemy two meters off could be two seconds away.
            _shares["fighter"] = 0.5;
            See(0, Calm("fighter"));
            Assert.Equal(new[] { "fighter" }, Due(1.0));
            _beat.Sounded("fighter", At(1.0), CalmPace); // the next calm beat is three seconds in

            See(1.25, Thing("fighter", SweepKind.Hostile, 0.2)); // an enemy now, and near

            Assert.Empty(Due(1.349));
            Assert.Equal(new[] { "fighter" }, Due(1.351)); // half of its fifth of a second after the look
        }

        [Fact]
        public void An_enemy_who_is_none_any_more_starts_afresh_by_their_share_of_the_calm_pace()
        {
            // After a round the fighters are neutral again. Left on the beats they had as
            // enemies, those who stood near would all sound within a fraction of a second
            // and go on from there together.
            _shares["fighter"] = 0.5;
            See(0, Thing("fighter", SweepKind.Hostile, 0.2));
            Assert.Equal(new[] { "fighter" }, Due(0.1));
            _beat.Sounded("fighter", At(0.1), 0.2); // by the distance: 0.3 seconds in again

            See(0.25, Calm("fighter")); // no enemy any more

            Assert.Empty(Due(0.3)); // not on the beat of the distance
            Assert.Empty(Due(1.249));
            Assert.Equal(new[] { "fighter" }, Due(1.25)); // half of two seconds after the look
        }

        [Fact]
        public void One_of_one_pace_who_is_of_another_kind_now_and_still_of_that_pace_keeps_their_beat()
        {
            _shares["b"] = 0.5;
            See(0, Calm("b")); // due one second in

            See(0.25, Calm("b", SweepKind.Friendly)); // a townsman who joined the player

            // Started afresh, b would be due a quarter of a second later.
            Assert.Empty(Due(0.999));
            Assert.Equal(new[] { "b" }, Due(1.0));
        }

        [Fact]
        public void One_whose_pace_goes_by_the_distance_and_who_is_of_another_kind_now_keeps_their_beat()
        {
            // With no calm pace set, someone on no side goes by the distance as an enemy does.
            _shares["a"] = 0.1;
            See(0, Thing("a", SweepKind.Neutral, 1.0)); // due a tenth of a second in

            See(0.05, Thing("a", SweepKind.Hostile, 1.0));

            // Started afresh, a would be due a tenth of a second after this look.
            Assert.Empty(Due(0.099));
            Assert.Equal(new[] { "a" }, Due(0.101));
        }

        // ---- one kind, forty milliseconds ----------------------------------------------------------

        [Fact]
        public void Of_one_kind_the_one_that_was_due_first_sounds_and_the_other_waits_forty_milliseconds()
        {
            _shares["a"] = 0.100;
            _shares["b"] = 0.110;
            See(0, Thing("b", SweepKind.Neutral, 1.0), Thing("a", SweepKind.Neutral, 1.0));

            Assert.Equal(new[] { "a" }, Due(0.100));
            _beat.Sounded("a", At(0.100), 1.0);

            Assert.Empty(Due(0.117)); // b is due, and its kind sounded 17 milliseconds ago
            Assert.Empty(Due(0.139));
            Assert.Equal(new[] { "b" }, Due(0.140));
        }

        [Fact]
        public void Two_of_one_kind_that_are_due_in_one_frame_do_not_sound_together()
        {
            _shares["a"] = 0.100;
            _shares["b"] = 0.105;
            See(0, Thing("a", SweepKind.Hostile, 1.0), Thing("b", SweepKind.Hostile, 1.0));

            Assert.Equal(new[] { "a" }, Due(0.120));
            _beat.Sounded("a", At(0.120), 1.0);

            Assert.Empty(Due(0.120));
            Assert.Equal(new[] { "b" }, Due(0.160));
        }

        [Fact]
        public void Two_of_one_kind_that_are_due_at_the_same_instant_go_by_their_identity()
        {
            _shares["b"] = 0.1;
            _shares["a"] = 0.1;
            See(0, Thing("b", SweepKind.Hostile, 1.0), Thing("a", SweepKind.Hostile, 1.0));

            Assert.Equal(new[] { "a" }, Due(0.1));
        }

        [Fact]
        public void Different_kinds_are_left_alone()
        {
            _shares["n"] = 0.105;
            _shares["h"] = 0.100;
            _shares["f"] = 0.110;
            See(0, Thing("n", SweepKind.Neutral, 1.0), Thing("h", SweepKind.Hostile, 1.0), Thing("f", SweepKind.Friendly, 1.0));

            // All three in one frame, in the order they were due.
            Assert.Equal(new[] { "h", "n", "f" }, Due(0.120));
        }

        [Fact]
        public void A_thing_that_changed_its_kind_waits_like_any_other_of_the_new_kind()
        {
            _shares["a"] = 0.100;
            _shares["b"] = 0.105;
            See(0, Thing("a", SweepKind.Neutral, 1.0), Thing("b", SweepKind.Hostile, 1.0));
            Assert.Equal(new[] { "a", "b" }, Due(0.105));

            Assert.True(_beat.TakeTurn("a", SweepKind.Neutral, At(0.105)));
            _beat.Sounded("a", At(0.105), 1.0);

            // The game says that b is neutral now: its new kind has just sounded.
            Assert.False(_beat.TakeTurn("b", SweepKind.Neutral, At(0.105)));
            Assert.Empty(Due(0.120));

            Assert.Equal(new[] { "b" }, Due(0.145));
            Assert.True(_beat.TakeTurn("b", SweepKind.Neutral, At(0.145)));
        }

        [Fact]
        public void A_turn_is_given_to_a_kind_that_has_not_sounded_yet()
        {
            SeeOne();

            Assert.True(_beat.TakeTurn("a", SweepKind.Friendly, At(0.1)));
        }

        // ---- the beat ------------------------------------------------------------------------------

        [Fact]
        public void A_beat_is_kept_from_when_it_was_due_and_not_from_the_frame_that_played_it()
        {
            SeeOne(period: 0.5);

            Assert.Equal(new[] { "a" }, Due(0.110)); // due at 0.100, and the frame came later
            _beat.Sounded("a", At(0.110), 0.5);

            Assert.Empty(Due(0.599));
            Assert.Equal(new[] { "a" }, Due(0.600));
        }

        [Fact]
        public void The_pace_is_the_one_that_was_read_as_the_sound_played()
        {
            SeeOne(period: 1.0);
            Assert.Equal(new[] { "a" }, Due(0.100));

            _beat.Sounded("a", At(0.100), 0.25); // it has come closer since the look

            Assert.Empty(Due(0.349));
            Assert.Equal(new[] { "a" }, Due(0.350));
        }

        [Fact]
        public void A_late_pulse_moves_on_by_whole_periods_and_nothing_is_caught_up()
        {
            SeeOne(period: 0.2);

            // The game hung: the beats of 0.1, 0.3, 0.5 and 0.7 seconds are all behind.
            Assert.Equal(new[] { "a" }, Due(0.75));
            _beat.Sounded("a", At(0.75), 0.2);

            Assert.Empty(Due(0.76));
            Assert.Empty(Due(0.899));
            Assert.Equal(new[] { "a" }, Due(0.9));
        }

        [Fact]
        public void A_pulse_that_is_late_by_exactly_its_period_has_its_next_beat_after_now()
        {
            SeeOne(period: 0.2);

            _beat.Sounded("a", At(0.3), 0.2);

            Assert.Empty(Due(0.3));
            Assert.Equal(new[] { "a" }, Due(0.5));
        }

        [Fact]
        public void A_beat_that_passes_moves_on_and_does_not_count_as_a_sound_of_its_kind()
        {
            _shares["a"] = 0.100;
            _shares["b"] = 0.110;
            See(0, Thing("a", SweepKind.Neutral, 1.0), Thing("b", SweepKind.Neutral, 1.0));
            Assert.Equal(new[] { "a" }, Due(0.100));

            _beat.Passed("a", At(0.100), 1.0); // no voice was free

            Assert.Equal(new[] { "b" }, Due(0.110)); // b does not wait for a sound that was not played
            _beat.Sounded("b", At(0.110), 1.0);
            Assert.Empty(Due(1.099));
            Assert.Equal(new[] { "a" }, Due(1.100));
        }

        // ---- looks ---------------------------------------------------------------------------------

        [Fact]
        public void A_thing_that_is_seen_again_keeps_its_beat()
        {
            SeeOne(period: 0.5);
            _beat.Sounded("a", At(0.1), 0.5);

            See(0.25, Thing("a", SweepKind.Neutral, 0.2));
            See(0.5, Thing("a", SweepKind.Neutral, 0.2));

            Assert.Empty(Due(0.599));
            Assert.Equal(new[] { "a" }, Due(0.6));
        }

        [Fact]
        public void A_look_says_which_kind_a_thing_is_from_now_on()
        {
            _shares["a"] = 0.100;
            _shares["b"] = 0.105;
            See(0, Thing("a", SweepKind.Neutral, 1.0), Thing("b", SweepKind.Hostile, 1.0));

            See(0.05, Thing("a", SweepKind.Neutral, 1.0), Thing("b", SweepKind.Neutral, 1.0));

            Assert.Equal(new[] { "a" }, Due(0.120)); // one kind now: one of them in a frame
        }

        [Fact]
        public void Only_what_the_last_look_chose_sounds()
        {
            _shares["a"] = 0.1;
            _shares["b"] = 0.2;
            See(0, Thing("a", SweepKind.Neutral, 1.0), Thing("b", SweepKind.Hostile, 1.0));
            Assert.True(_beat.Sounds("a"));
            Assert.True(_beat.Sounds("b"));
            Assert.Equal(2, _beat.Count);

            See(0.05, Thing("b", SweepKind.Hostile, 1.0));

            Assert.False(_beat.Sounds("a"));
            Assert.True(_beat.Sounds("b"));
            Assert.False(_beat.Sounds("never seen"));
            Assert.Equal(1, _beat.Count);
            Assert.Equal(new[] { "b" }, Due(0.5));
        }

        [Fact]
        public void A_thing_that_drops_out_for_a_moment_keeps_its_beat()
        {
            SeeOne(period: 0.5);
            _beat.Sounded("a", At(0.1), 0.5); // its beats: 0.6, 1.1, 1.6 and so on

            See(0.3);
            Assert.Empty(Due(0.6)); // it is out: it does not sound

            See(1.0, Thing("a", SweepKind.Neutral, 0.5)); // back after 0.7 seconds

            Assert.Empty(Due(1.0));
            Assert.Empty(Due(1.099));
            Assert.Equal(new[] { "a" }, Due(1.1));
        }

        [Fact]
        public void A_thing_that_was_gone_for_longer_starts_afresh()
        {
            SeeOne(first: 0.1, period: 0.5); // a fifth of its period
            _beat.Sounded("a", At(0.1), 0.5); // its old beats would be 1.6, 2.1

            See(0.3);
            See(1.9, Thing("a", SweepKind.Neutral, 0.5)); // back after 1.6 seconds

            Assert.Empty(Due(1.999));
            Assert.Equal(new[] { "a" }, Due(2.0)); // a fifth of its period after it was seen
        }

        [Fact]
        public void A_thing_that_was_gone_for_exactly_as_long_as_a_beat_is_kept_starts_afresh()
        {
            SeeOne(first: 0.1, period: 0.5); // a fifth of its period
            _beat.Sounded("a", At(0.1), 0.5);

            See(0.3);
            See(0.3 + PulseBeat.KeptWhileGone.TotalSeconds, Thing("a", SweepKind.Neutral, 0.5));

            Assert.Empty(Due(1.899));
            Assert.Equal(new[] { "a" }, Due(1.9)); // 1.8 and a fifth of half a second; its old beat would be 2.1
        }

        [Fact]
        public void A_thing_that_is_not_there_when_its_beat_comes_is_out_from_then()
        {
            SeeOne(period: 0.5);
            Assert.Equal(new[] { "a" }, Due(0.1));

            _beat.Left("a", At(0.1));

            Assert.False(_beat.Sounds("a"));
            Assert.Empty(Due(0.2));

            See(0.25, Thing("a", SweepKind.Neutral, 0.5)); // the next look has it again
            Assert.True(_beat.Sounds("a"));
            Assert.Empty(Due(0.25));
            Assert.Equal(new[] { "a" }, Due(0.6)); // on its old beat: 0.1 and one period
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(-1.0)]
        [InlineData(0.001)]
        [InlineData(double.NaN)]
        public void A_pace_shorter_than_one_kind_may_sound_or_one_that_is_no_number_is_the_shortest_there_is(double pace)
        {
            SeeOne(first: 0.1, period: 1.0);

            // A beat that passes moves on by the pace it is given, and leaves no mark
            // for its kind: so what holds the next one back here is the pace alone.
            _beat.Passed("a", At(0.1), pace);

            Assert.Empty(Due(0.139));
            Assert.Equal(new[] { "a" }, Due(0.14));
            Assert.Equal(TimeSpan.FromMilliseconds(40), PulseBeat.Apart);
        }

        [Theory]
        [InlineData(double.PositiveInfinity)]
        [InlineData(1e15)]
        public void A_pace_without_end_is_an_hour(double pace)
        {
            SeeOne(first: 0.1, period: 1.0);

            _beat.Passed("a", At(0.1), pace);

            Assert.Empty(Due(3600.099));
            Assert.Equal(new[] { "a" }, Due(3600.1));
        }

        [Fact]
        public void After_forgetting_every_thing_starts_afresh()
        {
            SeeOne(first: 0.1, period: 0.5); // a fifth of its period
            _beat.Sounded("a", At(0.1), 0.5);

            _beat.Forget();
            Assert.Equal(0, _beat.Count);
            Assert.Empty(Due(0.6));

            See(5.0, Thing("a", SweepKind.Neutral, 0.5));
            Assert.Empty(Due(5.099));
            Assert.Equal(new[] { "a" }, Due(5.1));
        }

        [Fact]
        public void Forgetting_does_not_let_a_kind_sound_again_within_forty_milliseconds()
        {
            ForgetRightAfterASound(at: 0.1);

            // The rest was one frame long, and b comes after it.
            See(0.11, Thing("b", SweepKind.Neutral, 1.0));

            Assert.Empty(Due(0.12)); // its kind sounded 20 milliseconds ago: the ear got that sound, rest or no rest
            Assert.Empty(Due(0.139));
            Assert.Equal(new[] { "b" }, Due(0.14));
        }

        [Fact]
        public void After_forgetting_another_kind_than_the_one_that_sounded_starts_at_once()
        {
            ForgetRightAfterASound(at: 0.1);

            See(0.11, Thing("b", SweepKind.Hostile, 1.0));

            Assert.Equal(new[] { "b" }, Due(0.12));
        }

        [Fact]
        public void A_last_sound_that_lies_ahead_of_the_clock_holds_its_kind_back_no_longer()
        {
            ForgetRightAfterASound(at: 100.1);

            // The computer's clock was set back a minute and a half since.
            See(10, Thing("b", SweepKind.Neutral, 1.0));

            Assert.Equal(new[] { "b" }, Due(10.01));
            Assert.True(_beat.TakeTurn("b", SweepKind.Neutral, At(10.01)));
        }

        [Fact]
        public void What_is_asked_of_a_thing_that_is_not_known_changes_nothing()
        {
            SeeOne();

            _beat.Sounded("nobody", At(0.05), 1.0);
            _beat.Passed("nobody", At(0.05), 1.0);
            _beat.Left("nobody", At(0.05));

            Assert.False(_beat.TakeTurn("nobody", SweepKind.Neutral, At(0.05)));
            Assert.Equal(1, _beat.Count);
            Assert.Equal(new[] { "a" }, Due(0.1));
        }

        // ---- many at once --------------------------------------------------------------------------

        [Fact]
        public void With_six_of_one_kind_as_near_as_can_be_none_sounds_within_forty_milliseconds_and_each_has_its_turn()
        {
            // Six enemies at two meters ask for 37.5 sounds a second between them. The
            // rule caps one kind at 25, and the six share them.
            const double period = 0.16;
            string[] ids = { "a", "b", "c", "d", "e", "f" };
            for (int index = 0; index < ids.Length; index++)
            {
                _shares[ids[index]] = (index + 1) / 6.0;
            }

            See(0, ids.Select(id => Thing(id, SweepKind.Hostile, period)).ToArray());

            var sounded = new List<KeyValuePair<double, string>>();
            for (int frame = 1; frame <= 180; frame++)
            {
                double at = frame / 60.0;
                foreach (string id in Due(at))
                {
                    Assert.True(_beat.TakeTurn(id, SweepKind.Hostile, At(at)));
                    _beat.Sounded(id, At(at), period);
                    sounded.Add(new KeyValuePair<double, string>(at, id));
                }
            }

            for (int index = 1; index < sounded.Count; index++)
            {
                double gap = sounded[index].Key - sounded[index - 1].Key;
                Assert.True(gap >= 0.04 - 1e-9, $"two sounds {gap * 1000:F1} ms apart, {sounded[index].Key:F3} seconds in");
            }

            Assert.InRange(sounded.Count, 50, 75); // 25 a second at the most, over three seconds
            foreach (string id in ids)
            {
                int turns = sounded.Count(sound => sound.Value == id);
                Assert.True(turns >= 8, $"{id} sounded {turns} times in three seconds");
            }
        }
    }
}
