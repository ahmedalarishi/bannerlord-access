using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a board cell says under the cursor (round 78): its name, what stands on it,
    /// how many moves your pawn there has, and the live markers — selected, a move
    /// target of the selected pawn, a placement square, a removable pawn.
    /// </summary>
    public class BoardGameCellTests
    {
        private static BoardPawn Mine(int x, int y) => new BoardPawn(0, mine: true, x, y, captured: false);

        private static BoardPawn Theirs(int x, int y) => new BoardPawn(0, mine: false, x, y, captured: false);

        [Fact]
        public void AnEmptyCellNamesItselfAndSaysEmpty()
        {
            Assert.Equal("C4, empty", BoardGameComposer.DescribeCell(2, 3, false, null, 0, false, false, false, false));
            Assert.Equal("space 2, empty", BoardGameComposer.DescribeCell(1, 0, true, null, 0, false, false, false, false));
        }

        [Fact]
        public void YourPawnCarriesItsMoveCount()
        {
            Assert.Equal("C4, your pawn, 3 moves", BoardGameComposer.DescribeCell(2, 3, false, Mine(2, 3), 3, false, false, false, false));
            Assert.Equal("C4, your pawn, 1 move", BoardGameComposer.DescribeCell(2, 3, false, Mine(2, 3), 1, false, false, false, false));
            Assert.Equal("C4, your pawn, no moves", BoardGameComposer.DescribeCell(2, 3, false, Mine(2, 3), 0, false, false, false, false));
        }

        [Fact]
        public void TheOpponentsPawnCarriesNoMoveCount()
        {
            Assert.Equal("E5, opponent's pawn", BoardGameComposer.DescribeCell(4, 4, false, Theirs(4, 4), 0, false, false, false, false));
        }

        [Fact]
        public void TheLiveMarkersFollowTheCell()
        {
            Assert.Equal("C4, your pawn, 3 moves, selected", BoardGameComposer.DescribeCell(2, 3, false, Mine(2, 3), 3, true, false, false, false));
            Assert.Equal("C5, empty, move here", BoardGameComposer.DescribeCell(2, 4, false, null, 0, false, true, false, false));
            Assert.Equal("B2, empty, place here", BoardGameComposer.DescribeCell(1, 1, false, null, 0, false, false, true, false));
            Assert.Equal("E5, opponent's pawn, removable", BoardGameComposer.DescribeCell(4, 4, false, Theirs(4, 4), 0, false, false, false, true));
        }
    }
}
