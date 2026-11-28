using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The measuring instrument of the combat study (round 102): from looks at the enemies
    /// near the player, one line for each attack with how long its wind-up and its swing
    /// took. How late an attack cue may be depends on these times, and the game's files do
    /// not hold them: the animations' lengths are inside its binary assets.
    /// </summary>
    public class AttackTimingTrackerTests
    {
        private readonly AttackTimingTracker _tracker = new AttackTimingTracker();
        private int _described;

        private string Describe(int attacker)
        {
            _described++;
            return attacker == 7 ? "Looter, One Handed Axe" : "Sea Raider, Two Handed Axe";
        }

        private string? Look(int attacker, AttackPhase phase, float now, string direction = "AttackLeft", float meters = 1.6f)
        {
            return _tracker.Observe(attacker, phase, direction, meters, now, Describe);
        }

        [Fact]
        public void A_wind_up_a_swing_and_a_hit_make_one_line_with_all_three_times()
        {
            Assert.Null(Look(7, AttackPhase.WindUp, 10.00f));
            Assert.Null(Look(7, AttackPhase.WindUp, 10.20f));
            Assert.Null(Look(7, AttackPhase.Swing, 10.31f));

            string? line = _tracker.OnContact(7, "hit on you", 10.50f);

            Assert.Equal("Attack timing: Looter, One Handed Axe, AttackLeft: wind-up 310 ms, swing 190 ms to the hit on you, 500 ms in all, 1.6 m away.", line);
        }

        [Fact]
        public void A_blocked_attack_says_so()
        {
            Look(7, AttackPhase.WindUp, 1.0f);
            Look(7, AttackPhase.Swing, 1.4f);

            Assert.Contains("swing 250 ms to the block", _tracker.OnContact(7, "block", 1.65f));
        }

        [Fact]
        public void A_swing_that_ends_without_touching_the_player_is_reported_after_a_moment()
        {
            Look(7, AttackPhase.WindUp, 5.0f);
            Look(7, AttackPhase.Swing, 5.3f);
            Assert.Null(Look(7, AttackPhase.None, 5.6f));   // the hit may still be reported for this frame
            Assert.Null(Look(7, AttackPhase.None, 5.7f));

            string? line = Look(7, AttackPhase.None, 6.0f);

            Assert.Equal("Attack timing: Looter, One Handed Axe, AttackLeft: wind-up 300 ms, swing ended after 300 ms without reaching you, 1.6 m away.", line);
            Assert.Null(Look(7, AttackPhase.None, 6.1f));
        }

        [Fact]
        public void A_hit_reported_just_after_the_swing_ended_still_belongs_to_it()
        {
            Look(7, AttackPhase.WindUp, 5.0f);
            Look(7, AttackPhase.Swing, 5.3f);
            Look(7, AttackPhase.None, 5.5f);

            string? line = _tracker.OnContact(7, "hit on you", 5.52f);

            Assert.Contains("swing 220 ms to the hit on you", line);
            Assert.Null(Look(7, AttackPhase.None, 6.5f)); // and no second line for the same attack
        }

        [Fact]
        public void A_wind_up_that_is_given_up_is_its_own_line()
        {
            Look(7, AttackPhase.WindUp, 2.0f);

            string? line = Look(7, AttackPhase.None, 2.45f);

            Assert.Equal("Attack timing: Looter, One Handed Axe, AttackLeft: wind-up given up after 450 ms, 1.6 m away.", line);
        }

        [Fact]
        public void A_swing_whose_wind_up_was_never_seen_says_so()
        {
            Look(7, AttackPhase.Swing, 3.0f);

            Assert.Equal("Attack timing: Looter, One Handed Axe, AttackLeft: wind-up not seen, swing 150 ms to the hit on you, 1.6 m away.", _tracker.OnContact(7, "hit on you", 3.15f));
        }

        [Fact]
        public void The_direction_and_the_distance_are_the_ones_at_the_start_of_the_swing()
        {
            Look(7, AttackPhase.WindUp, 1.0f, direction: "AttackLeft", meters: 3.0f);
            Look(7, AttackPhase.WindUp, 1.2f, direction: "AttackUp", meters: 2.4f);   // a feint: the direction changed
            Look(7, AttackPhase.Swing, 1.4f, direction: "AttackUp", meters: 1.9f);
            Look(7, AttackPhase.Swing, 1.5f, direction: "AttackUp", meters: 1.2f);

            string? line = _tracker.OnContact(7, "hit on you", 1.6f);

            Assert.Contains("AttackUp: wind-up 400 ms", line);
            Assert.EndsWith("1.9 m away.", line);
        }

        [Fact]
        public void Two_attackers_are_timed_apart()
        {
            Look(7, AttackPhase.WindUp, 1.0f);
            Look(8, AttackPhase.WindUp, 1.1f);
            Look(7, AttackPhase.Swing, 1.3f);
            Look(8, AttackPhase.Swing, 1.6f);

            Assert.Contains("Sea Raider, Two Handed Axe, AttackLeft: wind-up 500 ms, swing 300 ms", _tracker.OnContact(8, "hit on you", 1.9f));
            Assert.Contains("Looter, One Handed Axe, AttackLeft: wind-up 300 ms, swing 200 ms", _tracker.OnContact(7, "hit on you", 1.5f));
        }

        [Fact]
        public void An_attacker_is_described_once_for_each_attack_not_at_every_look()
        {
            for (int i = 0; i < 50; i++)
            {
                Look(7, AttackPhase.None, i * 0.016f);
            }

            Assert.Equal(0, _described);

            Look(7, AttackPhase.WindUp, 1.0f);
            Look(7, AttackPhase.WindUp, 1.1f);
            Look(7, AttackPhase.Swing, 1.2f);
            _tracker.OnContact(7, "hit on you", 1.3f);

            Assert.Equal(1, _described);
        }

        [Fact]
        public void A_contact_from_someone_who_was_not_seen_attacking_is_no_line()
        {
            Assert.Null(_tracker.OnContact(99, "hit on you", 1.0f));
        }

        [Fact]
        public void A_second_attack_right_after_the_first_starts_its_own_times()
        {
            Look(7, AttackPhase.WindUp, 1.0f);
            Look(7, AttackPhase.Swing, 1.3f);
            _tracker.OnContact(7, "block", 1.5f);
            Look(7, AttackPhase.WindUp, 1.55f);
            Look(7, AttackPhase.Swing, 1.75f);

            Assert.Contains("wind-up 200 ms, swing 150 ms to the hit on you, 350 ms in all", _tracker.OnContact(7, "hit on you", 1.9f));
        }

        [Fact]
        public void A_swing_followed_at_once_by_a_new_wind_up_reports_the_first_as_ended()
        {
            Look(7, AttackPhase.WindUp, 1.0f);
            Look(7, AttackPhase.Swing, 1.3f);

            string? line = Look(7, AttackPhase.WindUp, 1.6f);

            Assert.Contains("swing ended after 300 ms without reaching you", line);
            Look(7, AttackPhase.Swing, 1.8f);
            Assert.Contains("wind-up 200 ms", _tracker.OnContact(7, "hit on you", 1.95f));
        }

        [Fact]
        public void The_rest_of_a_swing_after_its_blow_landed_is_not_a_second_attack()
        {
            // The first fight with the log on (round 103): every blow that landed was
            // followed by a line "wind-up not seen, swing ended ... without reaching you".
            // The weapon carries on through after the blow; that is the same swing.
            Look(7, AttackPhase.WindUp, 10.0f);
            Look(7, AttackPhase.Swing, 10.3f);
            Assert.NotNull(_tracker.OnContact(7, "hit on you", 10.5f));

            Assert.Null(Look(7, AttackPhase.Swing, 10.52f));
            Assert.Null(Look(7, AttackPhase.Swing, 10.7f));
            Assert.Null(Look(7, AttackPhase.None, 10.8f));
            Assert.Null(Look(7, AttackPhase.None, 11.5f));
            Assert.Null(_tracker.OnContact(7, "hit on you", 11.6f));
        }

        [Fact]
        public void After_a_blow_and_its_follow_through_the_next_attack_is_timed_as_usual()
        {
            Look(7, AttackPhase.WindUp, 10.0f);
            Look(7, AttackPhase.Swing, 10.3f);
            _tracker.OnContact(7, "block", 10.5f);
            Look(7, AttackPhase.Swing, 10.6f);
            Look(7, AttackPhase.None, 10.7f);

            Look(7, AttackPhase.WindUp, 11.0f);
            Look(7, AttackPhase.Swing, 11.4f);

            Assert.Contains("wind-up 400 ms, swing 200 ms to the hit on you, 600 ms in all", _tracker.OnContact(7, "hit on you", 11.6f));
        }

        [Fact]
        public void A_second_blow_of_the_same_swing_is_no_line()
        {
            // One swing can be reported twice by the game (a shield, then the body behind it).
            Look(7, AttackPhase.WindUp, 10.0f);
            Look(7, AttackPhase.Swing, 10.3f);
            Assert.NotNull(_tracker.OnContact(7, "block", 10.5f));

            Look(7, AttackPhase.Swing, 10.52f);
            Assert.Null(_tracker.OnContact(7, "hit on you", 10.53f));
        }

        [Fact]
        public void A_line_carries_the_games_own_measure_of_the_threat_at_the_wind_up_and_at_the_swing()
        {
            var early = new AttackThreat(inFront: 1f, near: 0.4f, facing: 0.75f);
            var late = new AttackThreat(inFront: 1f, near: 0.625f, facing: 0.976f);
            _tracker.Observe(7, AttackPhase.WindUp, "AttackLeft", 2.0f, 10.0f, Describe, early);
            _tracker.Observe(7, AttackPhase.WindUp, "AttackLeft", 1.8f, 10.2f, Describe, new AttackThreat(1f, 0.5f, 0.9f));
            _tracker.Observe(7, AttackPhase.Swing, "AttackLeft", 1.1f, 10.3f, Describe, late);

            string? line = _tracker.OnContact(7, "hit on you", 10.5f);

            Assert.Equal(
                "Attack timing: Looter, One Handed Axe, AttackLeft: wind-up 300 ms, swing 200 ms to the hit on you, 500 ms in all, 1.1 m away, " +
                "threat 0.30 at the wind-up and 0.61 at the swing (in front 1.00, near 0.63, facing 0.98).",
                line);
        }

        [Fact]
        public void A_wind_up_that_is_given_up_carries_the_threat_it_began_with()
        {
            _tracker.Observe(7, AttackPhase.WindUp, "AttackUp", 3.0f, 1.0f, Describe, new AttackThreat(0.5f, 0.286f, 1f));

            string? line = _tracker.Observe(7, AttackPhase.None, string.Empty, 3.0f, 1.2f, Describe, new AttackThreat(0.5f, 0.286f, 1f));

            Assert.EndsWith("3.0 m away, threat 0.14 at the wind-up (in front 0.50, near 0.29, facing 1.00).", line);
        }

        [Fact]
        public void A_swing_into_the_air_carries_the_threat_too()
        {
            _tracker.Observe(7, AttackPhase.WindUp, "AttackUp", 3.0f, 1.0f, Describe, new AttackThreat(0.2f, 0.25f, 0.2f));
            _tracker.Observe(7, AttackPhase.Swing, "AttackUp", 3.0f, 1.4f, Describe, new AttackThreat(0.2f, 0.25f, 0f));
            _tracker.Observe(7, AttackPhase.None, string.Empty, 3.0f, 1.8f, Describe, default);

            string? line = _tracker.Observe(7, AttackPhase.None, string.Empty, 3.0f, 2.2f, Describe, default);

            Assert.EndsWith("without reaching you, 3.0 m away, threat 0.01 at the wind-up and 0.00 at the swing (in front 0.20, near 0.25, facing 0.00).", line);
        }

        [Fact]
        public void A_line_says_whom_the_attacker_was_after()
        {
            // The second fight with the log on (round 104): the game's threat measure was
            // zero for some of the blows that landed, and high for blows that reached
            // nobody. Whom the attacker is after is asked of the game directly.
            _tracker.Observe(7, AttackPhase.WindUp, "AttackLeft", 2.0f, 10.0f, Describe, default, AttackTarget.You);
            _tracker.Observe(7, AttackPhase.Swing, "AttackLeft", 1.1f, 10.3f, Describe, default, AttackTarget.You);

            Assert.EndsWith("500 ms in all, 1.1 m away, target: you.", _tracker.OnContact(7, "hit on you", 10.5f));
        }

        [Fact]
        public void A_target_that_changed_between_the_wind_up_and_the_swing_is_said_both_ways()
        {
            _tracker.Observe(7, AttackPhase.WindUp, "AttackLeft", 2.0f, 10.0f, Describe, default, AttackTarget.SomeoneElse);
            _tracker.Observe(7, AttackPhase.Swing, "AttackLeft", 1.1f, 10.3f, Describe, default, AttackTarget.You);

            Assert.EndsWith("1.1 m away, target: someone else at the wind-up, you at the swing.", _tracker.OnContact(7, "hit on you", 10.5f));
        }

        [Fact]
        public void The_target_comes_after_the_threat()
        {
            _tracker.Observe(7, AttackPhase.WindUp, "AttackUp", 3.0f, 1.0f, Describe, new AttackThreat(0.5f, 0.286f, 1f), AttackTarget.Nobody);

            string? line = _tracker.Observe(7, AttackPhase.None, string.Empty, 3.0f, 1.2f, Describe);

            Assert.EndsWith("3.0 m away, threat 0.14 at the wind-up (in front 0.50, near 0.29, facing 1.00), target: nobody.", line);
        }

        [Fact]
        public void A_swing_whose_wind_up_was_not_seen_has_the_swings_target()
        {
            _tracker.Observe(7, AttackPhase.Swing, "AttackUp", 7.0f, 1.0f, Describe, default, AttackTarget.SomeoneElse);

            Assert.EndsWith("7.0 m away, target: someone else.", _tracker.OnContact(7, "hit on you", 1.2f));
        }

        [Fact]
        public void Attackers_who_are_gone_are_forgotten_without_a_line()
        {
            Look(7, AttackPhase.WindUp, 1.0f);
            Look(8, AttackPhase.WindUp, 1.0f);

            _tracker.KeepOnly(new HashSet<int> { 8 });

            Assert.Null(_tracker.OnContact(7, "hit on you", 1.2f));
            Look(8, AttackPhase.Swing, 1.3f);
            Assert.NotNull(_tracker.OnContact(8, "hit on you", 1.5f));
        }
    }
}
