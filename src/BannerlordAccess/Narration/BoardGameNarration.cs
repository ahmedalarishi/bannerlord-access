using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The tavern board games as a browsable list (round 68): status and dice rows, your
    /// pawns with their live move counts (Right drills into a pawn's moves, Space commits
    /// one through the game's own move path, Left returns), the opponent's pawns, the
    /// rules, and forfeit. Between turns the announce body speaks what changed on the
    /// board — the opponent's move made audible. Everything is re-read from the live
    /// board on every access; only the drill choice and the last snapshot are state,
    /// kept per ViewModel so a new game starts clean.
    /// </summary>
    internal static class BoardGameNarration
    {
        public const string Hint =
            "Up and down browse the board. Right on one of your pawns lists its moves, "
            + "Space makes a move, Left returns to the pawns. Period reads the whole board. "
            + "Escape forfeits the game.";

        private const string NoDice = "-";

        private sealed class State
        {
            /// <summary>The pawn whose moves are listed, or null at the pawn level.</summary>
            public object? DrillPawn;

            /// <summary>The board as last announced, for the between-turn diff.</summary>
            public List<BoardPawn>? LastPawns;
        }

        private sealed class Row
        {
            public Row(
                string text,
                Func<string?>? activateForResult = null,
                Action? activate = null,
                Func<int, string?>? adjust = null)
            {
                Text = text;
                ActivateForResult = activateForResult;
                Activate = activate;
                Adjust = adjust;
            }

            public string Text { get; }

            public Func<string?>? ActivateForResult { get; }

            public Action? Activate { get; }

            public Func<int, string?>? Adjust { get; }
        }

        private static readonly ConditionalWeakTable<object, State> States =
            new ConditionalWeakTable<object, State>();

        /// <summary>
        /// Spoken after the turn text on attach and on every turn or dice change: the
        /// board changes since the last announcement (moves, placements, captures) and
        /// the current dice value. Null when nothing changed and no dice are showing.
        /// </summary>
        public static string? AnnounceBody(object viewModel, LogService log)
        {
            var adapter = new BoardGameAdapter(log);
            object? board = FindBoard(adapter);
            if (board == null)
            {
                return null;
            }

            State state = States.GetOrCreateValue(viewModel);
            BoardSnapshot snapshot = adapter.ReadSnapshot(board);
            string? changes = state.LastPawns == null
                ? null
                : BoardGameComposer.DescribeChanges(state.LastPawns, snapshot.Pawns, snapshot.OneDimensional);
            state.LastPawns = snapshot.Pawns;

            var parts = new List<string>();
            if (changes != null)
            {
                parts.Add(changes);
            }

            string dice = ReflectionAccess.ReadProperty<string>(viewModel, "DiceResult", log) ?? NoDice;
            if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsGameUsingDice", log) && dice != NoDice && dice.Length > 0)
            {
                parts.Add($"Dice {dice}.");
            }

            return parts.Count == 0 ? null : string.Join(" ", parts);
        }

        /// <summary>Period on any row: the whole board, row by row.</summary>
        public static string? Inspect(object viewModel, LogService log)
        {
            var adapter = new BoardGameAdapter(log);
            object? board = FindBoard(adapter);
            if (board == null)
            {
                return "No board found.";
            }

            BoardSnapshot snapshot = adapter.ReadSnapshot(board);
            return BoardGameComposer.DescribeBoard(snapshot.Pawns, snapshot.Width, snapshot.Height, snapshot.OneDimensional);
        }

        public static ListSource CreateSource(object viewModel, LogService log)
        {
            var adapter = new BoardGameAdapter(log);
            State state = States.GetOrCreateValue(viewModel);

            List<Row> BuildRows()
            {
                var rows = new List<Row>();
                object? logic = adapter.FindLogic();
                object? board = logic == null ? null : adapter.Board(logic);
                if (logic == null || board == null)
                {
                    rows.Add(new Row("No board game is running."));
                    return rows;
                }

                rows.Add(new Row(StatusText(viewModel, adapter, logic, log)));
                if (!adapter.IsReady(board))
                {
                    rows.Add(new Row("The board is being set up."));
                    return rows;
                }

                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsGameUsingDice", log))
                {
                    rows.Add(DiceRow(viewModel, log));
                }

                BoardSnapshot snapshot = adapter.ReadSnapshot(board);
                bool placementStage = adapter.InPlacementStage(board);
                List<object> removable = placementStage ? adapter.RemovablePawns(board) : new List<object>();
                if (removable.Count > 0)
                {
                    // Konane's opening: a pawn comes off the board before any moves.
                    AppendRemovalRows(rows, adapter, board, snapshot, removable);
                }
                else if (state.DrillPawn != null)
                {
                    AppendMoveRows(rows, adapter, board, snapshot, state, log);
                }
                else
                {
                    AppendPawnRows(rows, adapter, board, snapshot, state, placementStage);
                }

                foreach (BoardPawn pawn in snapshot.Pawns)
                {
                    if (!pawn.Mine && pawn.OnBoard)
                    {
                        rows.Add(new Row($"Opponent pawn at {BoardGameComposer.TileName(pawn.X, pawn.Y, snapshot.OneDimensional)}"));
                    }
                }

                rows.Add(new Row("How to play", activateForResult: () => Instructions(viewModel, log)));
                rows.Add(new Row("Forfeit the game",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteForfeit", log)));
                return rows;
            }

            return new ListSource(
                count: () => BuildRows().Count,
                textAt: index =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Text : "Unnamed item";
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var rows = BuildRows();
                    if (index >= 0 && index < rows.Count)
                    {
                        rows[index].Activate?.Invoke();
                    }
                },
                itemAt: _ => viewModel,
                adjustAt: (index, direction) =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Adjust?.Invoke(direction) : null;
                },
                activateForResultAt: index =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].ActivateForResult?.Invoke() : null;
                });
        }

        private static object? FindBoard(BoardGameAdapter adapter)
        {
            object? logic = adapter.FindLogic();
            return logic == null ? null : adapter.Board(logic);
        }

        private static string StatusText(object viewModel, BoardGameAdapter adapter, object logic, LogService log)
        {
            string turn = ReflectionAccess.ReadProperty<string>(viewModel, "TurnOwnerText", log) ?? string.Empty;
            string game = BoardGameComposer.GameName(ReflectionAccess.ReadProperty<string>(viewModel, "BoardGameType", log));
            string opponent = adapter.OpponentName(logic) ?? "the host";
            int bet = adapter.BetAmount(logic);
            string stake = bet > 0 ? $"bet {bet} denars" : "no bet";
            string status = $"{game} against {opponent}, {stake}";
            return string.IsNullOrWhiteSpace(turn) ? status : $"{turn.TrimEnd('.')}. {status}";
        }

        private static Row DiceRow(object viewModel, LogService log)
        {
            string label = ReflectionAccess.ReadProperty<string>(viewModel, "RollDiceText", log) ?? "Roll the dice";
            bool canRoll = ReflectionAccess.ReadProperty<bool>(viewModel, "CanRoll", log);
            string dice = ReflectionAccess.ReadProperty<string>(viewModel, "DiceResult", log) ?? NoDice;
            string text = canRoll
                ? $"{label}, needed before you can move"
                : dice == NoDice ? $"{label}, not now" : $"{label}, rolled {dice}";
            return new Row(text, activateForResult: () =>
            {
                if (!ReflectionAccess.ReadProperty<bool>(viewModel, "CanRoll", log))
                {
                    return "You cannot roll now.";
                }

                // The dice value arrives through DiceResult once the animation ends —
                // announced by the property change, not here.
                return ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteRoll", log)
                    ? "Rolling."
                    : "Rolling failed.";
            });
        }

        private static void AppendPawnRows(
            List<Row> rows, BoardGameAdapter adapter, object board, BoardSnapshot snapshot, State state, bool placementStage)
        {
            foreach (BoardPawn pawn in snapshot.Pawns)
            {
                if (!pawn.Mine || pawn.Captured || pawn.Handle == null)
                {
                    continue;
                }

                // Off-board pawns only matter while placing; in play they are gone or stacked.
                if (!pawn.OnBoard && !placementStage)
                {
                    continue;
                }

                object handle = pawn.Handle;
                int moveCount = adapter.ValidMoveTiles(board, handle).Count;
                string text = BoardGameComposer.DescribePawn(pawn, moveCount, placementStage, snapshot.OneDimensional);
                rows.Add(new Row(
                    text,
                    activateForResult: () => "Press Right to list this pawn's moves.",
                    adjust: direction =>
                    {
                        if (direction <= 0)
                        {
                            return null;
                        }

                        int moves = adapter.ValidMoveTiles(board, handle).Count;
                        if (moves == 0)
                        {
                            return "No moves for this pawn.";
                        }

                        state.DrillPawn = handle;
                        return $"{text}. Down lists the moves, Left returns.";
                    }));
            }
        }

        private static void AppendMoveRows(
            List<Row> rows, BoardGameAdapter adapter, object board, BoardSnapshot snapshot, State state, LogService log)
        {
            object pawnHandle = state.DrillPawn!;
            BoardPawn? pawn = null;
            foreach (BoardPawn candidate in snapshot.Pawns)
            {
                if (ReferenceEquals(candidate.Handle, pawnHandle))
                {
                    pawn = candidate;
                    break;
                }
            }

            if (pawn == null || pawn.Captured)
            {
                state.DrillPawn = null;
                rows.Add(new Row("That pawn is gone. Left returns to your pawns.",
                    adjust: direction => direction < 0 ? LeaveDrill(state) : null));
                return;
            }

            string where = pawn.OnBoard
                ? $"the pawn at {BoardGameComposer.TileName(pawn.X, pawn.Y, snapshot.OneDimensional)}"
                : "the pawn off the board";
            rows.Add(new Row($"Moves for {where}. Left returns to your pawns.",
                adjust: direction => direction < 0 ? LeaveDrill(state) : null));

            foreach (object tile in adapter.ValidMoveTiles(board, pawnHandle))
            {
                (int X, int Y) at = snapshot.Locate(tile);
                string tileName = BoardGameComposer.TileName(at.X, at.Y, snapshot.OneDimensional);
                object goal = tile;
                rows.Add(new Row(
                    $"Move to {tileName}",
                    activateForResult: () => Commit(adapter, board, pawnHandle, goal, tileName, state, log),
                    adjust: direction => direction < 0 ? LeaveDrill(state) : null));
            }
        }

        private static string LeaveDrill(State state)
        {
            state.DrillPawn = null;
            return "Your pawns.";
        }

        private static string Commit(
            BoardGameAdapter adapter, object board, object pawn, object tile, string tileName, State state, LogService log)
        {
            if (!adapter.IsReady(board))
            {
                return "The board is not ready yet.";
            }

            if (!adapter.IsPlayersTurn(board))
            {
                return "Not your turn.";
            }

            // Re-validate against the live board: the list was built a keypress ago.
            if (!adapter.ValidMoveTiles(board, pawn).Contains(tile))
            {
                state.DrillPawn = null;
                return "That move is no longer available.";
            }

            if (!adapter.CommitMove(board, pawn, tile))
            {
                return "The move could not be made.";
            }

            state.DrillPawn = null;
            log.Debug($"Board game move committed to {tileName}.");
            return $"Moved to {tileName}.";
        }

        private static void AppendRemovalRows(
            List<Row> rows, BoardGameAdapter adapter, object board, BoardSnapshot snapshot, List<object> removable)
        {
            rows.Add(new Row("Choose a pawn to remove from the board."));
            foreach (object handle in removable)
            {
                BoardPawn? pawn = null;
                foreach (BoardPawn candidate in snapshot.Pawns)
                {
                    if (ReferenceEquals(candidate.Handle, handle))
                    {
                        pawn = candidate;
                        break;
                    }
                }

                if (pawn == null)
                {
                    continue;
                }

                string tileName = BoardGameComposer.TileName(pawn.X, pawn.Y, snapshot.OneDimensional);
                string side = pawn.Mine ? "yours" : "theirs";
                rows.Add(new Row(
                    $"Remove the pawn at {tileName}, {side}",
                    activateForResult: () =>
                    {
                        if (!adapter.IsPlayersTurn(board))
                        {
                            return "Not your turn.";
                        }

                        return adapter.RemovePawn(board, handle)
                            ? $"Removed the pawn at {tileName}."
                            : "The pawn could not be removed.";
                    }));
            }
        }

        private static string Instructions(object viewModel, LogService log)
        {
            var pages = new List<string>();
            if (ReflectionAccess.ReadProperty<object>(viewModel, "Instructions.InstructionList", log) is IList list)
            {
                foreach (object? page in list)
                {
                    if (page == null)
                    {
                        continue;
                    }

                    string title = ReflectionAccess.ReadProperty<string>(page, "TitleText", log) ?? string.Empty;
                    string body = ReflectionAccess.ReadProperty<string>(page, "DescriptionText", log) ?? string.Empty;
                    string text = string.IsNullOrWhiteSpace(title) ? body : $"{title.TrimEnd('.')}. {body}";
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        pages.Add(text.Trim());
                    }
                }
            }

            return pages.Count == 0 ? "No instructions available." : string.Join(" ", pages);
        }
    }
}
