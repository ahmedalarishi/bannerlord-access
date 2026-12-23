using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// What Windows' tables answer about a keyboard layout, key by key (round 164): for a test of
    /// what the answers mean, on any computer. Each key is given with its place, its code and what
    /// it writes, as the layout's own library has it.
    /// </summary>
    internal sealed class FakeKeyboardTables : IKeyboardTables
    {
        /// <summary>The bit that Windows sets on the character of an accent that waits.</summary>
        private const uint Waits = 0x80000000;

        private readonly Dictionary<uint, uint> _codes = new Dictionary<uint, uint>();
        private readonly Dictionary<uint, uint> _characters = new Dictionary<uint, uint>();
        private readonly Dictionary<char, short> _writers = new Dictionary<char, short>();
        private readonly Dictionary<(uint Code, string Held), (string Written, bool Waits)> _written =
            new Dictionary<(uint, string), (string, bool)>();

        /// <summary>What was asked of the function that could take a waiting accent from the player: the code, and what was held.</summary>
        internal List<string> AskedWhatIsWritten { get; } = new List<string>();

        /// <summary>A key of the layout.</summary>
        /// <param name="place">The place's number as Windows takes it.</param>
        /// <param name="code">The code the layout gives that place.</param>
        /// <param name="character">What the table says the code writes: for the codes A to Z always that letter.</param>
        /// <param name="alone">What the key writes, where the table's word is not it.</param>
        internal FakeKeyboardTables With(
            uint place, uint code, char character, bool waits = false, string? alone = null, string withShift = "", string withAltGr = "")
        {
            _codes[place] = code;
            _characters[code] = character | (waits ? Waits : 0);
            _written[(code, string.Empty)] = (alone ?? character.ToString(), waits);
            _written[(code, "10")] = (withShift, false);
            _written[(code, "11 12")] = (withAltGr, false);
            return this;
        }

        /// <summary>Which key writes a character: its code, and in the byte above it what is held.</summary>
        internal FakeKeyboardTables WrittenBy(char character, short codeAndHeld)
        {
            _writers[character] = codeAndHeld;
            return this;
        }

        public uint CodeAt(uint place) => _codes.TryGetValue(place, out uint code) ? code : 0;

        public uint CharacterOf(uint code) => _characters.TryGetValue(code, out uint character) ? character : 0;

        public short CodeThatWrites(char character) => _writers.TryGetValue(character, out short code) ? code : (short)-1;

        public int Written(uint code, uint place, byte[] held, char[] written)
        {
            string keys = string.Join(" ", Enumerable.Range(0, held.Length).Where(key => held[key] == 0x80).Select(key => key.ToString("X2")));
            AskedWhatIsWritten.Add($"{code:X2}:{keys}");
            if (!_written.TryGetValue((code, keys), out (string Written, bool Waits) said))
            {
                return 0;
            }

            said.Written.CopyTo(0, written, 0, said.Written.Length);
            return said.Waits ? -said.Written.Length : said.Written.Length;
        }
    }
}
