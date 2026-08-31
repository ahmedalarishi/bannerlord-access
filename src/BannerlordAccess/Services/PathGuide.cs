using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pure guidance logic over navmesh corner lists: which corner to walk toward next,
    /// the true walking distance, and the spoken instructions. Bearings and distances
    /// share the NavBearingComposer vocabulary so path and straight-line announcements
    /// sound like one system. Guidance points; it never handholds (user principle).
    /// </summary>
    public static class PathGuide
    {
        /// <summary>
        /// A corner this close counts as reached: skipped when picking the next
        /// instruction, and the trigger radius for the walk-along announcements.
        /// </summary>
        public const float CornerReachedRadiusMeters = 2f;

        /// <summary>
        /// The corner worth walking toward: the first one beyond the reached radius.
        /// The last corner is the destination and always remains eligible; -1 only
        /// for an empty path.
        /// </summary>
        public static int NextCornerIndex(
            float playerX, float playerY,
            IReadOnlyList<(float X, float Y)> corners,
            float reachedRadius = CornerReachedRadiusMeters)
        {
            if (corners.Count == 0)
            {
                return -1;
            }

            for (int i = 0; i < corners.Count - 1; i++)
            {
                if (Distance(playerX, playerY, corners[i].X, corners[i].Y) > reachedRadius)
                {
                    return i;
                }
            }

            return corners.Count - 1;
        }

        /// <summary>True walking distance: player to the given corner, then corner to corner to the end.</summary>
        public static float RemainingDistance(
            float playerX, float playerY, IReadOnlyList<(float X, float Y)> corners, int fromIndex)
        {
            if (fromIndex < 0 || fromIndex >= corners.Count)
            {
                return 0f;
            }

            float total = Distance(playerX, playerY, corners[fromIndex].X, corners[fromIndex].Y);
            for (int i = fromIndex; i < corners.Count - 1; i++)
            {
                total += Distance(corners[i].X, corners[i].Y, corners[i + 1].X, corners[i + 1].Y);
            }

            return total;
        }

        /// <summary>Target selection line when the path bends: the turn first, then the walking total.</summary>
        public static string ComposePathTarget(
            string name,
            float playerX, float playerY, float facingX, float facingY,
            float cornerX, float cornerY,
            float remainingDistance,
            int position, int total)
        {
            return $"{name}, path: {DirectionTo(playerX, playerY, facingX, facingY, cornerX, cornerY)}, "
                + $"{NavBearingComposer.DescribeDistance(Distance(playerX, playerY, cornerX, cornerY))} to the turn, "
                + $"{NavBearingComposer.DescribeDistance(remainingDistance)} to go, {position} of {total}.";
        }

        /// <summary>The walk-along instruction spoken when an announced corner is reached.</summary>
        public static string ComposeNextLeg(
            string name,
            float playerX, float playerY, float facingX, float facingY,
            float cornerX, float cornerY,
            float remainingDistance,
            bool isFinal)
        {
            string direction = DirectionTo(playerX, playerY, facingX, facingY, cornerX, cornerY);
            float distanceToCorner = Distance(playerX, playerY, cornerX, cornerY);
            if (isFinal)
            {
                return $"Next: {name}, {direction}, {NavBearingComposer.DescribeDistance(distanceToCorner)}.";
            }

            return $"Next: {direction}, {NavBearingComposer.DescribeDistance(distanceToCorner)} to the turn, "
                + $"{NavBearingComposer.DescribeDistance(remainingDistance)} to go.";
        }

        /// <summary>What the M snap says once the player faces the path.</summary>
        public static string ComposeAfterSnap(
            string name, float distanceToCorner, float remainingDistance, bool isFinal)
        {
            if (isFinal)
            {
                return $"{name} straight ahead, {NavBearingComposer.DescribeDistance(remainingDistance)}.";
            }

            return $"On path to {name}: {NavBearingComposer.DescribeDistance(distanceToCorner)} to the turn, "
                + $"{NavBearingComposer.DescribeDistance(remainingDistance)} to go.";
        }

        private static string DirectionTo(
            float playerX, float playerY, float facingX, float facingY, float cornerX, float cornerY)
        {
            int signedDegrees = (int)Math.Round(
                NavBearingComposer.SignedAngleDegrees(facingX, facingY, cornerX - playerX, cornerY - playerY),
                MidpointRounding.AwayFromZero);
            return NavBearingComposer.DescribeDirection(signedDegrees);
        }

        private static float Distance(float x0, float y0, float x1, float y1)
        {
            double dx = x1 - x0;
            double dy = y1 - y0;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
