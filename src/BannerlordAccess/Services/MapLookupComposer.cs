using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a sighted player sees when they pan the campaign map camera, in words
    /// (round 84, the user's map lookup): the terrain under the camera, the nearest
    /// settlement from that point with its compass direction and travel time at the
    /// party's speed, and where the party is from there. Distances use the same
    /// eight-way compass and the same "about N hours away" as travel announcements.
    /// </summary>
    public static class MapLookupComposer
    {
        /// <summary>Within this many map units of the party, the camera is "here".</summary>
        public const float HereRadius = 1.5f;

        public const string OffTheMap = "Off the map.";

        public const string BackOnParty = "Camera back on your party.";

        public static string ComposeLookup(
            string? terrainName,
            float x, float y,
            float partyX, float partyY, float speedPerHour,
            MapDestination? nearest)
        {
            if (string.IsNullOrWhiteSpace(terrainName))
            {
                return OffTheMap;
            }

            var parts = new List<string> { terrainName!.Trim() };
            if (nearest != null)
            {
                parts.Add("Nearest: " + Relation(nearest.Name, nearest.X - x, nearest.Y - y, speedPerHour));
            }

            float toPartyX = partyX - x;
            float toPartyY = partyY - y;
            parts.Add(Math.Sqrt(toPartyX * toPartyX + toPartyY * toPartyY) <= HereRadius
                ? "Your party is here"
                : "Your party: " + Relation(null, toPartyX, toPartyY, speedPerHour));

            return string.Join(". ", parts) + ".";
        }

        /// <summary>The closest settlement (towns, castles, villages) to a point; parties and quest targets are not landmarks.</summary>
        public static MapDestination? Nearest(IEnumerable<MapDestination> destinations, float x, float y)
        {
            MapDestination? best = null;
            double bestDistance = double.MaxValue;
            foreach (MapDestination destination in destinations)
            {
                if (!IsSettlementCategory(destination.Category))
                {
                    continue;
                }

                double dx = destination.X - x;
                double dy = destination.Y - y;
                double distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = destination;
                }
            }

            return best;
        }

        private static bool IsSettlementCategory(string category)
        {
            return category == MapDestinationCategories.Towns
                || category == MapDestinationCategories.Castles
                || category == MapDestinationCategories.Villages;
        }

        private static string Relation(string? name, float dx, float dy, float speedPerHour)
        {
            string compass = MapTravelComposer.CompassWord(dx, dy);
            string? eta = MapTravelComposer.DescribeEta((float)Math.Sqrt(dx * dx + dy * dy), speedPerHour);
            string bearing = eta == null ? compass : $"{compass}, {eta}";
            return name == null ? bearing : $"{name}, {bearing}";
        }
    }
}
