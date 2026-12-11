using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What the board game screen asks of the game beyond its view model (round 142, step 8 of
    /// docs/PLAN-2026-12.md): the board of the scene's game at a tavern's table, what stands on
    /// it, the squares the game allows a pawn, and the game's own calls that move a pawn, place
    /// one or take one off. The game's side reads the scene's board through reflection; the
    /// tests hand that same reading a board of plain objects.
    /// </summary>
    public interface IBoardGame
    {
        /// <summary>The board of the scene's board game; null where no board game runs.</summary>
        object? FindBoard();

        /// <summary>The board's own flag that it is ready; while it is down, Space says the board is not ready yet.</summary>
        bool IsReady(object board);

        /// <summary>Whether the board is in its stage before the moves: pawns to place, or Konane's pawn to take off.</summary>
        bool InPlacementStage(object board);

        /// <summary>Whether the turn is the player's.</summary>
        bool IsPlayersTurn(object board);

        /// <summary>Every pawn with its square, the board's size and its squares, read afresh.</summary>
        BoardSnapshot ReadSnapshot(object board);

        /// <summary>The squares the game itself allows this pawn now: none before a roll of the dice it waits for.</summary>
        List<object> ValidMoveTiles(object board, object pawn);

        /// <summary>Moves or places a pawn on a square, the way the game's own click does; false where that failed.</summary>
        bool CommitMove(object board, object pawn, object tile);

        /// <summary>The pawns the game lets the player take off in Konane's opening; none on another board.</summary>
        List<object> RemovablePawns(object board);

        /// <summary>Takes a pawn off, the way the game's own click does; false where that failed.</summary>
        bool RemovePawn(object board, object pawn);
    }
}
