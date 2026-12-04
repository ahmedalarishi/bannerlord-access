using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A tile of the game's boards as the adapter reads it: the pawn on it, which the game keeps
    /// in a public field of TileBase. The three kinds of tile below share it, so one fake board
    /// carries any of them.
    /// </summary>
    public interface IFakeTile
    {
        object? PawnOnTile { get; set; }
    }

    /// <summary>A square of a board with two dimensions, as the game's Tile2D: X, Y and the pawn on it.</summary>
    [StandsFor("SandBox.BoardGames.Tiles.Tile2D")]
    public sealed class FakeTile : IFakeTile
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

    /// <summary>A space of a one-line track, as the game's Tile1D: X alone, and the pawn on it. Puluc's track is made of these.</summary>
    [StandsFor("SandBox.BoardGames.Tiles.Tile1D")]
    public sealed class FakeTrackTile : IFakeTile
    {
        public FakeTrackTile(int x)
        {
            X = x;
        }

        public int X { get; }

        public object? PawnOnTile { get; set; }
    }

    /// <summary>
    /// A point of Mu Torere's star, as the game's TileMuTorere, and named as it is: the adapter
    /// knows the star by that name. X is the point, 0 the centre; a point of the ring has its
    /// neighbours on either side.
    /// </summary>
    [StandsFor("SandBox.BoardGames.Tiles.TileMuTorere")]
    public sealed class TileMuTorere : IFakeTile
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

    /// <summary>A pawn, as the game's PawnBase: whether it was captured. Its name only tells the tests' pawns apart.</summary>
    [StandsFor("SandBox.BoardGames.Pawns.PawnBase")]
    public sealed class FakePawn
    {
        public FakePawn(string name)
        {
            Name = name;
        }

        [OnlyInTheFake]
        public string Name { get; }

        public bool Captured { get; set; }
    }

    /// <summary>A move the game allows, as its Move: the pawn, and the tile it may go to.</summary>
    [StandsFor("SandBox.BoardGames.Move")]
    public sealed class FakeMove
    {
        public FakeMove(FakePawn unit, IFakeTile goalTile)
        {
            Unit = unit;
            GoalTile = goalTile;
        }

        public FakePawn Unit { get; }

        public IFakeTile GoalTile { get; }
    }

    /// <summary>
    /// A board, as the game's BoardGameBase (read from the game's code, v1.5.7): the tiles, the
    /// two sides' pawns (PlayerOneUnits are the player's), whether the board is ready and in its
    /// placing stage, whose turn it is, the SelectedUnit setter, CalculateValidMoves, and
    /// MovePawnToTile, SetPawnCaptured and EndTurn. The adapter reads and drives all of it by
    /// reflection, so these fakes run its real reading and its real move. A board has squares,
    /// as Tablut's, Seega's and Bagh Chal's, or the spaces of a track, as Puluc's; Seega and
    /// Bagh Chal begin with a placing stage. Konane's opening and Mu Torere's star have boards
    /// of their own below.
    /// </summary>
    [StandsFor("SandBox.BoardGames.BoardGameBase")]
    public class FakeBoard
    {
        /// <summary>A board of squares, row by row from the bottom left.</summary>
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

        protected FakeBoard()
        {
        }

        public List<IFakeTile> Tiles { get; } = new List<IFakeTile>();

        public List<FakePawn> PlayerOneUnits { get; } = new List<FakePawn>();

        public List<FakePawn> PlayerTwoUnits { get; } = new List<FakePawn>();

        public bool IsReady { get; set; } = true;

        public bool InPreMovementStage { get; set; }

        /// <summary>The game's enum reads "PlayerOne" or "PlayerOneWaiting" on the player's turn.</summary>
        public string PlayerTurn { get; set; } = "PlayerOne";

        public object? SelectedUnit { get; set; }

        /// <summary>The tiles each pawn may go to, as the game would work them out.</summary>
        [OnlyInTheFake]
        public Dictionary<FakePawn, List<IFakeTile>> Moves { get; } = new Dictionary<FakePawn, List<IFakeTile>>();

        [OnlyInTheFake]
        public List<(FakePawn Pawn, IFakeTile Tile)> Committed { get; } = new List<(FakePawn, IFakeTile)>();

        [OnlyInTheFake]
        public int EndedTurns { get; private set; }

        /// <summary>A one-line track of spaces, as Puluc's.</summary>
        public static FakeBoard Track(int length)
        {
            var board = new FakeBoard();
            for (int x = 0; x < length; x++)
            {
                board.Tiles.Add(new FakeTrackTile(x));
            }

            return board;
        }

        [OnlyInTheFake]
        public FakeTile TileAt(int x, int y) => Tiles.OfType<FakeTile>().First(t => t.X == x && t.Y == y);

        /// <summary>Puts a pawn on a tile, the player's or the opponent's.</summary>
        [OnlyInTheFake]
        public FakePawn Place(FakePawn pawn, bool mine, IFakeTile tile)
        {
            (mine ? PlayerOneUnits : PlayerTwoUnits).Add(pawn);
            tile.PawnOnTile = pawn;
            return pawn;
        }

        [OnlyInTheFake]
        public FakePawn Place(FakePawn pawn, bool mine, int x, int y) => Place(pawn, mine, TileAt(x, y));

        public List<FakeMove> CalculateValidMoves(FakePawn pawn)
        {
            return Moves.TryGetValue(pawn, out List<IFakeTile> goals)
                ? goals.Select(goal => new FakeMove(pawn, goal)).ToList()
                : new List<FakeMove>();
        }

        public void MovePawnToTile(FakePawn pawn, IFakeTile tile, bool instant, bool message)
        {
            Committed.Add((pawn, tile));
            IFakeTile? from = Tiles.FirstOrDefault(t => ReferenceEquals(t.PawnOnTile, pawn));
            if (from != null)
            {
                from.PawnOnTile = null;
            }

            tile.PawnOnTile = pawn;
        }

        public void SetPawnCaptured(FakePawn pawn, bool fake)
        {
            pawn.Captured = true;
            IFakeTile? at = Tiles.FirstOrDefault(t => ReferenceEquals(t.PawnOnTile, pawn));
            if (at != null)
            {
                at.PawnOnTile = null;
            }
        }

        public void EndTurn() => EndedTurns++;
    }

    /// <summary>
    /// Konane's board, as the game's BoardGameKonane: in its opening a pawn comes off the board
    /// before any move. Only Konane has the list of removable pawns, a public field, and the
    /// method that takes their marks away (read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor("SandBox.BoardGames.BoardGameKonane")]
    public sealed class FakeKonaneBoard : FakeBoard
    {
        public List<object> RemovablePawns = new List<object>();

        public FakeKonaneBoard(int width, int height)
            : base(width, height)
        {
        }

        public void UnFocusRemovablePawns()
        {
        }
    }

    /// <summary>
    /// Mu Torere's board, as the game's BoardGameMuTorere: tile 0 the centre, tiles 1 to 8 the
    /// ring, each with its neighbours (InitializeTiles, read from the game's code).
    /// </summary>
    [StandsFor("SandBox.BoardGames.BoardGameMuTorere")]
    public sealed class FakeMuTorereBoard : FakeBoard
    {
        public FakeMuTorereBoard()
        {
            Tiles.Add(new TileMuTorere(0, -1, -1));
            for (int x = 1; x <= 8; x++)
            {
                Tiles.Add(new TileMuTorere(x, x == 1 ? 8 : x - 1, x == 8 ? 1 : x + 1));
            }
        }

        [OnlyInTheFake]
        public FakePawn Place(FakePawn pawn, bool mine, int tile) => Place(pawn, mine, Tiles[tile]);
    }

    /// <summary>The mission's board game logic, as the game's MissionBoardGameLogic: the board, and whether a game is on.</summary>
    [StandsFor("SandBox.BoardGames.MissionLogics.MissionBoardGameLogic")]
    public sealed class FakeBoardLogic
    {
        public FakeBoardLogic(object board)
        {
            Board = board;
        }

        public object Board { get; }

        public bool IsGameInProgress { get; set; } = true;
    }

    /// <summary>
    /// The board game screen, as the game's BoardGameVM (read from the game's code, v1.5.7): the
    /// turn text, the game's type, the dice, the two buttons' texts, the rules, and the roll and
    /// forfeit commands. Its texts are the game's own, on the player's turn of a game without
    /// dice: "Your Turn", "Roll Dice", "Forfeit", and "-" for dice not rolled. The turn text is
    /// not set before the game's first turn.
    /// </summary>
    [StandsFor("SandBox.ViewModelCollection.BoardGame.BoardGameVM")]
    public sealed class FakeBoardGameViewModel
    {
        public string? TurnOwnerText { get; set; } = "Your Turn";

        public string BoardGameType { get; set; } = "Tablut";

        public bool IsGameUsingDice { get; set; }

        public bool CanRoll { get; set; }

        public string DiceResult { get; set; } = "-";

        public string RollDiceText { get; set; } = "Roll Dice";

        public string ForfeitText { get; set; } = "Forfeit";

        public FakeBoardGameInstructions Instructions { get; } = new FakeBoardGameInstructions();

        [OnlyInTheFake]
        public int Rolls { get; private set; }

        [OnlyInTheFake]
        public int Forfeits { get; private set; }

        /// <summary>As the game's: a roll only while one is allowed, and none after it until the turn changes.</summary>
        public void ExecuteRoll()
        {
            if (CanRoll)
            {
                Rolls++;
                CanRoll = false;
            }
        }

        public void ExecuteForfeit() => Forfeits++;
    }

    /// <summary>
    /// The rules, as the game's BoardGameInstructionsVM: its button's text ("How to Play") and its
    /// pages, which the screen shows one at a time. The game shows its first page from the start;
    /// a test that adds pages marks the first one shown, as the game's constructor does.
    /// </summary>
    [StandsFor("SandBox.ViewModelCollection.BoardGame.BoardGameInstructionsVM")]
    public sealed class FakeBoardGameInstructions
    {
        public string InstructionsText { get; set; } = "How to Play";

        public List<FakeBoardGameInstruction> InstructionList { get; } = new List<FakeBoardGameInstruction>();

        /// <summary>As the game's: the next page is shown, if there is one.</summary>
        public void ExecuteShowNext() => Turn(1);

        /// <summary>As the game's: the page before is shown, if there is one.</summary>
        public void ExecuteShowPrevious() => Turn(-1);

        /// <summary>As the game's: the window's Next arrow is greyed out on the last page.</summary>
        public bool IsNextButtonEnabled => Shown >= 0 && Shown < InstructionList.Count - 1;

        /// <summary>As the game's: the window's Previous arrow is greyed out on the first page.</summary>
        public bool IsPreviousButtonEnabled => Shown > 0;

        private int Shown => InstructionList.FindIndex(page => page.IsEnabled);

        private void Turn(int step)
        {
            int shown = InstructionList.FindIndex(page => page.IsEnabled);
            int next = shown + step;
            if (shown < 0 || next < 0 || next >= InstructionList.Count)
            {
                return;
            }

            InstructionList[shown].IsEnabled = false;
            InstructionList[next].IsEnabled = true;
        }
    }

    /// <summary>A page of the rules, as the game's BoardGameInstructionVM: its title, its text, and whether the screen shows it.</summary>
    [StandsFor("SandBox.ViewModelCollection.BoardGame.BoardGameInstructionVM")]
    public sealed class FakeBoardGameInstruction
    {
        public FakeBoardGameInstruction(string titleText, string descriptionText)
        {
            TitleText = titleText;
            DescriptionText = descriptionText;
        }

        public string TitleText { get; }

        public string DescriptionText { get; }

        public bool IsEnabled { get; set; }
    }
}
