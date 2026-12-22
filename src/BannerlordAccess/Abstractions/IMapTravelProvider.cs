using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>Category names for map destination browsing, in fixed announcement rank.</summary>
    public static class MapDestinationCategories
    {
        public const string Towns = "Towns";
        public const string Castles = "Castles";
        public const string Villages = "Villages";

        /// <summary>Visible mobile parties (raiders, lords, caravans); traveling engages them.</summary>
        public const string Parties = "Parties";

        /// <summary>Spotted hideouts only — the game's own reveal state, no fog-of-war leak.</summary>
        public const string Hideouts = "Hideouts";

        /// <summary>Tracked quest objectives (settlements, parties, quest givers), named per quest.</summary>
        public const string QuestTargets = "Quest targets";
    }

    /// <summary>A travel destination on the campaign map, re-read live per query.</summary>
    public sealed class MapDestination
    {
        public MapDestination(
            string id, string name, float x, float y, string category, string? detail = null,
            string? note = null, string? plate = null, string? partyId = null, bool isHere = false)
        {
            Id = id;
            Name = name;
            X = x;
            Y = y;
            Category = category;
            Detail = detail;
            Note = note;
            Plate = plate;
            PartyId = partyId;
            IsHere = isHere;
        }

        public string Id { get; }

        public string Name { get; }

        public float X { get; }

        public float Y { get; }

        public string Category { get; }

        /// <summary>Extra context spoken after the bearing — a quest target's quest title.</summary>
        public string? Detail { get; }

        /// <summary>
        /// The rest of a settlement's name plate, said after the way there: its pictures in words
        /// and the kingdom its banner stands for, "Sheep, quest available, Southern Empire".
        /// </summary>
        public string? Note { get; }

        /// <summary>
        /// What is said right after the name, from the name plate's color, and from its number for a
        /// party: "hostile, 12 troops", or "yours" for a town of the player's own kingdom. Whose it
        /// is and how strong decides whether one rides there or away.
        /// </summary>
        public string? Plate { get; }

        /// <summary>The game's own id of the party that this is, a quest's party included (<see cref="IMapSight"/>). Null for a place and for a quest's person.</summary>
        public string? PartyId { get; }

        /// <summary>
        /// The player's party is at this place, or at the place where a quest's person is
        /// (<see cref="Services.EncounterRule.IsAtSettlement"/>). Never for a party: that one has a
        /// direction, however near it is.
        /// </summary>
        public bool IsHere { get; }
    }

    /// <summary>Live main-party state on the campaign map.</summary>
    public readonly struct MapPartyState
    {
        public MapPartyState(float x, float y, float speedPerHour, bool isTimePaused, string timeShown, bool isTimeLocked)
        {
            X = x;
            Y = y;
            SpeedPerHour = speedPerHour;
            IsTimePaused = isTimePaused;
            TimeShown = timeShown;
            IsTimeLocked = isTimeLocked;
        }

        public float X { get; }

        public float Y { get; }

        public float SpeedPerHour { get; }

        /// <summary>
        /// Whether an order given now waits for a time key: time is stopped, and not only waiting
        /// for a party with nothing to do, which any order sets going again.
        /// </summary>
        public bool IsTimePaused { get; }

        /// <summary>Whether time runs, as the map bar shows it, in the words F1 uses: "Paused", "Playing" or "Fast forward".</summary>
        public string TimeShown { get; }

        /// <summary>The game refuses time-mode changes while this is up (story moments).</summary>
        public bool IsTimeLocked { get; }
    }

    /// <summary>The game's answer to "go to this destination" (round 121: no longer a plain yes or no).</summary>
    public enum TravelVerdict
    {
        /// <summary>The game refuses, or the destination is gone. No order was given.</summary>
        Refused,

        /// <summary>
        /// A quest's party that is out of sight: the game gives up such a chase in its next frame
        /// (MobilePartyAi.TickInternal, read from the game's code, v1.5.7). No order was given.
        /// </summary>
        OutOfSight,

        /// <summary>The order was given: the party sets out as soon as time runs.</summary>
        Accepted,

        /// <summary>
        /// The order was given where it ends: the game starts the encounter in its next frame,
        /// also while time is paused, and the encounter's own screen speaks then.
        /// </summary>
        AlreadyThere,
    }

    /// <summary>The game's answer to "go to this point on the map" (round 85).</summary>
    public enum PointTravelVerdict
    {
        /// <summary>The travel command was issued.</summary>
        Accepted,

        /// <summary>The game's navigation check refuses the point (open sea without a ship, a mountain wall).</summary>
        Unreachable,

        /// <summary>The party is in a map event (battle, siege, encounter); the map click does nothing then.</summary>
        InEncounter,

        /// <summary>No map, no party, a menu up, or the camera not accepting input.</summary>
        Unavailable,
    }

    /// <summary>
    /// The seam to the campaign for keyboard travel: destination catalog, the game's own
    /// go-to-settlement command, the map click's go-to-point command, and stopping. The map's
    /// parties are also what the player sees there (<see cref="IMapSight"/>).
    /// Every read re-queries live state.
    /// </summary>
    public interface IMapTravelProvider : IMapSight
    {
        MapPartyState? ReadParty();

        void CollectDestinations(List<MapDestination> into);

        /// <summary>Issue the game's own travel command.</summary>
        TravelVerdict TryTravelTo(string destinationId);

        /// <summary>Issue the game's own map-click travel to a point (round 85).</summary>
        PointTravelVerdict TryTravelToPoint(float x, float y);

        /// <summary>
        /// All that the game's own tooltip says over a destination, in words, or null where a hover
        /// shows none, as for a quest's party that is out of sight (round 158).
        /// </summary>
        string? DescribeDestination(string destinationId);

        /// <summary>
        /// The game's own link to a destination's encyclopedia page: a settlement's, or the leader's of
        /// a lord's party. Null for what has no page, as a hideout or a caravan (round 158).
        /// </summary>
        string? EncyclopediaLinkOf(string destinationId);

        void Stop();

        /// <summary>
        /// The game's own reason why its map actions are off now, or null where they are on: a
        /// prisoner's is "You cannot perform this action while you are imprisoned."
        /// (CampaignUIHelper.GetMapScreenActionIsEnabledWithReason, read from the game's code,
        /// v1.5.7; round 152).
        /// </summary>
        string? MapActionRefusal();
    }
}
