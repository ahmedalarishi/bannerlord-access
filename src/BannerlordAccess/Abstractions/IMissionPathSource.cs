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
        {
            HasScene = hasScene;
            StartOnMesh = startOnMesh;
            TargetOnMesh = targetOnMesh;
            OnOneFace = onOneFace;
            GameSaidYes = gameSaidYes;
            Points = points;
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
    }
}
