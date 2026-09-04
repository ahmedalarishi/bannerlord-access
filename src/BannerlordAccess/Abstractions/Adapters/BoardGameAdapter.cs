using System;
using System.Collections;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// A live snapshot of a tavern board: every pawn with its tile, the board's extent,
    /// and the tile objects needed to commit a move back into the game.
    /// </summary>
    public sealed class BoardSnapshot
    {
        public BoardSnapshot(List<BoardPawn> pawns, int width, int height, bool oneDimensional, Dictionary<object, (int X, int Y)> tiles)
        {
            Pawns = pawns;
            Width = width;
            Height = height;
            OneDimensional = oneDimensional;
            Tiles = tiles;
        }

        public List<BoardPawn> Pawns { get; }

        public int Width { get; }

        public int Height { get; }

        public bool OneDimensional { get; }

        /// <summary>Tile object → coordinates, for naming the goal tiles of a pawn's valid moves.</summary>
        public Dictionary<object, (int X, int Y)> Tiles { get; }

        public (int X, int Y) Locate(object tile) =>
            Tiles.TryGetValue(tile, out (int X, int Y) at) ? at : (-1, -1);
    }

    /// <summary>
    /// Reads and drives the game's board games (SandBox.BoardGames, decompile-verified
    /// v1.4.8) through reflection — the mod references no SandBox type. The logic is the
    /// mission's MissionBoardGameLogic; its Board exposes Tiles (PawnOnTile fields, X/Y on
    /// Tile2D, X on Tile1D), PlayerOneUnits (the player) and PlayerTwoUnits (the host),
    /// the public CalculateValidMoves(pawn), and the protected SelectedUnit setter +
    /// MovePawnToTile(pawn, tile, instant, message) that BOTH the mouse handler and the
    /// AI run to make a move — the sequence mirrored here verbatim. Every call re-reads
    /// the live objects.
    /// </summary>
    public sealed class BoardGameAdapter
    {
        private const string LogicTypeName = "MissionBoardGameLogic";

        private readonly LogService _log;
        private readonly Func<object?> _findLogic;

        public BoardGameAdapter(LogService log)
            : this(log, null)
        {
        }

        /// <param name="findLogic">
        /// Where the board-game logic comes from; null means the running mission. The
        /// offline tests hand in a fake logic object here, so every read and the move
        /// commit run through the real reflection code against plain objects.
        /// </param>
        public BoardGameAdapter(LogService log, Func<object?>? findLogic)
        {
            _log = log;
            _findLogic = findLogic ?? FindLogicInMission;
        }

        /// <summary>The mission's board-game logic behavior, or null outside a board game mission.</summary>
        public object? FindLogic() => _findLogic();

        private object? FindLogicInMission()
        {
            Mission? mission = Mission.Current;
            if (mission == null)
            {
                return null;
            }

            if (!(ReflectionAccess.ReadProperty<object>(mission, "MissionBehaviors", _log) is IList behaviors))
            {
                return null;
            }

            foreach (object? behavior in behaviors)
            {
                if (behavior != null && behavior.GetType().Name == LogicTypeName)
                {
                    return behavior;
                }
            }

            return null;
        }

        public object? Board(object logic) => ReflectionAccess.ReadProperty<object>(logic, "Board", _log);

        public bool IsGameInProgress(object logic) => ReflectionAccess.ReadProperty<bool>(logic, "IsGameInProgress", _log);

        public int BetAmount(object logic) => ReflectionAccess.ReadProperty<int>(logic, "BetAmount", _log);

        /// <summary>The host's name (OpposingAgent.Name); null before the opponent is seated.</summary>
        public string? OpponentName(object logic) =>
            ReflectionAccess.ReadProperty<string>(logic, "OpposingAgent.Name", _log);

        public bool IsReady(object board) => ReflectionAccess.ReadProperty<bool>(board, "IsReady", _log);

        public bool InPlacementStage(object board) => ReflectionAccess.ReadProperty<bool>(board, "InPreMovementStage", _log);

        /// <summary>The human always plays PlayerOne (BoardGameVM.SwitchTurns, decompile-verified).</summary>
        public bool IsPlayersTurn(object board)
        {
            string turn = ReflectionAccess.ReadProperty<object>(board, "PlayerTurn", _log)?.ToString() ?? string.Empty;
            return turn == "PlayerOne" || turn == "PlayerOneWaiting";
        }

        public BoardSnapshot ReadSnapshot(object board)
        {
            var tiles = new Dictionary<object, (int X, int Y)>();
            var occupancy = new Dictionary<object, (int X, int Y)>();
            int width = 0;
            int height = 0;
            bool oneDimensional = true;
            if (ReflectionAccess.ReadProperty<object>(board, "Tiles", _log) is IList tileList)
            {
                foreach (object? tile in tileList)
                {
                    if (tile == null)
                    {
                        continue;
                    }

                    bool hasY = tile.GetType().GetProperty("Y") != null;
                    int x = ReflectionAccess.ReadProperty<int>(tile, "X", _log);
                    int y = hasY ? ReflectionAccess.ReadProperty<int>(tile, "Y", _log) : 0;
                    oneDimensional &= !hasY;
                    width = Math.Max(width, x + 1);
                    height = Math.Max(height, y + 1);
                    tiles[tile] = (x, y);

                    object? pawnOnTile = ReflectionAccess.ReadProperty<object>(tile, "PawnOnTile", _log);
                    if (pawnOnTile != null)
                    {
                        occupancy[pawnOnTile] = (x, y);
                    }
                }
            }

            var pawns = new List<BoardPawn>();
            AppendSide(board, "PlayerOneUnits", mine: true, occupancy, pawns);
            AppendSide(board, "PlayerTwoUnits", mine: false, occupancy, pawns);
            return new BoardSnapshot(pawns, width, height, oneDimensional, tiles);
        }

        /// <summary>The goal tiles the game itself allows for this pawn right now (empty before a needed dice roll).</summary>
        public List<object> ValidMoveTiles(object board, object pawn)
        {
            var goals = new List<object>();
            if (!ReflectionAccess.TryInvokeCompatibleMethod(board, "CalculateValidMoves", new[] { pawn }, _log, out object? moves)
                || !(moves is IList list))
            {
                return goals;
            }

            foreach (object? move in list)
            {
                object? goal = move == null ? null : ReflectionAccess.ReadProperty<object>(move, "GoalTile", _log);
                if (goal != null)
                {
                    goals.Add(goal);
                }
            }

            return goals;
        }

        /// <summary>
        /// The game's own move sequence: select the pawn (the setter computes valid moves,
        /// plays the select sound and lights the tiles — and the capture checks on arrival
        /// read SelectedUnit), then MovePawnToTile with the mouse handler's defaults.
        /// </summary>
        public bool CommitMove(object board, object pawn, object tile)
        {
            if (!ReflectionAccess.WriteProperty(board, "SelectedUnit", pawn, _log))
            {
                return false;
            }

            return ReflectionAccess.TryInvokeCompatibleMethod(
                board, "MovePawnToTile", new[] { pawn, tile, (object)false, (object)true }, _log, out _);
        }

        /// <summary>Konane's opening: the pawns the game lets you remove (public RemovablePawns list).</summary>
        public List<object> RemovablePawns(object board)
        {
            var pawns = new List<object>();
            if (ReflectionAccess.ReadProperty<object>(board, "RemovablePawns", _log) is IList list)
            {
                foreach (object? pawn in list)
                {
                    if (pawn != null)
                    {
                        pawns.Add(pawn);
                    }
                }
            }

            return pawns;
        }

        /// <summary>Konane's removal click, verbatim: SetPawnCaptured, unfocus, EndTurn (decompile-verified).</summary>
        public bool RemovePawn(object board, object pawn)
        {
            if (!ReflectionAccess.TryInvokeCompatibleMethod(board, "SetPawnCaptured", new[] { pawn, (object)false }, _log, out _))
            {
                return false;
            }

            ReflectionAccess.TryInvokeParameterlessMethod(board, "UnFocusRemovablePawns", _log);
            return ReflectionAccess.InvokeParameterlessMethod(board, "EndTurn", _log);
        }

        private void AppendSide(object board, string listProperty, bool mine, Dictionary<object, (int X, int Y)> occupancy, List<BoardPawn> pawns)
        {
            if (!(ReflectionAccess.ReadProperty<object>(board, listProperty, _log) is IList units))
            {
                return;
            }

            int index = 0;
            foreach (object? pawn in units)
            {
                if (pawn == null)
                {
                    index++;
                    continue;
                }

                bool captured = ReflectionAccess.ReadProperty<bool>(pawn, "Captured", _log);
                (int X, int Y) at = occupancy.TryGetValue(pawn, out (int X, int Y) found) ? found : (-1, -1);
                pawns.Add(new BoardPawn(index, mine, at.X, at.Y, captured, pawn));
                index++;
            }
        }
    }
}
