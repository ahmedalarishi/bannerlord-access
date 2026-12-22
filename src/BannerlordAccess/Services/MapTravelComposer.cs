using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pure formatting for campaign-map travel: absolute 8-way compass (map north is +Y),
    /// travel time from live party speed instead of raw map units, and the travel-started
    /// announcement with a pause hint when time is stopped.
    /// </summary>
    public static class MapTravelComposer
    {
        /// <summary>What stands in place of a direction and a way for the spot where the party is, in a row of the brackets and in the camera's glance.</summary>
        public const string PartyIsHere = "your party is here";

        private static readonly string[] CompassWords =
        {
            "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest",
        };

        public static string CompassWord(float dx, float dy)
        {
            // atan2(east, north): 0 = north, 90 = east; 45-degree sectors centered on each word.
            double degrees = Math.Atan2(dx, dy) * 180.0 / Math.PI;
            if (degrees < 0)
            {
                degrees += 360.0;
            }

            int sector = (int)Math.Round(degrees / 45.0) % 8;
            return CompassWords[sector];
        }

        public static string? DescribeEta(float distance, float speedPerHour)
        {
            // A target with no real position (field round 59: quest heroes who are
            // nowhere on the map) yields NaN distance; (int)NaN spoke as
            // "about -2147483648 days away". No number beats a nonsense number.
            if (float.IsNaN(distance) || float.IsInfinity(distance) || speedPerHour <= 0f)
            {
                return null;
            }

            double hours = distance / speedPerHour;
            if (hours < 1.0)
            {
                return "less than an hour away";
            }

            if (hours < 48.0)
            {
                int wholeHours = (int)Math.Round(hours, MidpointRounding.AwayFromZero);
                return wholeHours == 1 ? "about 1 hour away" : $"about {wholeHours} hours away";
            }

            int days = (int)Math.Round(hours / 24.0, MidpointRounding.AwayFromZero);
            return $"about {days} days away";
        }

        /// <param name="isHere">The party stands at this place (round 160, the owner's words): there is no direction to it and no way.</param>
        public static string ComposeDestination(
            string name, float dx, float dy, float speedPerHour, int position, int total,
            string? detail = null, string? note = null, string? plate = null, bool isHere = false)
        {
            // Quest targets carry their quest's title: a bare hero name alone would not
            // say why the entry exists. The plate and the note are what the name plate shows
            // beside the name: whose side it is on and a party's number right after it, and a
            // settlement's pictures and its kingdom after the way there.
            string platePart = string.IsNullOrEmpty(plate) ? string.Empty : $", {plate}";
            string detailPart = string.IsNullOrEmpty(detail) ? string.Empty : $", for {detail}";
            string notePart = string.IsNullOrEmpty(note) ? string.Empty : $", {note}";
            string wayPart = isHere ? $", {PartyIsHere}" : WayPart(dx, dy, speedPerHour);
            return $"{name}{platePart}{wayPart}{detailPart}{notePart}, {position} of {total}.";
        }

        /// <summary>The direction of a destination and the time to it, or nothing for one with no position.</summary>
        private static string WayPart(float dx, float dy, float speedPerHour)
        {
            float distance = (float)Math.Sqrt((double)dx * dx + (double)dy * dy);
            return float.IsNaN(distance) || float.IsInfinity(distance)
                ? string.Empty
                : $", {CompassWord(dx, dy)}{EtaPart(DescribeEta(distance, speedPerHour))}";
        }

        /// <summary>
        /// What the game's tooltip says over a chosen place or party (round 158). It begins with
        /// what it is about, and that is the chosen name, or a siege of it. Where it is something
        /// else, a battle the party fights in or the town a person is in, the chosen name goes first.
        /// </summary>
        public static string ComposeDetails(string name, string details) => Sentences.Finish(
            details.StartsWith(name, StringComparison.Ordinal) ? details : Sentences.Join(new[] { name, details }));

        public static string ComposeTravelStarted(
            string name, string? eta, bool timePaused, bool timeLocked = false)
        {
            return $"Traveling to {name}{EtaPart(eta)}.{PausePart(timePaused, timeLocked)}";
        }

        /// <summary>
        /// Travel to the point under the map camera (round 85): the player just heard
        /// the point read, so "there" is exact and short.
        /// </summary>
        public static string ComposeTravelStartedToPoint(string? eta, bool timePaused, bool timeLocked = false)
        {
            return $"Traveling there{EtaPart(eta)}.{PausePart(timePaused, timeLocked)}";
        }

        private static string EtaPart(string? eta) => eta == null ? string.Empty : $", {eta}";

        private static string PausePart(bool timePaused, bool timeLocked)
        {
            if (timeLocked)
            {
                return " Time is locked by the game.";
            }

            return timePaused ? " Time is paused, press Space to start." : string.Empty;
        }
    }
}
