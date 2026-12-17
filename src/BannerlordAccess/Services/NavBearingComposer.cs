using System;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pure formatting of 3D navigation announcements: direction word plus exact degrees
    /// ("slightly right, 12 degrees"), distance in whole meters, elevation only when it
    /// matters. The degree-band thresholds are the user's chosen style; a future config
    /// pass may make them customizable.
    /// </summary>
    public static class NavBearingComposer
    {
        private const int StraightAheadMaxDegrees = 2;
        private const int SlightMaxDegrees = 30;

        /// <summary>
        /// Up to this many degrees a direction is "left" or "right"; beyond it the words
        /// begin with "behind you". The path beacon's "behind" sound begins at the same
        /// angle (round 108), so the sound and the words say one thing.
        /// </summary>
        public const int SideMaxDegrees = 120;

        private const int BehindSideMaxDegrees = 165;
        private const float ElevationThresholdMeters = 3f;

        /// <summary>
        /// Signed angle from the facing direction to the target direction on the ground
        /// plane (X east, Y north). Positive = target is to the player's right.
        /// Result is normalized to (-180, 180].
        /// </summary>
        public static double SignedAngleDegrees(float facingX, float facingY, float toX, float toY)
        {
            double cross = (double)facingX * toY - (double)facingY * toX;
            double dot = (double)facingX * toX + (double)facingY * toY;
            double angle = -(Math.Atan2(cross, dot) * 180.0 / Math.PI);
            return angle <= -180.0 ? angle + 360.0 : angle;
        }

        /// <summary>The same angle in whole degrees, as it is spoken.</summary>
        public static int WholeDegrees(float facingX, float facingY, float toX, float toY) =>
            (int)Math.Round(SignedAngleDegrees(facingX, facingY, toX, toY), MidpointRounding.AwayFromZero);

        /// <summary>A direction with its degrees: "behind you to the left, 140 degrees".</summary>
        public static string DescribeDirection(int signedDegrees)
        {
            int magnitude = Math.Abs(signedDegrees);
            string words = DirectionWords(signedDegrees);
            return magnitude <= StraightAheadMaxDegrees ? words : $"{words}, {magnitude} degrees";
        }

        /// <summary>The direction alone: "behind you to the left".</summary>
        public static string DirectionWords(int signedDegrees)
        {
            int magnitude = Math.Abs(signedDegrees);
            if (magnitude <= StraightAheadMaxDegrees)
            {
                return "straight ahead";
            }

            string side = signedDegrees > 0 ? "right" : "left";
            if (magnitude <= SlightMaxDegrees)
            {
                return $"slightly {side}";
            }

            if (magnitude <= SideMaxDegrees)
            {
                return side;
            }

            return magnitude <= BehindSideMaxDegrees ? $"behind you to the {side}" : "behind you";
        }

        public static string DescribeDistance(float meters)
        {
            int whole = Math.Max(1, (int)Math.Round(meters, MidpointRounding.AwayFromZero));
            return whole == 1 ? "1 meter" : $"{whole} meters";
        }

        public static string ComposeTarget(
            string name,
            float playerX, float playerY, float playerZ,
            float facingX, float facingY,
            float targetX, float targetY, float targetZ,
            int position, int total,
            float eyeZ = float.NaN, float aimPitchRadians = float.NaN,
            (float X, float Y, float Z)? aimAt = null)
        {
            float dx = targetX - playerX;
            float dy = targetY - playerY;
            float dz = targetZ - playerZ;
            int signedDegrees = WholeDegrees(facingX, facingY, dx, dy);
            float distance = (float)Math.Sqrt((double)dx * dx + (double)dy * dy + (double)dz * dz);

            var builder = new StringBuilder();
            builder.Append(name)
                .Append(", ")
                .Append(DescribeDirection(signedDegrees))
                .Append(", ")
                .Append(DescribeDistance(distance));
            if (dz > ElevationThresholdMeters)
            {
                builder.Append(", above you");
            }
            else if (dz < -ElevationThresholdMeters)
            {
                builder.Append(", below you");
            }

            // The aim is read to the point the facing key turns to, when the target has
            // one of its own (a person's chest, a horse's body): round 107.
            if (aimAt != null)
            {
                AppendAimHint(builder, playerZ, aimAt.Value.Z, aimAt.Value.X - playerX, aimAt.Value.Y - playerY, eyeZ, aimPitchRadians);
            }
            else
            {
                AppendAimHint(builder, playerZ, targetZ, dx, dy, eyeZ, aimPitchRadians);
            }
            builder.Append(", ").Append(position).Append(" of ").Append(total).Append('.');
            return builder.ToString();
        }

        /// <summary>
        /// How far to tilt to put the aim on the line to the target ("aim 4 degrees up") —
        /// the ranged-aiming readout. Spoken only when the current aim pitch is known and
        /// off the target line by 2 degrees or more.
        /// </summary>
        private static void AppendAimHint(
            StringBuilder builder, float playerZ, float targetZ,
            float dx, float dy, float eyeZ, float aimPitchRadians)
        {
            if (float.IsNaN(aimPitchRadians))
            {
                return;
            }

            float referenceEyeZ = float.IsNaN(eyeZ) ? playerZ : eyeZ;
            double horizontal = Math.Sqrt((double)dx * dx + (double)dy * dy);
            double targetPitch = Math.Atan2(targetZ - referenceEyeZ, horizontal);
            int diffDegrees = (int)Math.Round(
                (targetPitch - aimPitchRadians) * 180.0 / Math.PI, MidpointRounding.AwayFromZero);
            if (Math.Abs(diffDegrees) < 2)
            {
                return;
            }

            builder.Append(", aim ")
                .Append(Math.Abs(diffDegrees))
                .Append(diffDegrees > 0 ? " degrees up" : " degrees down");
        }

        public static string ComposeArrival(string name) => $"Reached {name}.";
    }
}
