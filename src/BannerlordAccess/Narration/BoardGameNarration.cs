using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BannerlordAccess.Abstractions;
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
            + "Enter rolls the dice in dice games. {Period} reads the whole board, Home reads the status. "
            + "{Slash} switches to the controls: dice, rules, forfeit. Escape forfeits the game.";

        /// <summary>What the panel key says on coming to the board.</summary>
        public const string BoardName = "Board.";

        /// <summary>What the panel key says on going from the board to the controls.</summary>
        public const string ControlsName = "Controls. Down browses them.";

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

        /// <summary>The square Space went down on: where it is, the game's tile there, the pawn on it, and its name.</summary>
        private sealed class Square
        {
            public Square(int x, int y, object tile, BoardPawn? occupant, string name)
            {
                X = x;
                Y = y;
                Tile = tile;
                Occupant = occupant;
                Name = name;
            }

            public int X { get; }

            public int Y { get; }

            public object Tile { get; }

            public BoardPawn? Occupant { get; }

            public string Name { get; }
        }

        private static readonly ConditionalWeakTable<object, State> States =
            new ConditionalWeakTable<object, State>();

        /// <summary>
        /// Spoken before the turn text on every turn or dice change (round 95, the user
        /// ask: the opponent move first, then whose turn it is): the board changes since
        /// the last announcement (moves, placements, captures). Null when nothing changed.
        /// With <paramref name="repeatSpokenMoves"/>, the changes as they were worded before
        /// round 94: the turn line says the player's own move again after Space announced it
        /// (settings.txt, BoardGameRepeatsMoves).
        /// </summary>
        internal static string? AnnounceLead(
            object viewModel, LogService log, IBoardGame game, bool repeatSpokenMoves)
        {
            object? board = game.FindBoard();
            if (board == null)
            {
                return null;
            }

            State state = States.GetOrCreateValue(viewModel);
            BoardSnapshot snapshot = game.ReadSnapshot(board);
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
        internal static string? Inspect(object viewModel, LogService log, IBoardGame game)
        {
            object? board = game.FindBoard();
            if (board == null)
            {
                return "No board found.";
            }

            BoardSnapshot snapshot = game.ReadSnapshot(board);
            return BoardGameComposer.DescribeBoard(
                snapshot.Pawns, snapshot.Width, snapshot.Height, snapshot.OneDimensional, snapshot.Center);
        }

        /// <summary>The board as a grid over the board game's side of the game.</summary>
        internal static GridSource CreateGrid(object viewModel, LogService log, IBoardGame game)
        {
            State state = States.GetOrCreateValue(viewModel);

            Live? Read()
            {
                object? board = game.FindBoard();
                return board == null ? null : new Live(board, game.ReadSnapshot(board));
            }

            return new GridSource(
                width: () => Read()?.Snapshot.Width ?? 0,
                height: () => Read()?.Snapshot.Height ?? 0,
                cellText: (x, y) =>
                {
                    Live? live = Read();
                    return live == null ? "No board found." : DescribeCell(game, live, state, x, y);
                },
                activateCell: (x, y) =>
                {
                    Live? live = Read();
                    return live == null ? "No board game is running." : ActivateCell(game, live, state, x, y, log);
                },
                name: BoardName,
                listName: ControlsName,
                enter: () => RollDice(viewModel, log));
        }

        /// <summary>
        /// The controls behind Slash, as the screen's column shows them top to bottom (BoardGame
        /// prefab, game version 1.5.7): whose turn it is, once the first turn has begun; in a
        /// dice game the roll and Roll Dice; How to Play; Forfeit. Each in the game's words, the
        /// owner's answer to Q38. Under How to Play, each page of the rules is a row of its own,
        /// read with Up and Down: the owner's verdict on B8 in round 119.
        /// </summary>
        internal static ListSource CreateSource(object viewModel, LogService log, IBoardGame game)
        {
            return PanelRow.ToSource(() =>
            {
                var rows = new List<PanelRow>();
                if (game.FindBoard() == null)
                {
                    rows.Add(new PanelRow(() => "No board game is running.", item: () => viewModel));
                    return rows;
                }

                AddTurnRow(rows, viewModel, log);
                AddDiceRows(rows, viewModel, log);
                AddRulesRows(rows, viewModel, log);
                rows.Add(ForfeitRow(viewModel, log));
                return rows;
            });
        }

        /// <summary>Whose turn it is, once the game has set its text: it does so when the first turn begins (BoardGameVM.Activate).</summary>
        private static void AddTurnRow(List<PanelRow> rows, object viewModel, LogService log)
        {
            if (!string.IsNullOrWhiteSpace(TurnText(viewModel, log)))
            {
                rows.Add(new PanelRow(() => TurnText(viewModel, log), item: () => viewModel));
            }
        }

        /// <summary>In a dice game, the roll and then Roll Dice.</summary>
        private static void AddDiceRows(List<PanelRow> rows, object viewModel, LogService log)
        {
            if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsGameUsingDice", log))
            {
                rows.Add(RollRow(viewModel, log));
                rows.Add(RollDiceRow(viewModel, log));
            }
        }

        /// <summary>How to Play, then each page of the rules as a row of its own.</summary>
        private static void AddRulesRows(List<PanelRow> rows, object viewModel, LogService log)
        {
            rows.Add(new PanelRow(
                () => ReflectionAccess.ReadProperty<string>(viewModel, "Instructions.InstructionsText", log) ?? "How to Play",
                activateForResult: () => RulesTitle(viewModel, log),
                item: () => viewModel));
            int pages = ReflectionAccess.ReadList(viewModel, "Instructions.InstructionList", log).Count;
            for (int page = 0; page < pages; page++)
            {
                int index = page;
                rows.Add(new PanelRow(
                    () => RulesPage(viewModel, index, log),
                    activateForResult: () => RulesPage(viewModel, index, log),
                    item: () => viewModel));
            }
        }

        /// <summary>Forfeit: the game's own, which asks to confirm.</summary>
        private static PanelRow ForfeitRow(object viewModel, LogService log) =>
            new PanelRow(
                () => ReflectionAccess.ReadProperty<string>(viewModel, "ForfeitText", log) ?? "Forfeit",
                activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteForfeit", log),
                item: () => viewModel);

        private static string DescribeCell(IBoardGame game, Live live, State state, int x, int y)
        {
            BoardSnapshot snapshot = live.Snapshot;
            BoardPawn? occupant = PawnAt(snapshot, x, y);
            object? tile = TileAt(snapshot, x, y);
            object? selected = ResolveSelection(state, snapshot);
            bool placement = game.InPlacementStage(live.Board);

            int moveCount = occupant != null && occupant.Mine && occupant.Handle != null
                ? game.ValidMoveTiles(live.Board, occupant.Handle).Count
                : 0;
            bool isSelected = occupant?.Handle != null && ReferenceEquals(occupant.Handle, selected);
            bool moveTarget = selected != null && tile != null && !isSelected
                && game.ValidMoveTiles(live.Board, selected).Contains(tile);
            bool placementTarget = occupant == null && selected == null && placement && tile != null
                && FindPlacer(game, live, tile) != null;
            bool removable = occupant?.Handle != null && placement
                && game.RemovablePawns(live.Board).Contains(occupant.Handle);
            bool center = snapshot.Center.HasValue && snapshot.Center.Value.X == x && snapshot.Center.Value.Y == y;
            return BoardGameComposer.DescribeCell(
                x, y, snapshot.OneDimensional, occupant, moveCount, isSelected, moveTarget, placementTarget, removable, center);
        }

        /// <summary>
        /// Space on a square, asked in this order: the board and the turn, the square, Konane's
        /// opening, a selected pawn's move, an empty square, and last a pawn.
        /// </summary>
        private static string ActivateCell(IBoardGame game, Live live, State state, int x, int y, LogService log)
        {
            if (Refusal(game, live) is string refusal)
            {
                return refusal;
            }

            BoardSnapshot snapshot = live.Snapshot;
            object? tile = TileAt(snapshot, x, y);
            if (tile == null)
            {
                return "No such square.";
            }

            var square = new Square(x, y, tile, PawnAt(snapshot, x, y), BoardGameComposer.TileName(x, y, snapshot.OneDimensional));
            bool placement = game.InPlacementStage(live.Board);
            if (placement && RemoveInOpening(game, live, square) is string removal)
            {
                return removal;
            }

            object? selected = ResolveSelection(state, snapshot);
            if (selected != null)
            {
                return MoveSelected(game, live, state, selected, square, log);
            }

            return square.Occupant == null
                ? PlaceOnEmpty(game, live, state, square, placement, log)
                : SpaceOnPawn(game, live, state, square.Occupant, square.Name);
        }

        /// <summary>Why Space does nothing on the board now: it is not ready, or the turn is not yours. Null when it acts.</summary>
        private static string? Refusal(IBoardGame game, Live live)
        {
            if (!game.IsReady(live.Board))
            {
                return "The board is not ready yet.";
            }

            if (!game.IsPlayersTurn(live.Board))
            {
                return "Not your turn.";
            }

            return null;
        }

        /// <summary>Konane's opening: a pawn comes off the board before any moves. Null on a board that has no pawn to take off.</summary>
        private static string? RemoveInOpening(IBoardGame game, Live live, Square square)
        {
            List<object> removable = game.RemovablePawns(live.Board);
            if (removable.Count > 0)
            {
                if (square.Occupant?.Handle != null && removable.Contains(square.Occupant.Handle))
                {
                    return game.RemovePawn(live.Board, square.Occupant.Handle)
                        ? $"Removed the pawn at {square.Name}."
                        : "The pawn could not be removed.";
                }

                return "Choose one of the removable pawns.";
            }

            return null;
        }

        /// <summary>
        /// Space while a pawn is selected: on the pawn itself the selection is let go, on one of
        /// its squares it moves there, and on another of your pawns that one is selected.
        /// </summary>
        private static string MoveSelected(IBoardGame game, Live live, State state, object selected, Square square, LogService log)
        {
            if (square.Occupant?.Handle != null && ReferenceEquals(square.Occupant.Handle, selected))
            {
                state.SelectedPawn = null;
                return "Selection cleared.";
            }

            // Re-validate against the live board: the marker was read a keypress ago.
            if (game.ValidMoveTiles(live.Board, selected).Contains(square.Tile))
            {
                if (!game.CommitMove(live.Board, selected, square.Tile))
                {
                    return "The move could not be made.";
                }

                state.SelectedPawn = null;
                state.SpokenMove = (square.X, square.Y);
                log.Debug($"Board game move committed to {square.Name}.");
                return $"Moved to {square.Name}.";
            }

            if (square.Occupant != null && square.Occupant.Mine && square.Occupant.Handle != null)
            {
                return Select(game, live, state, square.Occupant, square.Name);
            }

            return "Not a move for the selected pawn.";
        }

        /// <summary>Space on an empty square: in a placing stage, a pawn of yours off the board goes there where the game allows it.</summary>
        private static string PlaceOnEmpty(IBoardGame game, Live live, State state, Square square, bool placement, LogService log)
        {
            if (placement)
            {
                object? placer = FindPlacer(game, live, square.Tile);
                if (placer != null)
                {
                    if (!game.CommitMove(live.Board, placer, square.Tile))
                    {
                        return "The pawn could not be placed.";
                    }

                    state.SpokenMove = (square.X, square.Y);
                    log.Debug($"Board game pawn placed at {square.Name}.");
                    return $"Placed a pawn at {square.Name}.";
                }
            }

            return "Empty square.";
        }

        /// <summary>Space on a pawn while none is selected: the opponent's refuses, and your own is selected.</summary>
        private static string SpaceOnPawn(IBoardGame game, Live live, State state, BoardPawn occupant, string tileName)
        {
            if (!occupant.Mine)
            {
                return "Opponent's pawn.";
            }

            return occupant.Handle == null ? "This pawn cannot be selected." : Select(game, live, state, occupant, tileName);
        }

        private static string Select(IBoardGame game, Live live, State state, BoardPawn pawn, string tileName)
        {
            List<object> goals = game.ValidMoveTiles(live.Board, pawn.Handle!);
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
        private static object? FindPlacer(IBoardGame game, Live live, object tile)
        {
            foreach (BoardPawn pawn in live.Snapshot.Pawns)
            {
                if (!pawn.Mine || pawn.Captured || pawn.OnBoard || pawn.Handle == null)
                {
                    continue;
                }

                if (game.ValidMoveTiles(live.Board, pawn.Handle).Contains(tile))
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
        /// Space on How to Play: the rules window's title, the game's name with its words apart
        /// (BoardGame prefab, game version 1.5.7). The pages follow as rows of their own.
        /// </summary>
        private static string RulesTitle(object viewModel, LogService log)
        {
            string name = BoardGameComposer.GameName(ReflectionAccess.ReadProperty<string>(viewModel, "BoardGameType", log));
            return ReflectionAccess.ReadList(viewModel, "Instructions.InstructionList", log).Count == 0
                ? $"{name}. No instructions available."
                : $"{name}.";
        }

        /// <summary>
        /// A page of the rules, a row of its own under How to Play: its title, its number as the
        /// window writes it ("1 of 2" for the game's "1/2", the owner's ruling on Q49), then its
        /// text, read from the game's list of pages on every call. The game's own window shows one
        /// page at a time, and its page does not move.
        /// </summary>
        private static string RulesPage(object viewModel, int index, LogService log)
        {
            List<object> pages = ReflectionAccess.ReadList(viewModel, "Instructions.InstructionList", log);
            if (index >= pages.Count)
            {
                return string.Empty;
            }

            string title = ReflectionAccess.ReadProperty<string>(pages[index], "TitleText", log) ?? string.Empty;
            string body = ReflectionAccess.ReadProperty<string>(pages[index], "DescriptionText", log) ?? string.Empty;
            string number = $"{index + 1} of {pages.Count}";
            return (string.IsNullOrWhiteSpace(title)
                ? $"{number}. {body}"
                : $"{SentenceMarks.TrimFullStops(title.Trim())}, {number}. {body}").Trim();
        }
    }
}
