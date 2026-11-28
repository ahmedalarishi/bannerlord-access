using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The game's own measure of who is attacking the player, as numbers (round 103): the
    /// three factors its block assistance multiplies for every attacking enemy (SandBox's
    /// auto-block model, v1.5.7). The player stands at the origin and looks along +y in
    /// these tests; angles are given in degrees.
    /// </summary>
    public class AttackThreatTests
    {
        private static double Radians(double degrees) => degrees * Math.PI / 180.0;

        /// <summary>
        /// An enemy at a distance, at an angle off the player's look, whose own look is
        /// turned by an angle away from the straight line to the player.
        /// </summary>
        private static AttackThreat Measure(double meters, double offThePlayersLook = 0, double enemyLooksAway = 0)
        {
            double bearing = Radians(offThePlayersLook);
            float x = (float)(Math.Sin(bearing) * meters), y = (float)(Math.Cos(bearing) * meters);

            // Straight at the player is the way back along the bearing; turn it by the given angle.
            double enemyLook = bearing + Math.PI + Radians(enemyLooksAway);
            return AttackThreat.Measure(x, y, 0f, 0f, 1f, 0f, (float)Math.Sin(enemyLook), (float)Math.Cos(enemyLook), 0f);
        }

        [Fact]
        public void An_enemy_close_straight_ahead_and_facing_the_player_counts_in_full()
        {
            AttackThreat threat = Measure(meters: 0.5);

            Assert.True(threat.IsKnown);
            Assert.Equal(1f, threat.InFront, 3);
            Assert.Equal(1f, threat.Near, 3);
            Assert.Equal(1f, threat.Facing, 3);
            Assert.Equal(1f, threat.Value, 3);
        }

        [Theory]
        [InlineData(0.25, 1.0)]
        [InlineData(0.5, 1.0)]
        [InlineData(1.5, 0.5)]
        [InlineData(3.5, 0.25)]
        [InlineData(9.5, 0.1)]
        public void Nearer_counts_for_more_and_there_is_no_cut_off(double meters, double expected)
        {
            Assert.Equal(expected, Measure(meters).Near, 3);
        }

        [Theory]
        [InlineData(0, 1.0)]
        [InlineData(60, 1.0)]
        [InlineData(78, 1.0)]
        [InlineData(90, 0.8)]
        [InlineData(120, 0.3)]
        [InlineData(143.2, 0.0)]
        [InlineData(180, 0.0)]
        public void In_front_of_the_player_counts_in_full_and_fades_out_toward_the_back(double degreesOffTheLook, double expected)
        {
            Assert.Equal(expected, Measure(2, offThePlayersLook: degreesOffTheLook).InFront, 2);
            Assert.Equal(expected, Measure(2, offThePlayersLook: -degreesOffTheLook).InFront, 2);
        }

        [Theory]
        [InlineData(0, 1.0)]
        [InlineData(60, 1.0)]
        [InlineData(90, 0.5)]
        [InlineData(120, 0.0)]
        [InlineData(180, 0.0)]
        public void An_enemy_who_looks_at_the_player_counts_in_full_and_one_who_looks_away_not_at_all(double degreesAway, double expected)
        {
            Assert.Equal(expected, Measure(2, enemyLooksAway: degreesAway).Facing, 2);
            Assert.Equal(expected, Measure(2, enemyLooksAway: -degreesAway).Facing, 2);
        }

        [Fact]
        public void The_value_is_the_three_factors_multiplied()
        {
            AttackThreat threat = Measure(meters: 1.5, offThePlayersLook: 90, enemyLooksAway: 90);

            Assert.Equal(0.8f * 0.5f * 0.5f, threat.Value, 3);
        }

        [Fact]
        public void Height_is_part_of_it_as_it_is_in_the_game()
        {
            // An enemy straight above the player's head is at a right angle to a level look.
            AttackThreat above = AttackThreat.Measure(0f, 0f, 2f, 0f, 1f, 0f, 0f, 0f, -1f);

            Assert.Equal(0.8f, above.InFront, 3);
            Assert.Equal(1f, above.Facing, 3);
            Assert.Equal(0.4f, above.Near, 3);
        }

        [Fact]
        public void An_enemy_on_the_players_own_spot_is_still_a_number()
        {
            AttackThreat threat = AttackThreat.Measure(0f, 0f, 0f, 0f, 1f, 0f, 0f, -1f, 0f);

            Assert.False(float.IsNaN(threat.Value));
            Assert.Equal(1f, threat.Near, 3);
        }

        [Fact]
        public void A_threat_that_was_not_measured_says_so()
        {
            Assert.False(default(AttackThreat).IsKnown);
        }
    }
}
