using System;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// A text field of the game as it stands in one frame (round 150): the text it shows, where
    /// its cursor stands, and the selection, each counted in letters from the start. The cursor
    /// stands before the letter at its place, and past the last one at the text's length. A
    /// field that hides what is typed shows a star for each letter, and so does this.
    /// </summary>
    public sealed class CaretState
    {
        public CaretState(string? text, int cursor, int selectionBegin = 0, int selectionEnd = 0)
        {
            Text = text ?? string.Empty;
            Cursor = InText(cursor);
            SelectionBegin = InText(Math.Min(selectionBegin, selectionEnd));
            SelectionEnd = InText(Math.Max(selectionBegin, selectionEnd));
        }

        public string Text { get; }

        public int Cursor { get; }

        public int SelectionBegin { get; }

        public int SelectionEnd { get; }

        public bool HasSelection => SelectionEnd > SelectionBegin;

        /// <summary>Whether the cursor and the selection stand where they stand in the other.</summary>
        public bool StandsAsIn(CaretState other) =>
            Cursor == other.Cursor && SelectionBegin == other.SelectionBegin && SelectionEnd == other.SelectionEnd;

        private int InText(int place) => Math.Max(0, Math.Min(place, Text.Length));
    }
}
