using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a move of the cursor in a text field says (round 150), as NVDA says it in a field of
    /// its own: the letter the cursor stands on, with Ctrl the word from there, "blank" past the
    /// last letter, and with Shift what came into the selection or went out of it. "selected" is
    /// the rows' word; "blank" and "unselected" are English until their family is translated.
    /// </summary>
    internal static class CaretWords
    {
        internal const string Blank = "blank";

        internal const string Unselected = "unselected";

        /// <summary>
        /// Where a word begins, as the game's own text has it: a run of letters, digits and
        /// underscores (EditableText.FindNextWordPosition, read from the game's code, v1.5.7).
        /// Ctrl plus Right goes to the next such beginning, or to the end.
        /// </summary>
        private static readonly Regex Word = new Regex(@"\w+");

        /// <summary>What a change of the cursor or of the selection says, the text being the same; null where neither changed.</summary>
        internal static string? Change(CaretState before, CaretState after, CaretMove move)
        {
            if (after.StandsAsIn(before))
            {
                return null;
            }

            if (!after.HasSelection)
            {
                // The game drops a selection on any move without Shift; with Shift the cursor
                // went back to where the selection began.
                return before.HasSelection && move == CaretMove.Select
                    ? Piece(before.Text, before.SelectionBegin, before.SelectionEnd) + " " + Unselected
                    : Where(after, move);
            }

            // The game keeps one end of a selection where it began, and the cursor moves the
            // other: what changed lies at one end. Anything else says the selection as it stands.
            string text = after.Text;
            bool sameBegin = after.SelectionBegin == before.SelectionBegin;
            bool sameEnd = after.SelectionEnd == before.SelectionEnd;
            if (!before.HasSelection || sameBegin == sameEnd)
            {
                return Piece(text, after.SelectionBegin, after.SelectionEnd) + " " + RowWords.Selected();
            }

            if (sameBegin)
            {
                return after.SelectionEnd > before.SelectionEnd
                    ? Piece(text, before.SelectionEnd, after.SelectionEnd) + " " + RowWords.Selected()
                    : Piece(text, after.SelectionEnd, before.SelectionEnd) + " " + Unselected;
            }

            return after.SelectionBegin < before.SelectionBegin
                ? Piece(text, after.SelectionBegin, before.SelectionBegin) + " " + RowWords.Selected()
                : Piece(text, before.SelectionBegin, after.SelectionBegin) + " " + Unselected;
        }

        /// <summary>What a key of the field says that changed nothing, as at either end of the text.</summary>
        internal static string Unchanged(CaretState now, CaretMove move) =>
            move == CaretMove.Select && now.HasSelection
                ? Piece(now.Text, now.SelectionBegin, now.SelectionEnd) + " " + RowWords.Selected()
                : Where(now, move);

        /// <summary>The letter at a place, a sign as itself and a space by its word; blank past the last.</summary>
        internal static string LetterAt(string text, int place) => place >= 0 && place < text.Length ? One(text[place]) : Blank;

        /// <summary>The word from a place to where the next begins, by the game's own rule for Ctrl plus Right; blank past the last letter.</summary>
        internal static string WordAt(string text, int place)
        {
            if (place < 0 || place >= text.Length)
            {
                return Blank;
            }

            int next = text.Length;
            for (Match match = Word.Match(text); match.Success; match = match.NextMatch())
            {
                if (match.Index > place)
                {
                    next = match.Index;
                    break;
                }
            }

            string word = text.Substring(place, next - place).TrimEnd();
            return word.Length <= 1 ? One(text[place]) : word;
        }

        /// <summary>Where the cursor stands: the letter, or with Ctrl the word.</summary>
        private static string Where(CaretState state, CaretMove move) =>
            move == CaretMove.Word ? WordAt(state.Text, state.Cursor) : LetterAt(state.Text, state.Cursor);

        /// <summary>A piece of the text as it is said: white space alone as a space, else as it stands, a sign too (round 152). Nothing for an empty piece.</summary>
        private static string Piece(string text, int begin, int end)
        {
            if (end <= begin)
            {
                return string.Empty;
            }

            string piece = text.Substring(begin, end - begin);
            string trimmed = piece.Trim();
            return piece.Length == 1 ? One(piece[0])
                : trimmed.Length == 0 ? One(' ')
                : trimmed.Length == 1 ? One(trimmed[0])
                : trimmed;
        }

        private static string One(char character) => SignWords.Of(character) ?? character.ToString();
    }

    /// <summary>What kind of key of a text field went down, for what its move says.</summary>
    internal enum CaretMove
    {
        /// <summary>The arrows, Home and End: the letter where the cursor lands.</summary>
        Letter,

        /// <summary>Ctrl plus an arrow: the word from where the cursor lands.</summary>
        Word,

        /// <summary>Shift with a move, and Ctrl plus A: what is selected.</summary>
        Select,
    }
}
