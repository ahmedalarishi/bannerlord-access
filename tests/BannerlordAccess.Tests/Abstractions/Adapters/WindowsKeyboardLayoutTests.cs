using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// What Windows says of the keyboard's layout, read as the mod reads it (round 164). Only the
    /// layouts that the computer has set up already are asked, and none is added: a layout that is
    /// loaded for a test would stay in the user's list. So the test knows more on one computer than
    /// on another; what the answers mean is held for more keyboards in KeyboardTableReaderTests.
    /// Two things stay with the game: whose window is in front, and a layout that is changed while
    /// the game runs.
    /// </summary>
    public class WindowsKeyboardLayoutTests
    {
        /// <summary>The layouts Windows names by the number of their language, and the rows of its tables for each.</summary>
        private static readonly IReadOnlyDictionary<int, Func<FakeKeyboardLayout>> Known = new Dictionary<int, Func<FakeKeyboardLayout>>
        {
            [0x0409] = FakeKeyboardLayout.Us,
            [0x0809] = FakeKeyboardLayout.Uk,
            [0x0407] = FakeKeyboardLayout.German,
            [0x0807] = FakeKeyboardLayout.SwissGerman,
            [0x040C] = FakeKeyboardLayout.French,
            [0x0410] = FakeKeyboardLayout.Italian,
            [0x040A] = FakeKeyboardLayout.Spanish,
            [0x0416] = FakeKeyboardLayout.Brazilian,
            [0x041F] = FakeKeyboardLayout.Turkish,
            [0x040E] = FakeKeyboardLayout.Hungarian,
            [0x0419] = FakeKeyboardLayout.Russian,
        };

        private readonly FakeLogSink _sink = new FakeLogSink();

        [Fact]
        public void The_layout_in_use_is_read_and_nothing_is_logged()
        {
            var layout = new WindowsKeyboardLayout(new LogService(_sink));

            Assert.True(layout.TryRead(Key.F, out KeyWriting writing));
            Assert.NotNull(writing.Alone);
            Assert.Empty(_sink.Entries);
        }

        /// <summary>Every key of every layout that this computer has set up and the tests know, against the rows of Windows' own tables.</summary>
        [Fact]
        public void Each_key_is_read_as_the_layouts_own_table_has_it()
        {
            var wrong = new List<string>();
            foreach (IntPtr layout in OfThisComputer())
            {
                // The upper half of a layout's handle names the layout, the lower one the language it is used for.
                int name = (int)((layout.ToInt64() >> 16) & 0xFFFF);
                if (!Known.TryGetValue(name, out Func<FakeKeyboardLayout>? rows))
                {
                    continue;
                }

                FakeKeyboardLayout table = rows();
                foreach (Key key in FakeKeyboardLayout.KeysThatWrite)
                {
                    Assert.True(table.TryRead(key, out KeyWriting expected));
                    string read = Written(WindowsKeyboardLayout.Read(key, layout), key);
                    if (read != Written(expected, key))
                    {
                        wrong.Add($"{name:X4} {key}: Windows says {read}, its table {Written(expected, key)}");
                    }
                }
            }

            Assert.Empty(wrong);
        }

        /// <summary>
        /// A key beside the letters sends a second code before its own: its place has 0x80 added.
        /// The numpad's slash shares its own code with the key beside the right Shift, which on a US
        /// keyboard writes a slash as well, and with Shift something else.
        /// </summary>
        [Fact]
        public void An_extended_key_is_read_at_its_own_place()
        {
            IntPtr layout = OfThisComputer().First();

            KeyWriting numpads = WindowsKeyboardLayout.Read(Key.NumpadSlash, layout);
            Assert.Equal('/', numpads.Alone);
            Assert.NotEqual(WindowsKeyboardLayout.Read(Key.Slash, layout).WithShift, numpads.WithShift);
            Assert.Null(WindowsKeyboardLayout.Read(Key.Up, layout).Alone);
        }

        /// <summary>What a key writes, in one line. The numpad's key is held to what it writes alone: Windows gives the same with Shift.</summary>
        private static string Written(KeyWriting writing, Key key) => key == Key.NumpadPeriod
            ? $"{writing.Alone}"
            : $"{writing.Alone}{(writing.IsDead ? " waiting" : string.Empty)}, with Shift {writing.WithShift}, with AltGr {writing.WithAltGr}";

        private static IEnumerable<IntPtr> OfThisComputer()
        {
            var layouts = new IntPtr[GetKeyboardLayoutList(0, null)];
            GetKeyboardLayoutList(layouts.Length, layouts);
            return layouts;
        }

        [DllImport("user32.dll")]
        private static extern int GetKeyboardLayoutList(int count, [Out] IntPtr[]? layouts);
    }
}
