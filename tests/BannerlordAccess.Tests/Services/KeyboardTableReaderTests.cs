using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What Windows' answers about a keyboard layout mean (round 164). The adapter's own tests ask
    /// Windows, and know only the layouts that the computer has: broken on purpose, three of these
    /// rules stayed unnoticed there. Here the keys of other keyboards are given as their tables
    /// have them.
    /// </summary>
    public class KeyboardTableReaderTests
    {
        private static KeyWriting Read(Key key, FakeKeyboardTables tables) => KeyboardTableReader.Read(key, tables);

        /// <summary>
        /// The numpad's slash sends a second code before its own, which is the code of the key left
        /// of the right Shift. On a German keyboard that one writes a minus.
        /// </summary>
        [Fact]
        public void AKeyWithASecondCode_IsAskedForAtItsOwnPlace()
        {
            FakeKeyboardTables german = new FakeKeyboardTables()
                .With(0x35, 0xBD, '-', withShift: "_")
                .With(0xE035, 0x6F, '/');

            Assert.Equal('/', Read(Key.NumpadSlash, german).Alone);
            Assert.Equal('-', Read(Key.Slash, german).Alone);
            Assert.Equal('_', Read(Key.Slash, german).WithShift);
        }

        /// <summary>The circumflex above Tab on a German keyboard waits for its letter, and the sharp s does not.</summary>
        [Fact]
        public void AnAccentThatWaits_IsKnownByTheTablesMark()
        {
            FakeKeyboardTables german = new FakeKeyboardTables()
                .With(0x29, 0xDC, '^', waits: true)
                .With(0x0C, 0xDB, 'ß');

            KeyWriting circumflex = Read(Key.Tilde, german);
            Assert.Equal('^', circumflex.Alone);
            Assert.True(circumflex.IsDead);

            KeyWriting sharpS = Read(Key.Minus, german);
            Assert.Equal('ß', sharpS.Alone);
            Assert.False(sharpS.IsDead);
        }

        /// <summary>
        /// Windows says of the codes A to Z that they write their own letter, on every layout. On a
        /// Russian keyboard none of them does, and on a Lithuanian one the q has gone behind AltGr.
        /// </summary>
        [Fact]
        public void ALettersCode_IsBelievedOnlyWhereItsKeyWritesThatLetterAlone()
        {
            FakeKeyboardTables russian = new FakeKeyboardTables().With(0x21, 'F', 'F', alone: "а", withShift: "А");
            Assert.Equal('а', Read(Key.F, russian).Alone);

            FakeKeyboardTables lithuanian = new FakeKeyboardTables()
                .With(0x10, 'Q', 'Q', alone: "ą", withShift: "Ą", withAltGr: "q")
                .WrittenBy('q', 0x0600 | 'Q');
            KeyWriting q = Read(Key.Q, lithuanian);
            Assert.Equal('ą', q.Alone);
            Assert.Equal('q', q.WithAltGr);
        }

        /// <summary>
        /// What the tables know is not asked of the function that answers for typed keys: an accent
        /// the player has typed waits there for its letter.
        /// </summary>
        [Fact]
        public void WhatAKeyWritesAlone_IsTakenFromTheTablesWhereTheyKnowIt()
        {
            FakeKeyboardTables us = new FakeKeyboardTables()
                .With(0x21, 'F', 'F', alone: "f", withShift: "F")
                .WrittenBy('f', (short)'F')
                .With(0x35, 0xBF, '/', withShift: "?");

            Assert.Equal('f', Read(Key.F, us).Alone);
            Assert.Equal('/', Read(Key.Slash, us).Alone);
            Assert.DoesNotContain(us.AskedWhatIsWritten, asked => asked.EndsWith(":"));
            Assert.Equal(new[] { "46:10", "46:11 12", "BF:10", "BF:11 12" }, us.AskedWhatIsWritten.ToArray());
        }

        /// <summary>
        /// While NumLock is off, the numpad's decimal key deletes, and the tables give its place that
        /// code. The Delete key itself, which the mod has no name for, writes nothing.
        /// </summary>
        [Fact]
        public void TheNumpadsDecimalKey_IsReadAsWhatItWritesWithNumLock()
        {
            FakeKeyboardTables german = new FakeKeyboardTables()
                .With(0x53, 0x2E, '\0')
                .With(0xE053, 0x2E, '\0')
                .With(0x7F, 0x6E, ',');

            Assert.Equal(',', Read(Key.NumpadPeriod, german).Alone);
            Assert.Null(Read((Key)0xD3, german).Alone);
        }

        /// <summary>A place without a key on this layout writes nothing.</summary>
        [Fact]
        public void APlaceWithoutAKey_WritesNothing()
        {
            KeyWriting nothing = Read(Key.OpenBraces, new FakeKeyboardTables());

            Assert.Null(nothing.Alone);
            Assert.Null(nothing.WithShift);
            Assert.Null(nothing.WithAltGr);
            Assert.False(nothing.IsDead);
        }

        /// <summary>An accent that the player has typed stands before the key's own character, which is the last one.</summary>
        [Fact]
        public void WhereAnAccentWaited_TheLastCharacterIsTheKeysOwn()
        {
            FakeKeyboardTables tables = new FakeKeyboardTables().With(0x1A, 0xBA, 'ü', withShift: "^Ü");

            Assert.Equal('Ü', Read(Key.OpenBraces, tables).WithShift);
        }
    }
}
