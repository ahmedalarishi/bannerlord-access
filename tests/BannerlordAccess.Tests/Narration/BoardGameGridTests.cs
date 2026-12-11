using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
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
    /// The board writes no warning while it does so.
    /// </summary>
    public class BoardGameGridTests : ScreenBuilderTests
    {
        private readonly FakeBoard _board = new FakeBoard(3, 3);
        private readonly FakeBoardGameViewModel _viewModel = new FakeBoardGameViewModel();

        private GridSource Grid() => Grid(_board);

        private GridSource Grid(FakeBoard board)
        {
            var adapter = new BoardGameAdapter(Log, () => new FakeBoardLogic(board));
            return BoardGameNarration.CreateGrid(_viewModel, Log, adapter);
        }

        private FakePawn MyPawnAtA1WithAMoveToA2()
        {
            FakePawn pawn = _board.Place(new FakePawn("mine"), mine: true, 0, 0);
            _board.Moves[pawn] = new List<IFakeTile> { _board.TileAt(0, 1) };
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
            board.Moves[mine] = new List<IFakeTile> { board.Tiles[0] };
            GridSource grid = Grid(board);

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
            var adapter = new BoardGameAdapter(Log, () => new FakeBoardLogic(_board));
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, Log, adapter);
            Assert.Null(BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: false));

            grid.ActivateCell(0, 0);
            Assert.Equal("Moved to A2.", grid.ActivateCell(0, 1));
            Assert.Null(BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: false));

            _board.MovePawnToTile(theirs, _board.TileAt(2, 1), instant: true, message: false);
            Assert.Equal(
                "Opponent moved from C3 to C2.",
                BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: false));
        }

        /// <summary>The setting that brings the old wording back (settings.txt, BoardGameRepeatsMoves=true).</summary>
        [Fact]
        public void WithTheRepeatSetting_TheTurnLineSaysThePlayersMoveAgain()
        {
            MyPawnAtA1WithAMoveToA2();
            var adapter = new BoardGameAdapter(Log, () => new FakeBoardLogic(_board));
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, Log, adapter);
            BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: true);

            grid.ActivateCell(0, 0);
            grid.ActivateCell(0, 1);

            Assert.Equal(
                "You moved from A1 to A2.",
                BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: true));
        }

        /// <summary>
        /// A pawn placed with Space is not told again by the turn line, as a move is not. The
        /// square stands off the diagonal, so that its column and its row cannot stand for each other.
        /// </summary>
        [Fact]
        public void TheTurnLineLeavesOutThePlacementSpaceAnnounced()
        {
            _board.InPreMovementStage = true;
            var offBoard = new FakePawn("unplaced");
            _board.PlayerOneUnits.Add(offBoard);
            _board.Moves[offBoard] = new List<IFakeTile> { _board.TileAt(2, 0) };
            var adapter = new BoardGameAdapter(Log, () => new FakeBoardLogic(_board));
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, Log, adapter);
            Assert.Null(BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: false));

            Assert.Equal("Placed a pawn at C1.", grid.ActivateCell(2, 0));
            Assert.Null(BoardGameNarration.AnnounceLead(_viewModel, Log, adapter, repeatSpokenMoves: false));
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

        /// <summary>After a move the pawn is no longer selected: its new square reads as any pawn of yours.</summary>
        [Fact]
        public void AMoveLetsGoOfTheSelection()
        {
            MyPawnAtA1WithAMoveToA2();
            GridSource grid = Grid();
            grid.ActivateCell(0, 0);
            grid.ActivateCell(0, 1);

            Assert.Equal("A2, your pawn, 1 move", grid.CellText(0, 1));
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

        /// <summary>
        /// Seega and Bagh Chal begin by placing pawns, and only Konane's board has removable
        /// pawns (read from the game's code, v1.5.7). So a board in its placing stage is read
        /// without a warning about a list it does not have.
        /// </summary>
        [Fact]
        public void InAPlacementStage_SpaceOnAPlacementSquarePlacesAnOffBoardPawn()
        {
            _board.InPreMovementStage = true;
            var offBoard = new FakePawn("unplaced");
            _board.PlayerOneUnits.Add(offBoard);
            _board.Moves[offBoard] = new List<IFakeTile> { _board.TileAt(1, 1) };
            GridSource grid = Grid();

            Assert.Equal("A1, empty", grid.CellText(0, 0));
            Assert.Equal("Empty square.", grid.ActivateCell(0, 0));
            Assert.Equal("B2, empty, place here", grid.CellText(1, 1));
            Assert.Equal("Placed a pawn at B2.", grid.ActivateCell(1, 1));
            Assert.Same(offBoard, _board.Committed[0].Pawn);
        }

        [Fact]
        public void KonanesOpening_SpaceOnARemovablePawnRemovesIt()
        {
            var board = new FakeKonaneBoard(3, 3) { InPreMovementStage = true };
            FakePawn theirs = board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            board.RemovablePawns.Add(theirs);
            GridSource grid = Grid(board);

            Assert.Equal("C3, opponent's pawn, removable", grid.CellText(2, 2));
            Assert.Equal("Choose one of the removable pawns.", grid.ActivateCell(1, 1));
            Assert.Equal("Removed the pawn at C3.", grid.ActivateCell(2, 2));
            Assert.True(theirs.Captured);
            Assert.Equal(1, board.EndedTurns);
        }

        /// <summary>In Konane's opening only a removable pawn comes off: Space on another pawn asks for one and takes nothing.</summary>
        [Fact]
        public void KonanesOpening_APawnThatIsNotRemovableStays()
        {
            var board = new FakeKonaneBoard(3, 3) { InPreMovementStage = true };
            FakePawn theirs = board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            FakePawn mine = board.Place(new FakePawn("mine"), mine: true, 0, 0);
            board.RemovablePawns.Add(theirs);
            GridSource grid = Grid(board);

            Assert.Equal("Choose one of the removable pawns.", grid.ActivateCell(0, 0));
            Assert.False(mine.Captured);
            Assert.Equal(0, board.EndedTurns);
        }

        /// <summary>
        /// Outside the placing stage Konane's list of removable pawns is not asked, whatever it
        /// still holds: Space on your pawn selects it, as in any game.
        /// </summary>
        [Fact]
        public void AfterKonanesOpening_SpaceSelectsAsInAnyGame()
        {
            var board = new FakeKonaneBoard(3, 3);
            FakePawn mine = board.Place(new FakePawn("mine"), mine: true, 0, 0);
            board.Moves[mine] = new List<IFakeTile> { board.TileAt(0, 1) };
            board.RemovablePawns.Add(mine);
            GridSource grid = Grid(board);

            Assert.Equal("Selected A1, 1 move: A2.", grid.ActivateCell(0, 0));
            Assert.False(mine.Captured);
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

        [Fact]
        public void WithoutABoard_TheGridSaysSo()
        {
            var adapter = new BoardGameAdapter(Log, () => null);
            GridSource grid = BoardGameNarration.CreateGrid(_viewModel, Log, adapter);

            Assert.Equal(0, grid.Width());
            Assert.Equal(0, grid.Height());
            Assert.Equal("No board found.", grid.CellText(0, 0));
            Assert.Equal("No board game is running.", grid.ActivateCell(0, 0));
        }

        [Fact]
        public void WhileTheBoardIsSetUp_SpaceMovesNothing()
        {
            MyPawnAtA1WithAMoveToA2();
            _board.IsReady = false;

            Assert.Equal("The board is not ready yet.", Grid().ActivateCell(0, 0));
            Assert.Null(_board.SelectedUnit);
        }

        /// <summary>
        /// A pawn of yours without a move says so and is not selected. Space on another of your
        /// pawns while one is selected selects that one instead.
        /// </summary>
        [Fact]
        public void APawnWithoutMovesSaysSo_AndAnotherOfYourPawnsTakesTheSelection()
        {
            MyPawnAtA1WithAMoveToA2();
            FakePawn second = _board.Place(new FakePawn("second"), mine: true, 1, 0);
            _board.Moves[second] = new List<IFakeTile> { _board.TileAt(1, 1) };
            _board.Place(new FakePawn("stuck"), mine: true, 2, 0);
            GridSource grid = Grid();

            Assert.Equal("This pawn has no moves.", grid.ActivateCell(2, 0));
            Assert.Equal("A2, empty", grid.CellText(0, 1));

            grid.ActivateCell(0, 0);
            Assert.Equal("Selected B1, 1 move: B2.", grid.ActivateCell(1, 0));
            Assert.Equal("A1, your pawn, 1 move", grid.CellText(0, 0));
            Assert.Equal("B1, your pawn, 1 move, selected", grid.CellText(1, 0));
            Assert.Equal("B2, empty, move here", grid.CellText(1, 1));
        }

        /// <summary>A pawn with many moves names the first twelve, then counts the rest.</summary>
        [Fact]
        public void APawnNamesItsFirstTwelveMoves_AndCountsTheRest()
        {
            var board = new FakeBoard(4, 4);
            FakePawn pawn = board.Place(new FakePawn("mine"), mine: true, 0, 0);
            board.Moves[pawn] = new List<IFakeTile>(board.Tiles.Skip(1).Take(14));

            Assert.Equal(
                "Selected A1, 14 moves: B1, C1, D1, A2, B2, C2, D2, A3, B3, C3, D3, A4, and 2 more.",
                Grid(board).ActivateCell(0, 0));
        }

        /// <summary>A selected pawn that the opponent captures is no longer selected, and its squares no longer read "move here".</summary>
        [Fact]
        public void ACapturedPawnLosesTheSelection()
        {
            FakePawn pawn = MyPawnAtA1WithAMoveToA2();
            GridSource grid = Grid();
            grid.ActivateCell(0, 0);

            _board.SetPawnCaptured(pawn, fake: false);

            Assert.Equal("A2, empty", grid.CellText(0, 1));
            Assert.Equal("Empty square.", grid.ActivateCell(0, 1));
            Assert.Empty(_board.Committed);
        }

        /// <summary>A one-line track, as Puluc's, reads space by space, and its moves are named the same way.</summary>
        [Fact]
        public void ATrackReadsSpaceBySpace()
        {
            FakeBoard track = FakeBoard.Track(11);
            FakePawn pawn = track.Place(new FakePawn("mine"), mine: true, track.Tiles[0]);
            track.Moves[pawn] = new List<IFakeTile> { track.Tiles[2] };
            track.Place(new FakePawn("theirs"), mine: false, track.Tiles[10]);
            GridSource grid = Grid(track);

            Assert.Equal(11, grid.Width());
            Assert.Equal(1, grid.Height());
            Assert.Equal("space 1, your pawn, 1 move", grid.CellText(0, 0));
            Assert.Equal("space 2, empty", grid.CellText(1, 0));
            Assert.Equal("space 11, opponent's pawn", grid.CellText(10, 0));
            Assert.Equal("Selected space 1, 1 move: space 3.", grid.ActivateCell(0, 0));
            Assert.Equal("Moved to space 3.", grid.ActivateCell(2, 0));
            Assert.Same(track.Tiles[2], track.Committed[0].Tile);
        }
    }
}
