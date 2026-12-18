using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's text field that has the keyboard, as the tests have it (round 150): the test
    /// sets how it stands, as the game would after a key, or reads it from somewhere else. The
    /// mod's jump to an end moves it as the game's own field does (round 151).
    /// </summary>
    public sealed class FakeTextCaret : ITextCaret
    {
        private readonly Func<CaretState?>? _read;
        private readonly Action<CaretState>? _write;

        /// <param name="read">Where the field is read, in place of <see cref="Field"/>.</param>
        /// <param name="write">Where a jump leaves it, with <paramref name="read"/>.</param>
        public FakeTextCaret(Func<CaretState?>? read = null, Action<CaretState>? write = null)
        {
            _read = read;
            _write = write;
        }

        /// <summary>The field as the game leaves it; null while none has the keyboard.</summary>
        public CaretState? Field { get; set; }

        public CaretState? Read() => _read != null ? _read() : Field;

        /// <summary>
        /// As the game's field does it (EditableTextWidget.HandleInput, read from the game's code,
        /// v1.5.7): a selection begins where the cursor stands, unless one is there, whose other
        /// end is where it began; the cursor moves, and the selection reaches from there to it.
        /// </summary>
        public bool JumpToAnEnd(bool toTheEnd, bool selecting)
        {
            CaretState? now = Read();
            if (now == null)
            {
                return false;
            }

            int edge = toTheEnd ? now.Text.Length : 0;
            int anchor = !now.HasSelection ? now.Cursor : now.Cursor == now.SelectionBegin ? now.SelectionEnd : now.SelectionBegin;
            CaretState moved = selecting ? new CaretState(now.Text, edge, anchor, edge) : new CaretState(now.Text, edge);
            if (_write != null)
            {
                _write(moved);
            }
            else
            {
                Field = moved;
            }

            return true;
        }
    }
}
