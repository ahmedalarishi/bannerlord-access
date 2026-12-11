using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// A live snapshot of a tavern board: every pawn with its tile, the board's extent,
    /// and the tile objects needed to commit a move back into the game.
    /// </summary>
    public sealed class BoardSnapshot
    {
        public BoardSnapshot(
            List<BoardPawn> pawns, int width, int height, bool oneDimensional,
            Dictionary<object, (int X, int Y)> tiles, (int X, int Y)? center = null)
        {
            Pawns = pawns;
            Width = width;
            Height = height;
            OneDimensional = oneDimensional;
            Tiles = tiles;
            Center = center;
        }

        public List<BoardPawn> Pawns { get; }

        public int Width { get; }

        public int Height { get; }

        public bool OneDimensional { get; }

        /// <summary>The centre point of a star board (Mu Torere), spoken as such; null on other boards.</summary>
        public (int X, int Y)? Center { get; }

        /// <summary>Tile object → coordinates, for naming the goal tiles of a pawn's valid moves.</summary>
        public Dictionary<object, (int X, int Y)> Tiles { get; }

        public (int X, int Y) Locate(object tile) =>
            Tiles.TryGetValue(tile, out (int X, int Y) at) ? at : (-1, -1);
    }
}
