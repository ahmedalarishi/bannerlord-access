using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// A listener in the world: where they stand, and where their movement goes on the
    /// ground. On foot that is where the player looks; on a horse, where the horse heads.
    /// </summary>
    internal readonly struct ListenerPose
    {
        public ListenerPose(float x, float y, float z, float headingX, float headingY)
        {
            X = x;
            Y = y;
            Z = z;
            HeadingX = headingX;
            HeadingY = headingY;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        /// <summary>The heading's east part. A direction only: its length means nothing.</summary>
        public float HeadingX { get; }

        public float HeadingY { get; }
    }

    /// <summary>
    /// Turns a point of the world into the listener's own space: meters to the right, up
    /// and ahead (round 111). The path beacon and the sweep both place their sounds
    /// through this, so that "to the right" is one answer for every sound of the mod.
    /// What a cue then says about the place is <see cref="Placement"/>'s business.
    /// </summary>
    internal static class ListenerSpace
    {
        private const float NoDirection = 1e-4f;

        /// <summary>
        /// False when the heading is no direction (no length, or not a number): then
        /// there is no "ahead" to count from, and nothing is placed.
        /// </summary>
        public static bool TryPlace(in ListenerPose listener, float x, float y, float z, out float right, out float up, out float ahead)
        {
            right = 0f;
            up = 0f;
            ahead = 0f;

            // The heading is a direction only: a look that points steeply up or down has a
            // short part along the ground, and must not make a point seem nearer.
            float length = (float)Math.Sqrt((double)listener.HeadingX * listener.HeadingX + (double)listener.HeadingY * listener.HeadingY);
            if (!(length > NoDirection))
            {
                return false;
            }

            float dx = x - listener.X;
            float dy = y - listener.Y;
            ahead = (dx * listener.HeadingX + dy * listener.HeadingY) / length;
            right = (dx * listener.HeadingY - dy * listener.HeadingX) / length;
            up = z - listener.Z;
            return true;
        }
    }
}
