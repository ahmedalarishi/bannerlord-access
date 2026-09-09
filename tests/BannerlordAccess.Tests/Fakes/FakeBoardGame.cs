using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The shape of the game's board (SandBox.BoardGames.BoardGameBase, decompile-verified)
    /// as plain objects: tiles with X, Y and PawnOnTile, the two unit lists, the ready and
    /// placement flags, PlayerTurn, the SelectedUnit setter, CalculateValidMoves,
    /// MovePawnToTile and the Konane removal trio. The adapter reads all of it by
    /// reflection, so these fakes exercise the real reading and move-commit code.
    /// </summary>
    public sealed class FakeTile
    {
        public FakeTile(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public object? PawnOnTile { get; set; }
    }

    public sealed class FakePawn
    {
        public FakePawn(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public bool Captured { get; set; }
    }

    public sealed class FakeMove
    {
        public FakeMove(FakePawn unit, FakeTile goalTile)
        {
            Unit = unit;
            GoalTile = goalTile;
        }

        public FakePawn Unit { get; }

        public FakeTile GoalTile { get; }
    }

    public sealed class FakeBoard
    {
        public FakeBoard(int width, int height)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Tiles.Add(new FakeTile(x, y));
                }
            }
        }

        public List<FakeTile> Tiles { get; } = new List<FakeTile>();

        public List<FakePawn> PlayerOneUnits { get; } = new List<FakePawn>();

        public List<FakePawn> PlayerTwoUnits { get; } = new List<FakePawn>();

        public bool IsReady { get; set; } = true;

        public bool InPreMovementStage { get; set; }

        /// <summary>The game's enum reads "PlayerOne"/"PlayerOneWaiting" on the human's turn.</summary>
        public string PlayerTurn { get; set; } = "PlayerOne";

        public object? SelectedUnit { get; set; }

        public Dictionary<FakePawn, List<FakeTile>> Moves { get; } = new Dictionary<FakePawn, List<FakeTile>>();

        public List<object> RemovablePawns { get; } = new List<object>();

        public List<(FakePawn Pawn, FakeTile Tile)> Committed { get; } = new List<(FakePawn, FakeTile)>();

        public int EndedTurns { get; private set; }

        public FakeTile TileAt(int x, int y) => Tiles.First(t => t.X == x && t.Y == y);

        public FakePawn Place(FakePawn pawn, bool mine, int x, int y)
        {
            (mine ? PlayerOneUnits : PlayerTwoUnits).Add(pawn);
            TileAt(x, y).PawnOnTile = pawn;
            return pawn;
        }

        public List<FakeMove> CalculateValidMoves(FakePawn pawn)
        {
            return Moves.TryGetValue(pawn, out List<FakeTile> goals)
                ? goals.Select(goal => new FakeMove(pawn, goal)).ToList()
                : new List<FakeMove>();
        }

        public void MovePawnToTile(FakePawn pawn, FakeTile tile, bool instant, bool message)
        {
            Committed.Add((pawn, tile));
            FakeTile? from = Tiles.FirstOrDefault(t => ReferenceEquals(t.PawnOnTile, pawn));
            if (from != null)
            {
                from.PawnOnTile = null;
            }

            tile.PawnOnTile = pawn;
        }

        public void SetPawnCaptured(FakePawn pawn, bool fake)
        {
            pawn.Captured = true;
            FakeTile? at = Tiles.FirstOrDefault(t => ReferenceEquals(t.PawnOnTile, pawn));
            if (at != null)
            {
                at.PawnOnTile = null;
            }
        }

        public void UnFocusRemovablePawns()
        {
        }

        public void EndTurn() => EndedTurns++;
    }

    /// <summary>Mu Torere's tile, matched by NAME like the game's TileMuTorere: X only, with the ring neighbours (0 = the centre).</summary>
    public sealed class TileMuTorere
    {
        public TileMuTorere(int x, int xLeft, int xRight)
        {
            X = x;
            XLeftTile = xLeft;
            XRightTile = xRight;
        }

        public int X { get; }

        public int XLeftTile { get; }

        public int XRightTile { get; }

        public object? PawnOnTile { get; set; }
    }

    public sealed class FakeMuTorereMove
    {
        public FakeMuTorereMove(FakePawn unit, TileMuTorere goalTile)
        {
            Unit = unit;
            GoalTile = goalTile;
        }

        public FakePawn Unit { get; }

        public TileMuTorere GoalTile { get; }
    }

    /// <summary>The star board with the game's own layout: tile 0 the centre, tiles 1 to 8 the ring.</summary>
    public sealed class FakeMuTorereBoard
    {
        public FakeMuTorereBoard()
        {
            Tiles.Add(new TileMuTorere(0, -1, -1));
            for (int x = 1; x <= 8; x++)
            {
                Tiles.Add(new TileMuTorere(x, x == 1 ? 8 : x - 1, x == 8 ? 1 : x + 1));
            }
        }

        public List<TileMuTorere> Tiles { get; } = new List<TileMuTorere>();

        public List<FakePawn> PlayerOneUnits { get; } = new List<FakePawn>();

        public List<FakePawn> PlayerTwoUnits { get; } = new List<FakePawn>();

        public bool IsReady { get; set; } = true;

        public bool InPreMovementStage { get; set; }

        public string PlayerTurn { get; set; } = "PlayerOne";

        public object? SelectedUnit { get; set; }

        public Dictionary<FakePawn, List<TileMuTorere>> Moves { get; } = new Dictionary<FakePawn, List<TileMuTorere>>();

        public List<object> RemovablePawns { get; } = new List<object>();

        public List<(FakePawn Pawn, TileMuTorere Tile)> Committed { get; } = new List<(FakePawn, TileMuTorere)>();

        public FakePawn Place(FakePawn pawn, bool mine, int tile)
        {
            (mine ? PlayerOneUnits : PlayerTwoUnits).Add(pawn);
            Tiles[tile].PawnOnTile = pawn;
            return pawn;
        }

        public List<FakeMuTorereMove> CalculateValidMoves(FakePawn pawn)
        {
            return Moves.TryGetValue(pawn, out List<TileMuTorere> goals)
                ? goals.Select(goal => new FakeMuTorereMove(pawn, goal)).ToList()
                : new List<FakeMuTorereMove>();
        }

        public void MovePawnToTile(FakePawn pawn, TileMuTorere tile, bool instant, bool message)
        {
            Committed.Add((pawn, tile));
            TileMuTorere? from = Tiles.FirstOrDefault(t => ReferenceEquals(t.PawnOnTile, pawn));
            if (from != null)
            {
                from.PawnOnTile = null;
            }

            tile.PawnOnTile = pawn;
        }

        public void SetPawnCaptured(FakePawn pawn, bool fake)
        {
        }

        public void UnFocusRemovablePawns()
        {
        }

        public void EndTurn()
        {
        }
    }

    public sealed class FakeBoardLogic
    {
        public FakeBoardLogic(object board)
        {
            Board = board;
        }

        public object Board { get; }

        public bool IsGameInProgress => true;

        public int BetAmount => 50;

        public object? OpposingAgent => null;
    }

    public sealed class FakeBoardGameViewModel
    {
        public string TurnOwnerText { get; set; } = "Your Turn";

        public string BoardGameType { get; set; } = "Tablut";

        public bool IsGameUsingDice { get; set; }

        public bool CanRoll { get; set; }

        public string DiceResult { get; set; } = "-";

        public string RollDiceText { get; set; } = "Roll the dice";

        public int Rolls { get; private set; }

        public int Forfeits { get; private set; }

        public void ExecuteRoll() => Rolls++;

        public void ExecuteForfeit() => Forfeits++;
    }
}
