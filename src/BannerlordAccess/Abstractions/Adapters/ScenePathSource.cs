using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Engine;
using TaleWorlds.Library;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Walkable mission paths through the game's own navmesh pathfinder — the exact
    /// call the settlement NPCs make (Scene.GetPathBetweenAIFaces via
    /// WorldPosition.GetNearestNavMesh, verified v1.4.8 FleeBehavior). Every query runs
    /// live against the current scene; nothing is cached.
    /// </summary>
    public sealed class ScenePathSource : IMissionPathSource, IPathPointSource
    {
        private readonly Func<Scene?> _scene;
        private readonly Func<WorldPosition?> _bodysOwnPlace;

        /// <param name="scene">The scene to ask, read anew at every question.</param>
        /// <param name="bodysOwnPlace">
        /// Where the body that walks is, as the game itself keeps it. Read anew at every
        /// question; null where there is no body. Only the log's line asks it.
        /// </param>
        public ScenePathSource(Func<Scene?> scene, Func<WorldPosition?> bodysOwnPlace)
        {
            _scene = scene;
            _bodysOwnPlace = bodysOwnPlace;
        }

        public IReadOnlyList<(float X, float Y)>? GetPathCorners(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
        {
            IReadOnlyList<(float X, float Y)>? points = GetPathPoints(fromX, fromY, fromZ, toX, toY, toZ, bodyRadius: 0f);
            if (points == null)
            {
                return null;
            }

            // The first point is the start position itself (verified idiom).
            bool startsHere = new Vec2(points[0].X, points[0].Y).Distance(new Vec2(fromX, fromY)) < 0.5f;
            return startsHere ? points.Skip(1).ToList() : points;
        }

        public IReadOnlyList<(float X, float Y)>? GetPathPoints(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ, float bodyRadius)
        {
            // Exceptions deliberately propagate: the navigator logs them and keeps the
            // classic straight-line behavior — a broken query must not speak as
            // "no walkable path" (that verdict is reserved for the mesh itself).
            Scene? scene = _scene();
            if (scene == null)
            {
                return null;
            }

            var start = new WorldPosition(scene, new Vec3(fromX, fromY, fromZ));
            var end = new WorldPosition(scene, new Vec3(toX, toY, toZ));
            UIntPtr startFace = start.GetNearestNavMesh();
            UIntPtr endFace = end.GetNearestNavMesh();
            if (startFace == UIntPtr.Zero || endFace == UIntPtr.Zero)
            {
                return null; // off the mesh entirely: no honest route to offer
            }

            var path = new NavigationPath();
            if (!scene.GetPathBetweenAIFaces(
                    startFace, endFace, start.AsVec2, end.AsVec2, bodyRadius, path, null)
                || path.Size <= 0)
            {
                return null;
            }

            var points = new List<(float X, float Y)>(path.Size);
            for (int i = 0; i < path.Size; i++)
            {
                points.Add((path.PathPoints[i].x, path.PathPoints[i].y));
            }

            return points;
        }

        /// <summary>
        /// The steps of <see cref="GetPathPoints"/> once more, each answer kept: asked only
        /// where that gave no path, for the log's line (round 129).
        ///
        /// Since round 145 with where the two faces lie, and with the same question from
        /// the body's own place. Every call here is one the game makes itself, with a face
        /// that the game named in this same call (read from the game's code, v1.5.7:
        /// LadderQueueManager asks a face's record, MissionPathGenerationLogic a face's
        /// middle, FleeBehavior the way from an agent's own world position).
        /// </summary>
        public PathAnswer AskAgain(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ, float bodyRadius)
        {
            Scene? scene = _scene();
            if (scene == null)
            {
                return new PathAnswer(hasScene: false, startOnMesh: false, targetOnMesh: false, onOneFace: false, gameSaidYes: false, points: 0);
            }

            var start = new WorldPosition(scene, new Vec3(fromX, fromY, fromZ));
            var end = new WorldPosition(scene, new Vec3(toX, toY, toZ));
            UIntPtr startFace = start.GetNearestNavMesh();
            UIntPtr endFace = end.GetNearestNavMesh();
            bool startOnMesh = startFace != UIntPtr.Zero;
            bool targetOnMesh = endFace != UIntPtr.Zero;
            if (!targetOnMesh)
            {
                // No face to look for a way to: the body's own place has nothing to add.
                return new PathAnswer(true, startOnMesh, targetOnMesh, onOneFace: false, gameSaidYes: false, points: 0);
            }

            PathAnswer answer;
            if (!startOnMesh)
            {
                answer = new PathAnswer(true, startOnMesh, targetOnMesh, onOneFace: false, gameSaidYes: false, points: 0);
            }
            else
            {
                var path = new NavigationPath();
                bool found = scene.GetPathBetweenAIFaces(startFace, endFace, start.AsVec2, end.AsVec2, bodyRadius, path, null);
                answer = new PathAnswer(true, true, true, startFace == endFace, found, path.Size)
                    .WithFaces(NoteOf(scene, startFace, fromZ), NoteOf(scene, endFace, toZ));
            }

            return answer.WithTheBodysOwn(FromTheBodysOwnPlace(scene, endFace, end, fromZ, bodyRadius));
        }

        /// <summary>
        /// The way to the same face once more, from the place the game keeps for the body.
        /// Null where there is no body to ask about.
        /// </summary>
        private BodysOwnAnswer? FromTheBodysOwnPlace(Scene scene, UIntPtr endFace, WorldPosition end, float bodyZ, float bodyRadius)
        {
            if (!(_bodysOwnPlace() is WorldPosition place) || !place.IsValid)
            {
                return null;
            }

            UIntPtr face = place.GetNearestNavMesh();
            if (face == UIntPtr.Zero)
            {
                return new BodysOwnAnswer(null, hasFace: false, gameSaidYes: false, points: 0);
            }

            var path = new NavigationPath();
            bool found = scene.GetPathBetweenAIFaces(face, endFace, place.AsVec2, end.AsVec2, bodyRadius, path, null);
            return new BodysOwnAnswer(NoteOf(scene, face, bodyZ), hasFace: true, found, path.Size);
        }

        /// <summary>Where a face lies, by the game's record of it. Null where the game has no record for the face.</summary>
        /// <param name="face">A face the game named in this call. Never zero.</param>
        /// <param name="height">The height its middle is measured from.</param>
        private static FaceNote? NoteOf(Scene scene, UIntPtr face, float height)
        {
            PathFaceRecord record = scene.GetPathFaceRecordFromNavMeshFacePointer(face);
            if (!record.IsValid())
            {
                return null;
            }

            Vec3 middle = Vec3.Zero;
            scene.GetNavMeshCenterPosition(record.FaceIndex, ref middle);
            return new FaceNote(record.FaceIslandIndex, middle.z - height);
        }
    }
}
