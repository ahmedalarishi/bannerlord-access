using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a sighted player sees when they pan the campaign map camera, in words
    /// (round 84; reshaped in round 85 on the user's design). The glance the resting
    /// camera speaks is one short line — the terrain under the camera, its compass
    /// direction from the party, and the travel time at the party's speed: "Plain,
    /// east, about 2 hours away." Period's details add what the game's speed rule says
    /// about the terrain, the nearest settlement from that point, and on the party
    /// its own speed breakdown. Distances use the same eight-way compass and the same
    /// "about N hours away" as travel announcements.
    /// </summary>
    public static class MapLookupComposer
    {
        /// <summary>Within this many map units of the party, the camera is "here".</summary>
        public const float HereRadius = 1.5f;

        public const string OffTheMap = "Off the map.";

        /// <summary>
        /// In the terrain's place where the game has no ground, as under a town's walls (round
        /// 147). Such a point is on the map, and its direction and its way are said as for any
        /// other: the mod had said "Off the map." there.
        /// </summary>
        private const string NoOpenGround = "No open ground";

        public const string BackOnParty = "Camera back on your party.";

        /// <summary>The short line where the game itself has turned the camera to a place (round 162, the owner's word): the place's name, then the ground as anywhere.</summary>
        public static string AtThePlace(string placeName, string glance) => Sentences.Finish(placeName) + " " + glance;

        /// <summary>The short line a resting camera speaks: terrain, compass from the party, travel time.</summary>
        public static string ComposeGlance(
            string? terrainName, float x, float y, float partyX, float partyY, float speedPerHour)
        {
            return terrainName == null
                ? OffTheMap
                : Glance(Ground(terrainName), x, y, partyX, partyY, speedPerHour) + ".";
        }

        /// <summary>
        /// Period's fuller readout: the glance, then the terrain's travel penalty (the
        /// game's rule, "up to" because perks and culture only ever reduce it), the
        /// nearest settlement from the point, and — on the party — the party's own speed
        /// breakdown in place of the general penalty (its tooltip already names the
        /// terrain line). A settlement the party is at has no way to it, and says so as the
        /// brackets do (round 161, the owner's answer to Q105); from a point away from the
        /// party there is one.
        /// </summary>
        public static string ComposeDetails(
            MapTerrain? terrain,
            float x, float y,
            float partyX, float partyY, float speedPerHour,
            MapDestination? nearest,
            string? partySpeed)
        {
            if (terrain == null)
            {
                return OffTheMap;
            }

            bool onParty = IsHere(x, y, partyX, partyY);
            var parts = new List<string> { Glance(Ground(terrain.Value.Name), x, y, partyX, partyY, speedPerHour) };
            if (onParty && !string.IsNullOrWhiteSpace(partySpeed))
            {
                parts.Add(SentenceMarks.TrimFullStops(partySpeed!.Trim()));
            }
            else if (terrain.Value.SlowsTravelByPercent is int percent && percent > 0)
            {
                parts.Add($"Slows travel by up to {percent} percent");
            }

            if (nearest != null)
            {
                parts.Add("Nearest settlement: " + (onParty && nearest.IsHere
                    ? $"{nearest.Name}, {MapTravelComposer.PartyIsHere}"
                    : Relation(nearest.Name, nearest.X - x, nearest.Y - y, speedPerHour)));
            }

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

        /// <summary>
        /// The camera's zoom as a height above the map, from the closest view (0) to the
        /// farthest (100); the ends are named. Near an end the height has one decimal, and
        /// between the ends it never reads as an end (round 130, the owner's choice): the
        /// game's step near the ground is well under one percent, and "0 percent" sounded
        /// as if nothing had moved. Without a usable range only the direction of the change
        /// is spoken.
        /// </summary>
        public static string DescribeZoom(float distance, float minDistance, float maxDistance, bool zoomingIn = true)
        {
            float range = maxDistance - minDistance;
            if (float.IsNaN(range) || range <= 0.001f)
            {
                return zoomingIn ? "Closer." : "Farther.";
            }

            const float edge = 0.01f;
            if (distance <= minDistance + edge)
            {
                return "Closest view.";
            }

            if (distance >= maxDistance - edge)
            {
                return "Farthest view.";
            }

            double percent = (distance - minDistance) / range * 100.0;
            string figure;
            if (percent < 1.0 || percent > 99.0)
            {
                double near = Math.Round(percent, 1, MidpointRounding.AwayFromZero);
                figure = Math.Min(99.9, Math.Max(0.1, near))
                    .ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                figure = ((int)Math.Round(percent, MidpointRounding.AwayFromZero))
                    .ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return $"Camera height {figure} percent.";
        }

        /// <summary>The ground at a point alone: the game's word for it, that there is none, or, without even a blank, that the point is off the map.</summary>
        public static string Ground(string? terrainName)
        {
            if (terrainName == null)
            {
                return OffTheMap;
            }

            return string.IsNullOrWhiteSpace(terrainName) ? NoOpenGround : terrainName.Trim();
        }

        /// <summary>Whether a point lies within the map's borders, the edge included. A pan can leave the camera's point a hair beyond them.</summary>
        public static bool IsOnTheMap(float x, float y, float leastX, float leastY, float mostX, float mostY)
        {
            return x >= leastX && x <= mostX && y >= leastY && y <= mostY;
        }

        public static bool IsHere(float x, float y, float partyX, float partyY)
        {
            float dx = partyX - x;
            float dy = partyY - y;
            return Math.Sqrt(dx * dx + dy * dy) <= HereRadius;
        }

        private static string Glance(string terrainName, float x, float y, float partyX, float partyY, float speedPerHour)
        {
            if (IsHere(x, y, partyX, partyY))
            {
                return $"{terrainName}, {MapTravelComposer.PartyIsHere}";
            }

            // The point as a travel destination reads: where it lies FROM the party.
            return $"{terrainName}, {Relation(null, x - partyX, y - partyY, speedPerHour)}";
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
