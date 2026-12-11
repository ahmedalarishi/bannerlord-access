using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 68: the board-game vocabulary — chess-style tile names on grids, "space N"
    /// on tracks, pawn lines, the whole-board readout and the between-turn diff that
    /// tells the player what the opponent did.
    /// </summary>
    public class BoardGameComposerTests
    {
        [Theory]
        [InlineData(0, 0, false, "A1")]
        [InlineData(2, 3, false, "C4")]
        [InlineData(8, 8, false, "I9")]
        [InlineData(4, 0, true, "space 5")]
        [InlineData(-1, -1, false, "off the board")]
        public void TileNamesAreChessStyleOnGridsAndSpacesOnTracks(int x, int y, bool oneDimensional, string expected)
        {
            Assert.Equal(expected, BoardGameComposer.TileName(x, y, oneDimensional));
        }

        [Theory]
        [InlineData("BaghChal", "Bagh Chal")]
        [InlineData("MuTorere", "Mu Torere")]
        [InlineData("Tablut", "Tablut")]
        [InlineData(null, "Board game")]
        public void GameNamesSplitTheEnumName(string? raw, string expected)
        {
            Assert.Equal(expected, BoardGameComposer.GameName(raw));
        }

        [Fact]
        public void APawnLineNamesItsTileAndMoveCount()
        {
            var pawn = new BoardPawn(0, mine: true, x: 2, y: 3, captured: false);

            Assert.Equal("Pawn at C4, 3 moves", BoardGameComposer.DescribePawn(pawn, 3, placementStage: false, oneDimensional: false));
            Assert.Equal("Pawn at C4, 1 move", BoardGameComposer.DescribePawn(pawn, 1, placementStage: false, oneDimensional: false));
            Assert.Equal("Pawn at C4, no moves", BoardGameComposer.DescribePawn(pawn, 0, placementStage: false, oneDimensional: false));
        }

        [Fact]
        public void AnUnplacedPawnCountsPlacementsDuringThePlacementStage()
        {
            var pawn = new BoardPawn(1, mine: true, x: -1, y: -1, captured: false);

            Assert.Equal("Pawn off the board, 12 placements", BoardGameComposer.DescribePawn(pawn, 12, placementStage: true, oneDimensional: false));
        }

        [Fact]
        public void TheBoardReadsRowByRow()
        {
            var pawns = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 0, y: 0, captured: false),
                new BoardPawn(0, mine: false, x: 4, y: 0, captured: false),
                new BoardPawn(1, mine: false, x: 1, y: 1, captured: true),
            };

            Assert.Equal(
                "Row 1: A1 yours, E1 theirs. Row 2: empty.",
                BoardGameComposer.DescribeBoard(pawns, width: 5, height: 2, oneDimensional: false));
        }

        [Fact]
        public void TheCentreOfAStarBoardSaysSo()
        {
            var occupant = new BoardPawn(0, mine: false, x: 1, y: 1, captured: false);

            Assert.Equal(
                "B2, center, opponent's pawn",
                BoardGameComposer.DescribeCell(
                    1, 1, oneDimensional: false, occupant, moveCount: 0, selected: false,
                    moveTarget: false, placementTarget: false, removable: false, center: true));
            Assert.Equal(
                "Row 1: empty. Row 2: B2 center theirs. Row 3: empty.",
                BoardGameComposer.DescribeBoard(
                    new List<BoardPawn> { occupant }, width: 3, height: 3, oneDimensional: false, center: (1, 1)));
        }

        [Fact]
        public void ATrackReadsSpaceBySpace()
        {
            var pawns = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 0, y: 0, captured: false),
                new BoardPawn(0, mine: false, x: 2, y: 0, captured: false),
            };

            Assert.Equal(
                "space 1 yours, space 3 theirs.",
                BoardGameComposer.DescribeBoard(pawns, width: 4, height: 1, oneDimensional: true));
        }

        [Fact]
        public void TheDiffSpeaksTheOpponentsMove()
        {
            var before = new List<BoardPawn> { new BoardPawn(0, mine: false, x: 1, y: 1, captured: false) };
            var after = new List<BoardPawn> { new BoardPawn(0, mine: false, x: 1, y: 2, captured: false) };

            Assert.Equal("Opponent moved from B2 to B3.", BoardGameComposer.DescribeChanges(before, after, oneDimensional: false));
        }

        [Fact]
        public void TheDiffSpeaksCapturesAndPlacements()
        {
            var before = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 2, y: 2, captured: false),
                new BoardPawn(3, mine: false, x: -1, y: -1, captured: false),
            };
            var after = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: -1, y: -1, captured: true),
                new BoardPawn(3, mine: false, x: 3, y: 3, captured: false),
            };

            Assert.Equal(
                "Your pawn at C3 was captured. Opponent placed a pawn at D4.",
                BoardGameComposer.DescribeChanges(before, after, oneDimensional: false));
        }

        /// <summary>
        /// Round 94 (the user's go-ahead): Space already said "Moved to B1.", so the turn
        /// line that follows leaves that move out; a capture it caused is still news.
        /// </summary>
        [Fact]
        public void AMoveThePlayerAlreadyHeardIsLeftOut_ItsCaptureStays()
        {
            var before = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 0, y: 0, captured: false),
                new BoardPawn(0, mine: false, x: 1, y: 1, captured: false),
            };
            var after = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 1, y: 0, captured: false),
                new BoardPawn(0, mine: false, x: -1, y: -1, captured: true),
            };

            Assert.Equal(
                "Opponent's pawn at B2 was captured.",
                BoardGameComposer.DescribeChanges(before, after, oneDimensional: false, alreadySpoken: (1, 0), out bool seen));
            Assert.True(seen);

            Assert.Equal(
                "You moved from A1 to B1. Opponent's pawn at B2 was captured.",
                BoardGameComposer.DescribeChanges(before, after, oneDimensional: false, alreadySpoken: null, out seen));
            Assert.False(seen);
        }

        [Fact]
        public void APlacementThePlayerAlreadyHeardIsLeftOut_AndNothingElseMeansSilence()
        {
            var before = new List<BoardPawn> { new BoardPawn(2, mine: true, x: -1, y: -1, captured: false) };
            var after = new List<BoardPawn> { new BoardPawn(2, mine: true, x: 2, y: 2, captured: false) };

            Assert.Null(BoardGameComposer.DescribeChanges(before, after, oneDimensional: false, alreadySpoken: (2, 2), out bool seen));
            Assert.True(seen);
        }

        /// <summary>Only the player's own arrival on that very square is left out: the opponent landing elsewhere, or there, is news.</summary>
        [Fact]
        public void OnlyThePlayersOwnArrivalOnThatSquareIsLeftOut()
        {
            var before = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 0, y: 0, captured: false),
                new BoardPawn(0, mine: false, x: 2, y: 2, captured: false),
            };
            var after = new List<BoardPawn>
            {
                new BoardPawn(0, mine: true, x: 0, y: 1, captured: false),
                new BoardPawn(0, mine: false, x: 1, y: 0, captured: false),
            };

            Assert.Equal(
                "You moved from A1 to A2. Opponent moved from C3 to B1.",
                BoardGameComposer.DescribeChanges(before, after, oneDimensional: false, alreadySpoken: (1, 0), out bool seen));
            Assert.False(seen);
        }

        [Fact]
        public void TheDiffIsSilentWhenNothingMoved()
        {
            var pawns = new List<BoardPawn> { new BoardPawn(0, mine: true, x: 0, y: 0, captured: false) };

            Assert.Null(BoardGameComposer.DescribeChanges(pawns, pawns, oneDimensional: false));
        }
    }
}
