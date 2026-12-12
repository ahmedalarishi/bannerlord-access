using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// Walkable paths over the current mission's navigation mesh — the same pathfinding
    /// the game's own NPCs use (Scene.GetPathBetweenAIFaces, verified v1.4.8: the
    /// settlement flee behavior's exact idiom). Implementations must re-query the game
    /// live on every call; paths are never cached.
    /// </summary>
    public interface IMissionPathSource
    {
        /// <summary>
        /// The corner points of the walkable path between two mission positions, in walk
        /// order, excluding the start position — the last corner is the destination.
        /// Null when no path exists on the mesh (or navigation is unavailable); empty
        /// when start and destination share a spot.
        /// </summary>
        IReadOnlyList<(float X, float Y)>? GetPathCorners(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ);
    }

    /// <summary>
    /// The game's path as the game gives it, for a body of a given width: what the
    /// measurement of round 121 asks (<see cref="Services.PathWidthNote"/>). Live on every
    /// call, like the guidance's own question above.
    /// </summary>
    public interface IPathPointSource
    {
        /// <summary>
        /// Every point of the path, the first one included wherever it lies. Null when the
        /// game finds no path for a body this wide.
        /// </summary>
        /// <param name="bodyRadius">Half the body's width in meters. Zero is a body without width.</param>
        IReadOnlyList<(float X, float Y)>? GetPathPoints(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ, float bodyRadius);

        /// <summary>
        /// The same question once more, answered with what the game said at each step,
        /// for the log where there was no path (round 129).
        /// </summary>
        PathAnswer AskAgain(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ, float bodyRadius);
    }

    /// <summary>
    /// What the game answered at each step of a question for a path (round 129). In one
    /// session's log the mod found no way to a fighter one meter off, and the log could
    /// not say which of the game's answers that was: no mesh at one of the two places, or
    /// no way between them.
    /// </summary>
    public readonly struct PathAnswer
    {
        public PathAnswer(bool hasScene, bool startOnMesh, bool targetOnMesh, bool onOneFace, bool gameSaidYes, int points)
            : this(hasScene, startOnMesh, targetOnMesh, onOneFace, gameSaidYes, points, false, null, null, null)
        {
        }

        private PathAnswer(
            bool hasScene, bool startOnMesh, bool targetOnMesh, bool onOneFace, bool gameSaidYes, int points,
            bool facesAsked, FaceNote? startFace, FaceNote? targetFace, BodysOwnAnswer? bodysOwn)
        {
            HasScene = hasScene;
            StartOnMesh = startOnMesh;
            TargetOnMesh = targetOnMesh;
            OnOneFace = onOneFace;
            GameSaidYes = gameSaidYes;
            Points = points;
            FacesAsked = facesAsked;
            StartFace = startFace;
            TargetFace = targetFace;
            BodysOwn = bodysOwn;
        }

        /// <summary>
        /// The same answer, with where the two faces lie (round 145). Null is a face the
        /// game gave no record of.
        /// </summary>
        public PathAnswer WithFaces(FaceNote? start, FaceNote? target)
        {
            return new PathAnswer(HasScene, StartOnMesh, TargetOnMesh, OnOneFace, GameSaidYes, Points, true, start, target, BodysOwn);
        }

        /// <summary>The same answer, with what the game said from the body's own place (round 145).</summary>
        public PathAnswer WithTheBodysOwn(BodysOwnAnswer? bodysOwn)
        {
            return new PathAnswer(
                HasScene, StartOnMesh, TargetOnMesh, OnOneFace, GameSaidYes, Points, FacesAsked, StartFace, TargetFace, bodysOwn);
        }

        /// <summary>Whether there was a scene to ask at all.</summary>
        public bool HasScene { get; }

        /// <summary>Whether the game named a face of its mesh for the place the way starts at.</summary>
        public bool StartOnMesh { get; }

        /// <summary>Whether the game named a face of its mesh for the place the way leads to.</summary>
        public bool TargetOnMesh { get; }

        /// <summary>Whether the two places lie on one and the same face.</summary>
        public bool OnOneFace { get; }

        /// <summary>What the game's path search returned.</summary>
        public bool GameSaidYes { get; }

        /// <summary>How many points the game's path search filled in.</summary>
        public int Points { get; }

        /// <summary>Whether the game was asked where the two faces lie.</summary>
        public bool FacesAsked { get; }

        /// <summary>Where the face lies that the game named for the start. Null where it was not asked or the game gave no record of it.</summary>
        public FaceNote? StartFace { get; }

        /// <summary>Where the face lies that the game named for the target. Null as for the start.</summary>
        public FaceNote? TargetFace { get; }

        /// <summary>What the game said from the body's own place. Null where it was not asked: no body to ask about.</summary>
        public BodysOwnAnswer? BodysOwn { get; }
    }

    /// <summary>
    /// Where a face of the game's mesh lies (round 145). In one session's log the game
    /// found no way from a spot at an arena's edge, "between two faces", to enemies it
    /// had found ways to from a meter beside it. Read outside the game, that arena's mesh
    /// has two parts, the floor and a platform seven meters above it, and the spot lies
    /// over no face of the floor, closer on the flat to the platform's edge than to the
    /// floor's. Whether the game then names the platform's face for the start is what
    /// these two numbers say.
    /// </summary>
    public readonly struct FaceNote
    {
        public FaceNote(int island, float middleAbove)
        {
            Island = island;
            MiddleAbove = middleAbove;
        }

        /// <summary>
        /// The game's own number for the island of the mesh that the face is on. On the
        /// campaign map the game moves a party to its next place only where that lies
        /// on the island the party is on (read from the game's code, v1.5.7:
        /// MobileParty). What the number is in a scene, the first such line shows.
        /// </summary>
        public int Island { get; }

        /// <summary>How far the face's middle lies above the body it was named for, in meters. Below it, the number is negative.</summary>
        public float MiddleAbove { get; }
    }

    /// <summary>
    /// What the game said when the way was asked from the body's own place in the scene,
    /// as the game keeps it, and not from the three numbers the mod read (round 145).
    /// That is how the game asks for its own people (read from the game's code, v1.5.7:
    /// FleeBehavior hands on the agent's own world position). Where this finds a way and
    /// the mod's question finds none, the mod should ask as the game does.
    /// </summary>
    public readonly struct BodysOwnAnswer
    {
        public BodysOwnAnswer(FaceNote? face, bool hasFace, bool gameSaidYes, int points)
        {
            Face = face;
            HasFace = hasFace;
            GameSaidYes = gameSaidYes;
            Points = points;
        }

        /// <summary>Whether the game named a face for the body's own place.</summary>
        public bool HasFace { get; }

        /// <summary>Where that face lies. Null where there is none, or the game gave no record of it.</summary>
        public FaceNote? Face { get; }

        /// <summary>What the game's path search returned from there.</summary>
        public bool GameSaidYes { get; }

        /// <summary>How many points it filled in.</summary>
        public int Points { get; }
    }
}
