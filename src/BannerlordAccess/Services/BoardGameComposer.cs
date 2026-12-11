using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// One pawn on a tavern board, as read from the game (BoardGameBase.PlayerOneUnits =
    /// the player, PlayerTwoUnits = the host). Off-board pawns (unplaced in a placement
    /// stage, stacked under another in Puluc) carry X = Y = -1.
    /// </summary>
    public sealed class BoardPawn
    {
        public BoardPawn(int index, bool mine, int x, int y, bool captured, object? handle = null)
        {
            Index = index;
            Mine = mine;
            X = x;
            Y = y;
            Captured = captured;
            Handle = handle;
        }

        /// <summary>Position within its side's unit list — stable identity across snapshots.</summary>
        public int Index { get; }

        public bool Mine { get; }

        public int X { get; }

        public int Y { get; }

        public bool Captured { get; }

        public bool OnBoard => !Captured && X >= 0;

        /// <summary>The game's pawn object (null in offline tests).</summary>
        public object? Handle { get; }
    }

    /// <summary>
    /// Pure wording for the board games: tile names, pawn lines, the whole-board readout
    /// and the between-turns diff that tells a blind player what the opponent just did.
    /// Two-dimensional boards use chess-style names (column letter + row number, "C4");
    /// one-dimensional tracks (Puluc) use "space N"; Mu Torere's star is spoken as a
    /// three-by-three with the centre at B2 (round 87). The sighted board shows
    /// no coordinates at all — this vocabulary is the mod's, kept minimal and stable.
    /// </summary>
    public static class BoardGameComposer
    {
        public static string TileName(int x, int y, bool oneDimensional)
        {
            if (x < 0)
            {
                return "off the board";
            }

            if (oneDimensional)
            {
                return $"space {x + 1}";
            }

            return $"{(char)('A' + x)}{y + 1}";
        }

        /// <summary>"Bagh Chal" from the game's enum name "BaghChal"; unknown text passes through.</summary>
        public static string GameName(string? boardGameType)
        {
            if (string.IsNullOrWhiteSpace(boardGameType))
            {
                return "Board game";
            }

            var builder = new StringBuilder();
            foreach (char character in boardGameType!)
            {
                if (char.IsUpper(character) && builder.Length > 0 && builder[builder.Length - 1] != ' ')
                {
                    builder.Append(' ');
                }

                builder.Append(character);
            }

            return builder.ToString();
        }

        /// <summary>
        /// A pawn row: where it stands and how many moves it has ("Pawn at C4, 3 moves";
        /// "Pawn off the board, 12 placements" during a placement stage; "no moves").
        /// </summary>
        public static string DescribePawn(BoardPawn pawn, int moveCount, bool placementStage, bool oneDimensional)
        {
            string where = pawn.OnBoard
                ? $"Pawn at {TileName(pawn.X, pawn.Y, oneDimensional)}"
                : "Pawn off the board";
            string noun = placementStage && !pawn.OnBoard ? "placement" : "move";
            string moves = moveCount == 0
                ? $"no {noun}s"
                : moveCount == 1 ? $"1 {noun}" : $"{moveCount} {noun}s";
            return $"{where}, {moves}";
        }

        /// <summary>
        /// A square under the grid cursor (round 78): its name, what stands on it, your
        /// pawn's live move count, and the markers that make a move plannable — the
        /// selected pawn, the squares it can reach, a placement square, a removable
        /// pawn in Konane's opening. "C4, your pawn, 3 moves, selected"; "C5, empty,
        /// move here".
        /// </summary>
        public static string DescribeCell(
            int x, int y, bool oneDimensional, BoardPawn? occupant, int moveCount,
            bool selected, bool moveTarget, bool placementTarget, bool removable, bool center = false)
        {
            var parts = new List<string> { TileName(x, y, oneDimensional) };
            if (center)
            {
                parts.Add("center");
            }

            if (occupant == null)
            {
                parts.Add("empty");
            }
            else if (occupant.Mine)
            {
                parts.Add("your pawn");
                parts.Add(moveCount == 0 ? "no moves" : moveCount == 1 ? "1 move" : $"{moveCount} moves");
            }
            else
            {
                parts.Add("opponent's pawn");
            }

            if (selected)
            {
                parts.Add(RowWords.Selected());
            }

            if (moveTarget)
            {
                parts.Add("move here");
            }

            if (placementTarget)
            {
                parts.Add("place here");
            }

            if (removable)
            {
                parts.Add("removable");
            }

            return string.Join(", ", parts);
        }

        /// <summary>Row by row ("Row 1: A1 yours, E1 theirs. Row 2: empty.") or space by space for tracks.</summary>
        public static string DescribeBoard(
            IReadOnlyList<BoardPawn> pawns, int width, int height, bool oneDimensional, (int X, int Y)? center = null)
        {
            if (width <= 0 || (height <= 0 && !oneDimensional))
            {
                return "The board is empty.";
            }

            if (oneDimensional)
            {
                var spaces = new List<string>();
                for (int x = 0; x < width; x++)
                {
                    BoardPawn? occupant = PawnAt(pawns, x, 0);
                    if (occupant != null)
                    {
                        spaces.Add($"space {x + 1} {Side(occupant)}");
                    }
                }

                return spaces.Count == 0 ? "The board is empty." : string.Join(", ", spaces) + ".";
            }

            var rows = new List<string>();
            for (int y = 0; y < height; y++)
            {
                var occupied = new List<string>();
                for (int x = 0; x < width; x++)
                {
                    BoardPawn? occupant = PawnAt(pawns, x, y);
                    if (occupant != null)
                    {
                        bool isCenter = center.HasValue && center.Value.X == x && center.Value.Y == y;
                        occupied.Add($"{TileName(x, y, false)}{(isCenter ? " center" : string.Empty)} {Side(occupant)}");
                    }
                }

                rows.Add($"Row {y + 1}: {(occupied.Count == 0 ? "empty" : string.Join(", ", occupied))}.");
            }

            return string.Join(" ", rows);
        }

        /// <summary>
        /// What changed between two snapshots, pawn by pawn (matched by side and index):
        /// moves, placements and captures — the opponent's turn made audible. Null when
        /// nothing moved.
        /// </summary>
        public static string? DescribeChanges(
            IReadOnlyList<BoardPawn> before, IReadOnlyList<BoardPawn> after, bool oneDimensional)
        {
            return DescribeChanges(before, after, oneDimensional, alreadySpoken: null, out _);
        }

        /// <summary>
        /// The same diff, leaving out the player's own arrival on the square their Space
        /// press already announced ("Moved to B2." — round 94, the user's go-ahead: the
        /// turn line repeated it as "You moved from A1 to B2."). Captures and everything
        /// the opponent did stay. spokenSeen says the arrival was in this diff, so the
        /// caller can forget it.
        /// </summary>
        public static string? DescribeChanges(
            IReadOnlyList<BoardPawn> before, IReadOnlyList<BoardPawn> after, bool oneDimensional,
            (int X, int Y)? alreadySpoken, out bool spokenSeen)
        {
            spokenSeen = false;
            var lines = new List<string>();
            foreach (BoardPawn now in after)
            {
                BoardPawn? was = Find(before, now.Mine, now.Index);
                if (was == null)
                {
                    continue;
                }

                string owner = now.Mine ? "Your" : "Opponent's";
                string actor = now.Mine ? "You" : "Opponent";
                if (now.Captured && !was.Captured)
                {
                    string at = was.OnBoard ? $" at {TileName(was.X, was.Y, oneDimensional)}" : string.Empty;
                    lines.Add($"{owner} pawn{at} was captured.");
                    continue;
                }

                if (now.Captured || (now.X == was.X && now.Y == was.Y))
                {
                    continue;
                }

                if (now.Mine && now.OnBoard && alreadySpoken.HasValue
                    && now.X == alreadySpoken.Value.X && now.Y == alreadySpoken.Value.Y)
                {
                    spokenSeen = true;
                    continue;
                }

                if (!was.OnBoard && now.OnBoard)
                {
                    lines.Add($"{actor} placed a pawn at {TileName(now.X, now.Y, oneDimensional)}.");
                }
                else if (was.OnBoard && now.OnBoard)
                {
                    lines.Add($"{actor} moved from {TileName(was.X, was.Y, oneDimensional)} "
                        + $"to {TileName(now.X, now.Y, oneDimensional)}.");
                }
            }

            return lines.Count == 0 ? null : string.Join(" ", lines);
        }

        private static string Side(BoardPawn pawn) => pawn.Mine ? "yours" : "theirs";

        private static BoardPawn? PawnAt(IReadOnlyList<BoardPawn> pawns, int x, int y)
        {
            foreach (BoardPawn pawn in pawns)
            {
                if (pawn.OnBoard && pawn.X == x && pawn.Y == y)
                {
                    return pawn;
                }
            }

            return null;
        }

        private static BoardPawn? Find(IReadOnlyList<BoardPawn> pawns, bool mine, int index)
        {
            foreach (BoardPawn pawn in pawns)
            {
                if (pawn.Mine == mine && pawn.Index == index)
                {
                    return pawn;
                }
            }

            return null;
        }
    }
}
