using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The game's own measure of who is attacking the player, as numbers (round 103). Pure.
    ///
    /// It is the rule of the game's block assistance (SandBox's auto-block model,
    /// <c>GetBlockDirection</c>, v1.5.7; the custom battle model is the same code): for
    /// every enemy who is winding up or swinging it multiplies three factors, and blocks
    /// against the one with the largest product. The factors are mirrored here exactly:
    ///
    ///  - in front of the player: the direction to the enemy against the player's look,
    ///    plus 0.8. Full within about 78 degrees of the look, nothing from about 143.
    ///  - near: one over the distance plus a half. Full at half a meter, a half at one and
    ///    a half meters, a quarter at three and a half; it never cuts off.
    ///  - facing the player: the enemy's look against the direction to the player, plus a
    ///    half. Full within 60 degrees, nothing from 120.
    ///
    /// The attack timing log writes it beside each attack, so that a fight shows which
    /// values belong to blows that reached the player and which to blows meant for
    /// someone else. The sounds that warn of attacks will be gated by the same rule.
    /// </summary>
    internal readonly struct AttackThreat
    {
        public AttackThreat(float inFront, float near, float facing)
        {
            InFront = inFront;
            Near = near;
            Facing = facing;
            IsKnown = true;
        }

        /// <summary>False for a threat that was not measured.</summary>
        public bool IsKnown { get; }

        /// <summary>How far in front of the player the enemy stands: 1 in front, 0 behind.</summary>
        public float InFront { get; }

        /// <summary>How near the enemy is: 1 at half a meter and nearer.</summary>
        public float Near { get; }

        /// <summary>How squarely the enemy faces the player: 1 facing, 0 looking away.</summary>
        public float Facing { get; }

        /// <summary>The three factors multiplied: what the game ranks attackers by.</summary>
        public float Value => InFront * Near * Facing;

        /// <summary>
        /// Measures one enemy. <paramref name="toEnemyX"/> and its two companions are the
        /// way from the player's position to the enemy's, in meters; the two looks are
        /// directions of length one, as the game gives them.
        /// </summary>
        public static AttackThreat Measure(
            float toEnemyX, float toEnemyY, float toEnemyZ,
            float playerLookX, float playerLookY, float playerLookZ,
            float enemyLookX, float enemyLookY, float enemyLookZ)
        {
            // The game's own vector, made one long, turns a way of no length into "along y":
            // an enemy on the player's own spot is read the same way here.
            float meters = (float)Math.Sqrt(toEnemyX * toEnemyX + toEnemyY * toEnemyY + toEnemyZ * toEnemyZ);
            float x = 0f, y = 1f, z = 0f;
            if (meters > 1e-5f)
            {
                x = toEnemyX / meters;
                y = toEnemyY / meters;
                z = toEnemyZ / meters;
            }

            float inFront = Clamp(x * playerLookX + y * playerLookY + z * playerLookZ + 0.8f);
            float near = Clamp(1f / (meters + 0.5f));
            float facing = Clamp(0.5f - (x * enemyLookX + y * enemyLookY + z * enemyLookZ));
            return new AttackThreat(inFront, near, facing);
        }

        private static float Clamp(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
