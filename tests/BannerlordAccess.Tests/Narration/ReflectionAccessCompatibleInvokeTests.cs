using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 68: the board game's MovePawnToTile(PawnBase, TileBase, bool, bool) is a
    /// protected base-class method receiving derived pawns and tiles — exact runtime
    /// type matching finds nothing, assignability must.
    /// </summary>
    public class ReflectionAccessCompatibleInvokeTests
    {
        private class Piece
        {
        }

        private sealed class Knight : Piece
        {
        }

        private class Square
        {
        }

        private sealed class GridSquare : Square
        {
        }

        private abstract class Board
        {
            public int Moves { get; private set; }

            public Piece? LastPiece { get; private set; }

            protected virtual void MovePawnToTile(Piece piece, Square square, bool instant = false, bool message = true)
            {
                Moves++;
                LastPiece = piece;
            }

            private int Secret(int value) => value * 2;
        }

        private sealed class Tablut : Board
        {
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void InvokesAnInheritedProtectedMethodWithDerivedArguments()
        {
            var board = new Tablut();
            var knight = new Knight();

            bool invoked = ReflectionAccess.TryInvokeCompatibleMethod(
                board, "MovePawnToTile", new object?[] { knight, new GridSquare(), false, true }, _log, out _);

            Assert.True(invoked);
            Assert.Equal(1, board.Moves);
            Assert.Same(knight, board.LastPiece);
        }

        [Fact]
        public void ReturnsAPrivateBaseFunctionsResult()
        {
            bool invoked = ReflectionAccess.TryInvokeCompatibleMethod(
                new Tablut(), "Secret", new object?[] { 21 }, _log, out object? result);

            Assert.True(invoked);
            Assert.Equal(42, result);
        }

        [Fact]
        public void ANullArgumentMatchesAReferenceParameter()
        {
            var board = new Tablut();

            bool invoked = ReflectionAccess.TryInvokeCompatibleMethod(
                board, "MovePawnToTile", new object?[] { null, new GridSquare(), false, true }, _log, out _);

            Assert.True(invoked);
            Assert.Null(board.LastPiece);
        }

        [Fact]
        public void ArityAndTypeMismatchesFailLoudly()
        {
            var board = new Tablut();

            Assert.False(ReflectionAccess.TryInvokeCompatibleMethod(
                board, "MovePawnToTile", new object?[] { new Knight(), new GridSquare() }, _log, out _));
            Assert.False(ReflectionAccess.TryInvokeCompatibleMethod(
                board, "MovePawnToTile", new object?[] { new GridSquare(), new Knight(), false, true }, _log, out _));
            Assert.Equal(0, board.Moves);
        }
    }
}
