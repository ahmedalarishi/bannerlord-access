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
}
