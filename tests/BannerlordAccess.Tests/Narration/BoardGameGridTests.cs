using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The board as a grid (round 78, user design) over a fake board read through the
    /// real adapter: cells describe what stands on them, Space on your pawn selects it
    /// and names its moves, Space on a marked square moves there through the game's own
    /// select-then-move path, wrong squares refuse and keep the selection, placement
    /// stages place, Konane's opening removes, and Enter rolls the dice in dice games.
    /// </summary>
    public class BoardGameGridTests
    {
        private readonly FakeBoard _board = new FakeBoard(3, 3);
        private readonly FakeBoardGameViewModel _viewModel = new FakeBoardGameViewModel();
        private readonly LogService _log = new LogService(new FakeLogSink());

        private GridSource Grid()
        {
            var adapter = new BoardGameAdapter(_log, () => new FakeBoardLogic(_board));
            return BoardGameNarration.CreateGrid(_viewModel, _log, adapter);
        }

        private FakePawn MyPawnAtA1WithAMoveToA2()
        {
            FakePawn pawn = _board.Place(new FakePawn("mine"), mine: true, 0, 0);
            _board.Moves[pawn] = new System.Collections.Generic.List<FakeTile> { _board.TileAt(0, 1) };
            return pawn;
        }

        [Fact]
        public void MuTorereReadsAsAThreeByThree_WithTheCentreInTheMiddle()
        {
            // The star board (round 87): tile 0 is the centre, tiles 1 to 8 the ring —
            // spoken as a three-by-three whose perimeter follows the ring.
            var board = new FakeMuTorereBoard();
            FakePawn mine = board.Place(new FakePawn("mine"), mine: true, tile: 1);
            board.Place(new FakePawn("theirs"), mine: false, tile: 8);
            board.Moves[mine] = new System.Collections.Generic.List<TileMuTorere> { board.Tiles[0] };
            var adapter = new BoardGameAdapter(_log, () => new FakeBoardLogic(board));
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, _log, adapter);

            Assert.Equal(3, grid.Width());
            Assert.Equal(3, grid.Height());
            Assert.Equal("A1, your pawn, 1 move", grid.CellText(0, 0));
            Assert.Equal("A2, opponent's pawn", grid.CellText(0, 1));
            Assert.Equal("B2, center, empty", grid.CellText(1, 1));

            Assert.Equal("Selected A1, 1 move: B2.", grid.ActivateCell(0, 0));
            Assert.Equal("B2, center, empty, move here", grid.CellText(1, 1));
            Assert.Equal("Moved to B2.", grid.ActivateCell(1, 1));
            Assert.Same(board.Tiles[0], System.Linq.Enumerable.Single(board.Committed).Tile);
        }

        /// <summary>
        /// Round 94 (the user's go-ahead, from their own game: "Moved to B2." and then
        /// "Opponent's Turn. You moved from A1 to B2."): the turn line no longer repeats
        /// the move Space just announced; the opponent's move still follows.
        /// </summary>
        [Fact]
        public void TheTurnLineLeavesOutTheMoveSpaceAnnounced_AndStillSpeaksTheOpponents()
        {
            MyPawnAtA1WithAMoveToA2();
            FakePawn theirs = _board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            var adapter = new BoardGameAdapter(_log, () => new FakeBoardLogic(_board));
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, _log, adapter);
            Assert.Null(BoardGameNarration.AnnounceLead(_viewModel, _log, adapter, repeatSpokenMoves: false));

            grid.ActivateCell(0, 0);
            Assert.Equal("Moved to A2.", grid.ActivateCell(0, 1));
            Assert.Null(BoardGameNarration.AnnounceLead(_viewModel, _log, adapter, repeatSpokenMoves: false));

            _board.MovePawnToTile(theirs, _board.TileAt(2, 1), instant: true, message: false);
            Assert.Equal(
                "Opponent moved from C3 to C2.",
                BoardGameNarration.AnnounceLead(_viewModel, _log, adapter, repeatSpokenMoves: false));
        }

        /// <summary>The setting that brings the old wording back (settings.txt, BoardGameRepeatsMoves=true).</summary>
        [Fact]
        public void WithTheRepeatSetting_TheTurnLineSaysThePlayersMoveAgain()
        {
            MyPawnAtA1WithAMoveToA2();
            var adapter = new BoardGameAdapter(_log, () => new FakeBoardLogic(_board));
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, _log, adapter);
            BoardGameNarration.AnnounceLead(_viewModel, _log, adapter, repeatSpokenMoves: true);

            grid.ActivateCell(0, 0);
            grid.ActivateCell(0, 1);

            Assert.Equal(
                "You moved from A1 to A2.",
                BoardGameNarration.AnnounceLead(_viewModel, _log, adapter, repeatSpokenMoves: true));
        }

        [Fact]
        public void CellsReadTheLiveBoard()
        {
            MyPawnAtA1WithAMoveToA2();
            _board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            GridSource grid = Grid();

            Assert.Equal(3, grid.Width());
            Assert.Equal(3, grid.Height());
            Assert.Equal("A1, your pawn, 1 move", grid.CellText(0, 0));
            Assert.Equal("A2, empty", grid.CellText(0, 1));
            Assert.Equal("C3, opponent's pawn", grid.CellText(2, 2));
        }

        [Fact]
        public void SpaceSelectsYourPawn_MarksItsMoves_AndSpaceOnAMarkedSquareMovesThere()
        {
            FakePawn pawn = MyPawnAtA1WithAMoveToA2();
            GridSource grid = Grid();

            Assert.Equal("Selected A1, 1 move: A2.", grid.ActivateCell(0, 0));
            Assert.Equal("A1, your pawn, 1 move, selected", grid.CellText(0, 0));
            Assert.Equal("A2, empty, move here", grid.CellText(0, 1));

            Assert.Equal("Moved to A2.", grid.ActivateCell(0, 1));
            Assert.Single(_board.Committed);
            Assert.Same(pawn, _board.Committed[0].Pawn);
            Assert.Same(_board.TileAt(0, 1), _board.Committed[0].Tile);
            Assert.Same(pawn, _board.SelectedUnit);
            Assert.Equal("A1, empty", grid.CellText(0, 0));
        }

        [Fact]
        public void AWrongSquareRefuses_AndKeepsTheSelection()
        {
            MyPawnAtA1WithAMoveToA2();
            GridSource grid = Grid();
            grid.ActivateCell(0, 0);

            Assert.Equal("Not a move for the selected pawn.", grid.ActivateCell(1, 1));
            Assert.Equal("A1, your pawn, 1 move, selected", grid.CellText(0, 0));
            Assert.Equal("Selection cleared.", grid.ActivateCell(0, 0));
            Assert.Equal("A1, your pawn, 1 move", grid.CellText(0, 0));
        }

        [Fact]
        public void EmptySquaresAndTheOpponentsPawnsRefuseHonestly_AndSoDoesTheWrongTurn()
        {
            MyPawnAtA1WithAMoveToA2();
            _board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            GridSource grid = Grid();

            Assert.Equal("Empty square.", grid.ActivateCell(1, 1));
            Assert.Equal("Opponent's pawn.", grid.ActivateCell(2, 2));

            _board.PlayerTurn = "PlayerTwo";
            Assert.Equal("Not your turn.", grid.ActivateCell(0, 0));
        }

        [Fact]
        public void InAPlacementStage_SpaceOnAPlacementSquarePlacesAnOffBoardPawn()
        {
            _board.InPreMovementStage = true;
            var offBoard = new FakePawn("unplaced");
            _board.PlayerOneUnits.Add(offBoard);
            _board.Moves[offBoard] = new System.Collections.Generic.List<FakeTile> { _board.TileAt(1, 1) };
            GridSource grid = Grid();

            Assert.Equal("B2, empty, place here", grid.CellText(1, 1));
            Assert.Equal("Placed a pawn at B2.", grid.ActivateCell(1, 1));
            Assert.Same(offBoard, _board.Committed[0].Pawn);
        }

        [Fact]
        public void KonanesOpening_SpaceOnARemovablePawnRemovesIt()
        {
            _board.InPreMovementStage = true;
            FakePawn theirs = _board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            _board.RemovablePawns.Add(theirs);
            GridSource grid = Grid();

            Assert.Equal("C3, opponent's pawn, removable", grid.CellText(2, 2));
            Assert.Equal("Choose one of the removable pawns.", grid.ActivateCell(1, 1));
            Assert.Equal("Removed the pawn at C3.", grid.ActivateCell(2, 2));
            Assert.True(theirs.Captured);
            Assert.Equal(1, _board.EndedTurns);
        }

        [Fact]
        public void EnterRollsTheDiceInDiceGames_AndFallsThroughElsewhere()
        {
            _viewModel.IsGameUsingDice = true;
            _viewModel.CanRoll = true;
            GridSource grid = Grid();

            Assert.Equal("Rolling.", grid.Enter!());
            Assert.Equal(1, _viewModel.Rolls);
            _viewModel.CanRoll = false;
            Assert.Equal("You cannot roll now.", grid.Enter!());

            _viewModel.IsGameUsingDice = false;
            Assert.Null(Grid().Enter!());
        }
    }
}
