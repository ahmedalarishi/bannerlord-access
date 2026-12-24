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
        /// <see cref="Friendly"/> or <see cref="Neutral"/>, unless they have a list of their
        /// own, as <see cref="Trainers"/> have.
        /// </summary>
        public const string Hostile = "Hostile";

        /// <summary>
        /// The trainers of the tutorial's training field (round 167, the owner's word): the first
        /// list for people of one trade, which is there only where there are some. Whoever stands in
        /// it is in none of the three for a person's side. <c>PersonGroups</c> says who they are.
        /// </summary>
        public const string Trainers = "Trainers";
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
            (float X, float Y, float Z)? facePoint = null,
            System.Func<string?>? readStatus = null,
            string? kind = null)
        {
            Id = id;
            Name = name;
            X = x;
            Y = y;
            Z = z;
            Category = category;
            Kind = kind ?? category;
            _status = status;
            _readStatus = readStatus;
            InReach = inReach;
            FacePoint = facePoint;
        }

        private readonly System.Func<string?>? _readStatus;
        private string? _status;
        private bool _statusRead;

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
        ///
        /// A status that costs something to read is handed over as <c>readStatus</c> and
        /// read when it is first asked for, which is when the target is spoken (round
        /// 109). What a person is doing is reflection work in the game. A bracket press
        /// speaks one line, and the beacon's look-ups and the arrival check speak none,
        /// yet each of them read it for everyone in range. A target is made afresh on
        /// every query and thrown away after it, so this is no memory of the game: it is
        /// the same live read, put off to the moment something needs it. What it saves is
        /// not measured yet: the slow reads in the beacon's first cost log were long
        /// routes across a town, not people.
        /// </summary>
        public string? Status
        {
            get
            {
                if (!_statusRead)
                {
                    _statusRead = true;
                    if (_readStatus != null)
                    {
                        _status = _readStatus();
                    }
                }

                return _status;
            }
        }

        /// <summary>The name with its status, for the selection line.</summary>
        public string DisplayName => string.IsNullOrWhiteSpace(Status) ? Name : $"{Name}, {Status}";

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        /// <summary>The bracket list it stands in.</summary>
        public string Category { get; }

        /// <summary>
        /// What it is to the player, as the category that a sound goes by (round 167): the
        /// list it stands in, but for somebody who has a list of their own. The brackets
        /// find them there, and to a sound they are what they are at this moment, hostile,
        /// friendly or neutral.
        /// </summary>
        public string Kind { get; }
    }

    /// <summary>Live player pose: position plus the ground-plane facing direction.</summary>
    public readonly struct NavPlayerState
    {
        private readonly float _eyeZ;
        private readonly float _headingX;
        private readonly float _headingY;

        public NavPlayerState(
            float x, float y, float z, float facingX, float facingY,
            float eyeZ = float.NaN, float aimPitch = float.NaN,
            float headingX = float.NaN, float headingY = float.NaN)
        {
            X = x;
            Y = y;
            Z = z;
            FacingX = facingX;
            FacingY = facingY;
            _eyeZ = eyeZ;
            AimPitch = aimPitch;
            _headingX = headingX;
            _headingY = headingY;
        }

        /// <summary>
        /// Where the player's movement goes, on the ground (round 108): on foot where they
        /// look, which is where the forward key walks; on a horse where the horse heads,
        /// which the view does not have to follow. The path beacon counts from this, and
        /// since round 109 every spoken direction does too. Left out by the game side, it
        /// is the facing.
        /// </summary>
        public float HeadingX => float.IsNaN(_headingX) || float.IsNaN(_headingY) ? FacingX : _headingX;

        public float HeadingY => float.IsNaN(_headingX) || float.IsNaN(_headingY) ? FacingY : _headingY;

        /// <summary>Current vertical aim in radians (positive = up); NaN when unknown.</summary>
        public float AimPitch { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        /// <summary>
        /// Where the player looks, on the ground: the view. On a horse it is not where
        /// they go (<see cref="HeadingX"/>); directions are spoken from the heading.
        /// </summary>
        public float FacingX { get; }

        public float FacingY { get; }

        /// <summary>Eye height in world space; falls back to Z when the game side didn't supply it.</summary>
        public float EyeZ => float.IsNaN(_eyeZ) ? Z : _eyeZ;
    }

    /// <summary>
    /// Where the next stretch of the way to the selected target leads, as read on one tick
    /// (round 108, for the path beacon): the point the path key would turn to at that
    /// moment. Made by <c>MissionNavigator.TryReadCourse</c>; nothing in it is kept.
    /// </summary>
    public readonly struct NavCourse
    {
        public NavCourse(
            NavPlayerState player, string targetId, string targetName,
            float x, float y, float z, bool isLastStretch, bool arrived)
        {
            Player = player;
            TargetId = targetId;
            TargetName = targetName;
            X = x;
            Y = y;
            Z = z;
            IsLastStretch = isLastStretch;
            Arrived = arrived;
        }

        /// <summary>The pose the course was read with.</summary>
        public NavPlayerState Player { get; }

        public string TargetId { get; }

        public string TargetName { get; }

        /// <summary>The point: the walking path's next corner, or its end.</summary>
        public float X { get; }

        public float Y { get; }

        /// <summary>
        /// The point's height. A corner of the path has none of its own and carries the
        /// player's, so it is said level; the last stretch carries the target's.
        /// </summary>
        public float Z { get; }

        /// <summary>True when the point is the end of the way: the target itself, or where the path to it ends.</summary>
        public bool IsLastStretch { get; }

        /// <summary>True from where the navigator says "Reached" until it would say it again.</summary>
        public bool Arrived { get; }
    }

    /// <summary>
    /// What is around the player as read on one tick (round 111, for the sweep):
    /// everything the bracket lists hold, or one category of it, nearest first, with the
    /// pose it was read with. Made by <c>MissionNavigator.TryReadSurroundings</c>; nothing
    /// in it is kept.
    /// </summary>
    public readonly struct NavSurroundings
    {
        public NavSurroundings(NavPlayerState player, IReadOnlyList<NavTarget> things)
        {
            Player = player;
            Things = things;
        }

        /// <summary>The pose the things were read with.</summary>
        public NavPlayerState Player { get; }

        public IReadOnlyList<NavTarget> Things { get; }
    }

    /// <summary>
    /// A target as a bare place (round 144, for pulses): which one it is, its kind and
    /// where it stands. No name and nothing else that costs a read of the game: what
    /// sounds by itself is read many times a second and never speaks. Made afresh at
    /// every read; nothing in it is kept.
    /// </summary>
    public readonly struct NavSpot
    {
        public NavSpot(string id, string kind, float x, float y, float z)
        {
            Id = id;
            Kind = kind;
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>The target's identity: the same as its <see cref="NavTarget.Id"/>.</summary>
        public string Id { get; }

        /// <summary>What it is to the player: the same as its <see cref="NavTarget.Kind"/>.</summary>
        public string Kind { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }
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

    /// <summary>
    /// A source that says beforehand of which kinds its targets can be (round 144).
    /// A read that wants none of them passes the source by and saves its work: a look
    /// for people does not scan the scene for doors. A source that does not say is
    /// always asked.
    /// </summary>
    public interface INavTargetKinds
    {
        /// <summary>Every kind (<see cref="NavTarget.Kind"/>) a target of this source can be of. A target never is of another.</summary>
        IReadOnlyList<string> Kinds { get; }
    }

    /// <summary>
    /// A source that can also give its targets as bare places (round 144): the same
    /// targets as <see cref="IMissionNavTargetSource.Collect"/>, with the same
    /// identities, kinds and places, and without what costs more to read. A source
    /// without this is asked for whole targets, which is right and slower.
    /// </summary>
    public interface IMissionNavSpotSource
    {
        /// <summary>Every target as a bare place, as it stands now.</summary>
        void CollectSpots(List<NavSpot> into);

        /// <summary>The targets with these identities as bare places, as they stand now: those that are still there.</summary>
        void FindSpots(IReadOnlyList<string> ids, List<NavSpot> into);
    }
}
