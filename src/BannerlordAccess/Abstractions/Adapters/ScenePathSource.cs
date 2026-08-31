using System;
using System.Collections.Generic;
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
    public sealed class ScenePathSource : IMissionPathSource
    {
        private readonly Func<Scene?> _scene;

        public ScenePathSource(Func<Scene?> scene)
        {
            _scene = scene;
        }

        public IReadOnlyList<(float X, float Y)>? GetPathCorners(
            float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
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
                    startFace, endFace, start.AsVec2, end.AsVec2, 0f, path, null)
                || path.Size <= 0)
            {
                return null;
            }

            var corners = new List<(float X, float Y)>(path.Size);
            var origin = new Vec2(fromX, fromY);
            for (int i = 0; i < path.Size; i++)
            {
                Vec2 point = path.PathPoints[i];
                if (i == 0 && point.Distance(origin) < 0.5f)
                {
                    continue; // the first point is the start position itself (verified idiom)
                }

                corners.Add((point.x, point.y));
            }

            return corners;
        }
    }
}
