using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>Category names for grouped target browsing (Shift+brackets switch groups).</summary>
    public static class NavTargetCategories
    {
        public const string PointsOfInterest = "Points of interest";
        public const string Items = "Items";

        /// <summary>
        /// People on no side at all: townsfolk, guards, merchants, spectators (round 106;
        /// until then "Characters", which also held the player's own side).
        /// </summary>
        public const string Neutral = "Neutral";

        /// <summary>People on the player's side: their own team or an allied one (round 106).</summary>
        public const string Friendly = "Friendly";

        /// <summary>People and places carrying a quest marker in this scene (round 68).</summary>
        public const string Quests = "Quest markers";

        /// <summary>Sittable objects the player can use — chairs, benches, the board game's seat (round 77).</summary>
        public const string Objects = "Objects";

        /// <summary>Riderless horses and other mounts, to walk to and mount (round 95).</summary>
        public const string Mounts = "Mounts";

        /// <summary>
        /// People the game counts as the player's enemies right now (round 105, the user's
        /// ask and name). One person is in exactly one of the three: this one,
        /// <see cref="Friendly"/> or <see cref="Neutral"/>.
        /// </summary>
        public const string Hostile = "Hostile";
    }

    /// <summary>
    /// A navigable point of interest in the current mission, re-read live on every query —
    /// positions are never cached across announcements.
    /// </summary>
    public sealed class NavTarget
    {
        public NavTarget(
            string id, string name, float x, float y, float z,
            string category = NavTargetCategories.PointsOfInterest,
            string? status = null,
            bool? inReach = null,
            (float X, float Y, float Z)? facePoint = null)
        {
            Id = id;
            Name = name;
            X = x;
            Y = y;
            Z = z;
            Category = category;
            Status = status;
            InReach = inReach;
            FacePoint = facePoint;
        }

        /// <summary>
        /// The game's own verdict on whether the player can act on this target from where
        /// they stand, where the game has a rule for it (a horse is mounted within 1.75
        /// meters of its middle). It is what "Reached" means for such a target; null
        /// leaves arrival to the plain distance (round 97, from the field: "Reached
        /// Rouncey." at 1.8 meters, where F did nothing).
        /// </summary>
        public bool? InReach { get; }

        /// <summary>
        /// What the facing key turns to, when the place to walk to is not the thing
        /// itself: a horse is approached at its side and looked at on its body, and a
        /// person stands on the ground and is looked at on the chest (round 107). The aim
        /// readout of the selection line is to this point too. Null: the target's own
        /// position.
        /// </summary>
        public (float X, float Y, float Z)? FacePoint { get; }

        /// <summary>Stable identity across re-queries (selection survives list reordering).</summary>
        public string Id { get; }

        public string Name { get; }

        /// <summary>
        /// What the target is doing right now, when it is a person ("walking", "standing
        /// guard"): spoken when cycling and reading the selection, never in the walking
        /// guidance (round 84, the user's ask) — a status is for choosing whom to
        /// approach; a route line is for walking.
        /// </summary>
        public string? Status { get; }

        /// <summary>The name with its status, for the selection line.</summary>
        public string DisplayName => string.IsNullOrWhiteSpace(Status) ? Name : $"{Name}, {Status}";

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public string Category { get; }
    }

    /// <summary>Live player pose: position plus the ground-plane facing direction.</summary>
    public readonly struct NavPlayerState
    {
        private readonly float _eyeZ;

        public NavPlayerState(
            float x, float y, float z, float facingX, float facingY,
            float eyeZ = float.NaN, float aimPitch = float.NaN)
        {
            X = x;
            Y = y;
            Z = z;
            FacingX = facingX;
            FacingY = facingY;
            _eyeZ = eyeZ;
            AimPitch = aimPitch;
        }

        /// <summary>Current vertical aim in radians (positive = up); NaN when unknown.</summary>
        public float AimPitch { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public float FacingX { get; }

        public float FacingY { get; }

        /// <summary>Eye height in world space; falls back to Z when the game side didn't supply it.</summary>
        public float EyeZ => float.IsNaN(_eyeZ) ? Z : _eyeZ;
    }

    /// <summary>
    /// Supplies navigation targets for the current mission. Implementations decide their own
    /// applicability (contribute nothing when their mission type isn't active) and must
    /// re-query the game live on every call.
    /// </summary>
    public interface IMissionNavTargetSource
    {
        void Collect(List<NavTarget> into);
    }
}
