using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The tavern board games as a grid (round 78, user design; round 68's list before
    /// it): arrows move over the squares like a chess board — letters left to right,
    /// numbers bottom to top — and every square says what stands on it, so empty
    /// squares are audible and a move can be planned. Space on your own pawn selects it
    /// and names its moves; the squares it can reach then read "move here", and Space
    /// on one commits the move through the game's own select-then-move path. Placement
    /// stages mark "place here", Konane's opening marks "removable". Enter rolls the
    /// dice in dice games. The controls (the turn, the dice, the rules, forfeit) are a
    /// separate list reached with Slash. Between turns the announce body speaks what changed on
    /// the board — the opponent's move made audible. Everything is re-read from the
    /// live board on every access; the selection and the last announced board are the
    /// only state, kept per ViewModel so a new game starts clean.
    /// </summary>
    internal static class BoardGameNarration
    {
        public const string Hint =
            "Arrows move over the board, each square says what is on it. "
            + "Space on your pawn selects it and names its moves, Space on one of those squares makes the move. "
            + "Enter rolls the dice in dice games. Period reads the whole board, Home reads the status. "
            + "Slash switches to the controls: dice, rules, forfeit. Escape forfeits the game.";

        private const string NoDice = "-";
        private const int MaxNamedMoves = 12;

        private sealed class State
        {
            /// <summary>The game pawn Space selected, or null.</summary>
            public object? SelectedPawn;

            /// <summary>The board as last announced, for the between-turn diff.</summary>
            public List<BoardPawn>? LastPawns;

            /// <summary>
            /// The square the player's last Space press moved or placed a pawn on, already
            /// announced ("Moved to B2."): the next turn line leaves that arrival out.
            /// </summary>
            public (int X, int Y)? SpokenMove;
        }

        /// <summary>
        /// The game's own message-log lines for a move, "You move a pawn." and "Your
        /// opponent moves a pawn." (Native module_strings; every board game shows them
        /// through InformationManager.DisplayMessage, decompile-verified v1.5.7). The
        /// mod's own lines say more ("Moved to B2.", "Opponent moved from A2 to A1."), so
        /// the board game screen mutes these two while it is up (round 94, the user's
        /// go-ahead). The dice rolls, captures and Seega's instruction stay.
        /// </summary>
        public static readonly IReadOnlyList<string> MoveMessageTextIds = new[]
        {
            "str_boardgame_move_piece_player",
            "str_boardgame_move_piece_opponent",
        };

        /// <summary>One live read of the board: the game object and its snapshot.</summary>
        private sealed class Live
        {
            public Live(object board, BoardSnapshot snapshot)
            {
                Board = board;
                Snapshot = snapshot;
            }

            public object Board { get; }

            public BoardSnapshot Snapshot { get; }
        }

        private static readonly ConditionalWeakTable<object, State> States =
            new ConditionalWeakTable<object, State>();

        /// <summary>
        /// Spoken before the turn text on every turn or dice change (round 95, the user
        /// ask: the opponent move first, then whose turn it is): the board changes since
        /// the last announcement (moves, placements, captures). Null when nothing changed.
        /// </summary>
        public static string? AnnounceLead(object viewModel, LogService log) =>
            AnnounceLead(viewModel, log, new BoardGameAdapter(log), repeatSpokenMoves: false);

        /// <summary>
        /// The changes as they were worded before round 94: the turn line says the player's
        /// own move again after Space announced it (settings.txt, BoardGameRepeatsMoves).
        /// </summary>
        public static string? AnnounceLeadRepeatingMoves(object viewModel, LogService log) =>
            AnnounceLead(viewModel, log, new BoardGameAdapter(log), repeatSpokenMoves: true);

        internal static string? AnnounceLead(
            object viewModel, LogService log, BoardGameAdapter adapter, bool repeatSpokenMoves)
        {
            object? board = FindBoard(adapter);
            if (board == null)
            {
                return null;
            }

            State state = States.GetOrCreateValue(viewModel);
            BoardSnapshot snapshot = adapter.ReadSnapshot(board);
            string? changes = null;
            if (state.LastPawns != null)
            {
                changes = BoardGameComposer.DescribeChanges(
                    state.LastPawns, snapshot.Pawns, snapshot.OneDimensional,
                    repeatSpokenMoves ? null : state.SpokenMove, out bool spokenSeen);
                if (spokenSeen || repeatSpokenMoves)
                {
                    state.SpokenMove = null;
                }
            }

            state.LastPawns = snapshot.Pawns;
            return changes;
        }

        /// <summary>The dice, after the turn text: the state the turn stands in.</summary>
        public static string? AnnounceBody(object viewModel, LogService log)
        {
            string? rolled = Rolled(viewModel, log);
            return ReflectionAccess.ReadProperty<bool>(viewModel, "IsGameUsingDice", log) && rolled != null
                ? $"Dice {rolled}."
                : null;
        }

        /// <summary>Period: the whole board, row by row.</summary>
        public static string? Inspect(object viewModel, LogService log) =>
            Inspect(viewModel, log, new BoardGameAdapter(log));

        internal static string? Inspect(object viewModel, LogService log, BoardGameAdapter adapter)
        {
            object? board = FindBoard(adapter);
            if (board == null)
            {
                return "No board found.";
            }

            BoardSnapshot snapshot = adapter.ReadSnapshot(board);
            return BoardGameComposer.DescribeBoard(
                snapshot.Pawns, snapshot.Width, snapshot.Height, snapshot.OneDimensional, snapshot.Center);
        }

        /// <summary>The board as a grid over the running mission's game.</summary>
        public static GridSource CreateGrid(object viewModel, LogService log) =>
            CreateGrid(viewModel, log, new BoardGameAdapter(log));

        internal static GridSource CreateGrid(object viewModel, LogService log, BoardGameAdapter adapter)
        {
            State state = States.GetOrCreateValue(viewModel);

            Live? Read()
            {
                object? board = FindBoard(adapter);
                return board == null ? null : new Live(board, adapter.ReadSnapshot(board));
            }

            return new GridSource(
                width: () => Read()?.Snapshot.Width ?? 0,
                height: () => Read()?.Snapshot.Height ?? 0,
                cellText: (x, y) =>
                {
                    Live? live = Read();
                    return live == null ? "No board found." : DescribeCell(adapter, live, state, x, y);
                },
                activateCell: (x, y) =>
                {
                    Live? live = Read();
                    return live == null ? "No board game is running." : ActivateCell(adapter, live, state, x, y, log);
                },
                enter: () => RollDice(viewModel, log));
        }

        /// <summary>The controls behind Slash: the turn, the dice, the rules, forfeit.</summary>
        public static ListSource CreateSource(object viewModel, LogService log) =>
            CreateSource(viewModel, log, new BoardGameAdapter(log));

        /// <summary>
        /// The screen's column, top to bottom (BoardGame prefab, game version 1.5.7): whose turn
        /// it is, once the first turn has begun; in a dice game the roll and Roll Dice; How to
        /// Play; Forfeit. Each in the game's words, the owner's answer to Q38.
        /// </summary>
        internal static ListSource CreateSource(object viewModel, LogService log, BoardGameAdapter adapter)
        {
            return PanelRow.ToSource(() =>
            {
                var rows = new List<PanelRow>();
                if (FindBoard(adapter) == null)
                {
                    rows.Add(new PanelRow(() => "No board game is running.", item: () => viewModel));
                    return rows;
                }

                // The game sets the turn text when the first turn begins (BoardGameVM.Activate).
                if (!string.IsNullOrWhiteSpace(TurnText(viewModel, log)))
                {
                    rows.Add(new PanelRow(() => TurnText(viewModel, log), item: () => viewModel));
                }

                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsGameUsingDice", log))
                {
                    rows.Add(RollRow(viewModel, log));
                    rows.Add(RollDiceRow(viewModel, log));
                }

                rows.Add(new PanelRow(
                    () => ReflectionAccess.ReadProperty<string>(viewModel, "Instructions.InstructionsText", log) ?? "How to Play",
                    adjust: direction => TurnPage(viewModel, direction, log),
                    activateForResult: () => RulesPage(viewModel, withTitle: true, log),
                    item: () => viewModel));
                rows.Add(new PanelRow(
                    () => ReflectionAccess.ReadProperty<string>(viewModel, "ForfeitText", log) ?? "Forfeit",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteForfeit", log),
                    item: () => viewModel));
                return rows;
            });
        }

        private static object? FindBoard(BoardGameAdapter adapter)
        {
            object? logic = adapter.FindLogic();
            return logic == null ? null : adapter.Board(logic);
        }

        private static string DescribeCell(BoardGameAdapter adapter, Live live, State state, int x, int y)
        {
            BoardSnapshot snapshot = live.Snapshot;
            BoardPawn? occupant = PawnAt(snapshot, x, y);
            object? tile = TileAt(snapshot, x, y);
            object? selected = ResolveSelection(state, snapshot);
            bool placement = adapter.InPlacementStage(live.Board);

            int moveCount = occupant != null && occupant.Mine && occupant.Handle != null
                ? adapter.ValidMoveTiles(live.Board, occupant.Handle).Count
                : 0;
            bool isSelected = occupant?.Handle != null && ReferenceEquals(occupant.Handle, selected);
            bool moveTarget = selected != null && tile != null && !isSelected
                && adapter.ValidMoveTiles(live.Board, selected).Contains(tile);
            bool placementTarget = occupant == null && selected == null && placement && tile != null
                && FindPlacer(adapter, live, tile) != null;
            bool removable = occupant?.Handle != null && placement
                && adapter.RemovablePawns(live.Board).Contains(occupant.Handle);
            bool center = snapshot.Center.HasValue && snapshot.Center.Value.X == x && snapshot.Center.Value.Y == y;
            return BoardGameComposer.DescribeCell(
                x, y, snapshot.OneDimensional, occupant, moveCount, isSelected, moveTarget, placementTarget, removable, center);
        }

        private static string ActivateCell(BoardGameAdapter adapter, Live live, State state, int x, int y, LogService log)
        {
            if (!adapter.IsReady(live.Board))
            {
                return "The board is not ready yet.";
            }

            if (!adapter.IsPlayersTurn(live.Board))
            {
                return "Not your turn.";
            }

            BoardSnapshot snapshot = live.Snapshot;
            object? tile = TileAt(snapshot, x, y);
            if (tile == null)
            {
                return "No such square.";
            }

            BoardPawn? occupant = PawnAt(snapshot, x, y);
            string tileName = BoardGameComposer.TileName(x, y, snapshot.OneDimensional);
            bool placement = adapter.InPlacementStage(live.Board);
            if (placement)
            {
                // Konane's opening: a pawn comes off the board before any moves.
                List<object> removable = adapter.RemovablePawns(live.Board);
                if (removable.Count > 0)
                {
                    if (occupant?.Handle != null && removable.Contains(occupant.Handle))
                    {
                        return adapter.RemovePawn(live.Board, occupant.Handle)
                            ? $"Removed the pawn at {tileName}."
                            : "The pawn could not be removed.";
                    }

                    return "Choose one of the removable pawns.";
                }
            }

            object? selected = ResolveSelection(state, snapshot);
            if (selected != null)
            {
                if (occupant?.Handle != null && ReferenceEquals(occupant.Handle, selected))
                {
                    state.SelectedPawn = null;
                    return "Selection cleared.";
                }

                // Re-validate against the live board: the marker was read a keypress ago.
                if (adapter.ValidMoveTiles(live.Board, selected).Contains(tile))
                {
                    if (!adapter.CommitMove(live.Board, selected, tile))
                    {
                        return "The move could not be made.";
                    }

                    state.SelectedPawn = null;
                    state.SpokenMove = (x, y);
                    log.Debug($"Board game move committed to {tileName}.");
                    return $"Moved to {tileName}.";
                }

                if (occupant != null && occupant.Mine && occupant.Handle != null)
                {
                    return Select(adapter, live, state, occupant, tileName);
                }

                return "Not a move for the selected pawn.";
            }

            if (occupant == null)
            {
                if (placement)
                {
                    object? placer = FindPlacer(adapter, live, tile);
                    if (placer != null)
                    {
                        if (!adapter.CommitMove(live.Board, placer, tile))
                        {
                            return "The pawn could not be placed.";
                        }

                        state.SpokenMove = (x, y);
                        log.Debug($"Board game pawn placed at {tileName}.");
                        return $"Placed a pawn at {tileName}.";
                    }
                }

                return "Empty square.";
            }

            if (!occupant.Mine)
            {
                return "Opponent's pawn.";
            }

            return occupant.Handle == null ? "This pawn cannot be selected." : Select(adapter, live, state, occupant, tileName);
        }

        private static string Select(BoardGameAdapter adapter, Live live, State state, BoardPawn pawn, string tileName)
        {
            List<object> goals = adapter.ValidMoveTiles(live.Board, pawn.Handle!);
            if (goals.Count == 0)
            {
                return "This pawn has no moves.";
            }

            state.SelectedPawn = pawn.Handle;
            var names = new List<string>();
            foreach (object goal in goals)
            {
                if (names.Count == MaxNamedMoves)
                {
                    names.Add($"and {goals.Count - MaxNamedMoves} more");
                    break;
                }

                (int X, int Y) at = live.Snapshot.Locate(goal);
                names.Add(BoardGameComposer.TileName(at.X, at.Y, live.Snapshot.OneDimensional));
            }

            string count = goals.Count == 1 ? "1 move" : $"{goals.Count} moves";
            return $"Selected {tileName}, {count}: {string.Join(", ", names)}.";
        }

        /// <summary>The selected pawn while it is still yours and on the board; a captured or vanished one clears the selection.</summary>
        private static object? ResolveSelection(State state, BoardSnapshot snapshot)
        {
            object? selected = state.SelectedPawn;
            if (selected == null)
            {
                return null;
            }

            foreach (BoardPawn pawn in snapshot.Pawns)
            {
                if (ReferenceEquals(pawn.Handle, selected))
                {
                    if (pawn.Mine && !pawn.Captured)
                    {
                        return selected;
                    }

                    break;
                }
            }

            state.SelectedPawn = null;
            return null;
        }

        /// <summary>During a placement stage: the first of your off-board pawns the game lets you put on this tile.</summary>
        private static object? FindPlacer(BoardGameAdapter adapter, Live live, object tile)
        {
            foreach (BoardPawn pawn in live.Snapshot.Pawns)
            {
                if (!pawn.Mine || pawn.Captured || pawn.OnBoard || pawn.Handle == null)
                {
                    continue;
                }

                if (adapter.ValidMoveTiles(live.Board, pawn.Handle).Contains(tile))
                {
                    return pawn.Handle;
                }
            }

            return null;
        }

        private static BoardPawn? PawnAt(BoardSnapshot snapshot, int x, int y)
        {
            foreach (BoardPawn pawn in snapshot.Pawns)
            {
                if (pawn.OnBoard && pawn.X == x && pawn.Y == y)
                {
                    return pawn;
                }
            }

            return null;
        }

        private static object? TileAt(BoardSnapshot snapshot, int x, int y)
        {
            foreach (KeyValuePair<object, (int X, int Y)> entry in snapshot.Tiles)
            {
                if (entry.Value.X == x && entry.Value.Y == y)
                {
                    return entry.Key;
                }
            }

            return null;
        }

        /// <summary>Enter: roll when the game uses dice; null (fall through to the cell) otherwise.</summary>
        private static string? RollDice(object viewModel, LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsGameUsingDice", log))
            {
                return null;
            }

            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "CanRoll", log))
            {
                return "You cannot roll now.";
            }

            // The dice value arrives through DiceResult once the animation ends —
            // announced by the property change, not here.
            return ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteRoll", log)
                ? "Rolling."
                : "Rolling failed.";
        }

        private static string TurnText(object viewModel, LogService log) =>
            ReflectionAccess.ReadProperty<string>(viewModel, "TurnOwnerText", log) ?? string.Empty;

        /// <summary>What the dice box shows once the dice land; null while it shows the game's "-".</summary>
        private static string? Rolled(object viewModel, LogService log)
        {
            string dice = ReflectionAccess.ReadProperty<string>(viewModel, "DiceResult", log) ?? NoDice;
            return dice == NoDice || dice.Length == 0 ? null : dice;
        }

        /// <summary>The roll, in the box above the button.</summary>
        private static PanelRow RollRow(object viewModel, LogService log) =>
            new PanelRow(
                () => Rolled(viewModel, log) is string rolled ? $"Dice {rolled}" : "Dice, not rolled",
                item: () => viewModel);

        /// <summary>
        /// Roll Dice, greyed out while the game allows no roll (its IsEnabled binds CanRoll). The
        /// screen gives no reason, so the row gives none.
        /// </summary>
        private static PanelRow RollDiceRow(object viewModel, LogService log) =>
            new PanelRow(
                () => ReflectionAccess.ReadProperty<string>(viewModel, "RollDiceText", log) ?? "Roll Dice",
                activateForResult: () => RollDice(viewModel, log) ?? "This game has no dice.",
                disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanRoll", log),
                item: () => viewModel);

        /// <summary>
        /// The page of the rules the screen shows (the one whose IsEnabled is set): its title, its
        /// number, its text. On Space, the window's title before it, the game's name with its
        /// words apart (BoardGame prefab, game version 1.5.7).
        /// </summary>
        private static string RulesPage(object viewModel, bool withTitle, LogService log)
        {
            List<object> pages = ReflectionAccess.ReadList(viewModel, "Instructions.InstructionList", log);
            int shown = pages.FindIndex(page => ReflectionAccess.ReadProperty<bool>(page, "IsEnabled", log));
            if (shown < 0)
            {
                return "No instructions available.";
            }

            string title = ReflectionAccess.ReadProperty<string>(pages[shown], "TitleText", log) ?? string.Empty;
            string body = ReflectionAccess.ReadProperty<string>(pages[shown], "DescriptionText", log) ?? string.Empty;
            string number = $"{shown + 1} of {pages.Count}";
            string page = (string.IsNullOrWhiteSpace(title) ? $"{number}. {body}" : $"{title.TrimEnd('.')}, {number}. {body}").Trim();
            return withTitle
                ? $"{BoardGameComposer.GameName(ReflectionAccess.ReadProperty<string>(viewModel, "BoardGameType", log))}. {page}"
                : page;
        }

        /// <summary>
        /// Right and Left on How to Play: the window's Next and Previous (Next stands on the right),
        /// then the page shown. At either end the window greys out its arrow and the game's button
        /// does nothing (BoardGameInstructionsVM, read from the game's code, v1.5.7), so the row
        /// says there is no page further: the owner's ruling on Q49.
        /// </summary>
        private static string TurnPage(object viewModel, int direction, LogService log)
        {
            object? rules = ReflectionAccess.ReadProperty<object>(viewModel, "Instructions", log);
            if (rules != null)
            {
                bool hasPages = ReflectionAccess.ReadList(rules, "InstructionList", log).Count > 0;
                string arrow = direction > 0 ? "IsNextButtonEnabled" : "IsPreviousButtonEnabled";
                if (hasPages && !ReflectionAccess.ReadProperty<bool>(rules, arrow, log))
                {
                    return direction > 0 ? "No next page." : "No previous page.";
                }

                ReflectionAccess.InvokeParameterlessMethod(rules, direction > 0 ? "ExecuteShowNext" : "ExecuteShowPrevious", log);
            }

            return RulesPage(viewModel, withTitle: false, log);
        }
    }
}
