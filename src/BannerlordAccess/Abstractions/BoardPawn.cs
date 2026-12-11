namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One pawn on a tavern board, as read from the game (BoardGameBase.PlayerOneUnits =
    /// the player, PlayerTwoUnits = the host). Off-board pawns (unplaced in a placement
    /// stage, stacked under another in Puluc) carry X = Y = -1.
    /// </summary>
    public sealed class BoardPawn
    {
        public BoardPawn(int index, bool mine, int x, int y, bool captured, object? handle = null)
        {
            Index = index;
            Mine = mine;
            X = x;
            Y = y;
            Captured = captured;
            Handle = handle;
        }

        /// <summary>Position within its side's unit list — stable identity across snapshots.</summary>
        public int Index { get; }

        public bool Mine { get; }

        public int X { get; }

        public int Y { get; }

        public bool Captured { get; }

        public bool OnBoard => !Captured && X >= 0;

        /// <summary>The game's pawn object (null in offline tests).</summary>
        public object? Handle { get; }
    }
}
