using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's text field that has the keyboard, as the tests have it (round 150): the test
    /// sets how it stands, as the game would after a key, or reads it from somewhere else.
    /// </summary>
    public sealed class FakeTextCaret : ITextCaret
    {
        private readonly Func<CaretState?>? _read;

        public FakeTextCaret(Func<CaretState?>? read = null)
        {
            _read = read;
        }

        /// <summary>The field as the game leaves it; null while none has the keyboard.</summary>
        public CaretState? Field { get; set; }

        public CaretState? Read() => _read != null ? _read() : Field;
    }
}
