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

        public ScenePathSource(Func<Scene?> scene)
        {
            _scene = scene;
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
            if (!startOnMesh || !targetOnMesh)
            {
                return new PathAnswer(true, startOnMesh, targetOnMesh, onOneFace: false, gameSaidYes: false, points: 0);
            }

            var path = new NavigationPath();
            bool found = scene.GetPathBetweenAIFaces(startFace, endFace, start.AsVec2, end.AsVec2, bodyRadius, path, null);
            return new PathAnswer(true, true, true, startFace == endFace, found, path.Size);
        }
    }
}
