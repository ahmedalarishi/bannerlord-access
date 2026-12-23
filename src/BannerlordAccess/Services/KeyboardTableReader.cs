using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a key writes, out of Windows' answers about the layout (round 164). The number of a key
    /// is its place: the scan code the keyboard sends, with 0x80 added for a key that sends a
    /// second code before it. So the game's engine numbers the keys (read from the engine's own
    /// library, v1.5.7, whose window takes both from the key's message).
    ///
    /// The layout's tables are asked first: they know nothing of an accent that the player has
    /// typed and that waits for its letter.
    /// </summary>
    internal static class KeyboardTableReader
    {
        private const uint SecondCode = 0x80;
        private const uint PlacesWithASecondCode = 0xE000;

        /// <summary>The bit that marks an accent which waits for the next letter.</summary>
        private const uint Waits = 0x80000000;

        // Windows' codes of keys.
        private const uint Delete = 0x2E;
        private const uint NumpadsDecimal = 0x6E;
        private const int Shift = 0x10;
        private const int Control = 0x11;
        private const int Alt = 0x12;

        /// <summary>What a key writes on the layout of these tables.</summary>
        internal static KeyWriting Read(Key key, IKeyboardTables tables)
        {
            uint place = (uint)key < SecondCode ? (uint)key : PlacesWithASecondCode | ((uint)key - SecondCode);
            uint code = tables.CodeAt(place);
            if (code == Delete && (uint)key < SecondCode)
            {
                // The numpad's decimal key deletes while NumLock is off, and its place has that code.
                code = NumpadsDecimal;
            }

            char? alone = Alone(code, place, tables, out bool isDead);
            return new KeyWriting(alone, isDead, Written(code, place, tables, out _, Shift), Written(code, place, tables, out _, Control, Alt));
        }

        private static char? Alone(uint code, uint place, IKeyboardTables tables, out bool isDead)
        {
            uint said = tables.CharacterOf(code);
            var character = (char)(said & 0xFFFF);
            isDead = (said & Waits) != 0;
            if (code < 'A' || code > 'Z')
            {
                return character == 0 ? (char?)null : character;
            }

            // The codes A to Z are said to write their own letter on every layout. A Lithuanian
            // keyboard has another one there, and a Russian one all others.
            char letter = char.ToLowerInvariant(character);
            return tables.CodeThatWrites(letter) == (short)code ? letter : Written(code, place, tables, out isDead);
        }

        /// <summary>What the key writes with these held. An accent that waits stands before it, so the last character is the key's own.</summary>
        private static char? Written(uint code, uint place, IKeyboardTables tables, out bool isDead, params int[] held)
        {
            var state = new byte[256];
            foreach (int key in held)
            {
                state[key] = 0x80;
            }

            var written = new char[8];
            int count = tables.Written(code, place, state, written);
            isDead = count < 0;
            return count == 0 ? (char?)null : written[Math.Abs(count) - 1];
        }
    }
}
