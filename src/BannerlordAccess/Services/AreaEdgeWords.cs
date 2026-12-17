using System;
using System.Globalization;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The edge of a scene's area in words (round 149): how long the game still waits for a
    /// player who is outside it, and the way back, which a sighted player sees by the wall that
    /// the game draws along the edge.
    /// </summary>
    internal static class AreaEdgeWords
    {
        /// <summary>The player is over the edge again, in time.</summary>
        public const string BackInside = "Back inside.";

        /// <summary>The seconds that are counted aloud, at the end.</summary>
        private const int CountedAloud = 5;

        /// <summary>The seconds the game still waits: read with their word, and counted by the number alone.</summary>
        public static PanelLine Countdown(int secondsLeft)
        {
            string? text = secondsLeft < 1 ? null : secondsLeft == 1 ? "1 second" : $"{secondsLeft} seconds";
            return new PanelLine(
                text,
                onlyWithTheWhole: secondsLeft > CountedAloud,
                asAChange: secondsLeft.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// "Back: behind you to the left, 3 meters", to the edge's nearest point. The degrees are
        /// left out: there are ten seconds in all. Null where there is no way to go: for a player
        /// who is inside, and where there is none.
        /// </summary>
        public static string? WayBack(AreaEdge? edge)
        {
            AreaEdge way = edge ?? AreaEdge.Inside;
            float meters = (float)Math.Sqrt((double)way.BackX * way.BackX + (double)way.BackY * way.BackY);
            if (meters <= 0f)
            {
                return null;
            }

            int degrees = NavBearingComposer.WholeDegrees(way.HeadingX, way.HeadingY, way.BackX, way.BackY);
            return $"Back: {NavBearingComposer.DirectionWords(degrees)}, {NavBearingComposer.DescribeDistance(meters)}";
        }
    }
}
