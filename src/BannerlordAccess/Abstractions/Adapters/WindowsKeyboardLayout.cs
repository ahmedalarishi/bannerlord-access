using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The layout of the player's keyboard, asked of Windows at every question (round 164). What
    /// the answers mean is Services/KeyboardTableReader.cs.
    ///
    /// No question may disturb what the player types. A typed accent, such as a German circumflex,
    /// waits in Windows for its letter. The layout's tables know nothing of it, and they are asked
    /// first. For the rest there is ToUnicodeEx, with the flag that leaves a waiting accent alone:
    /// Windows 10 has it since its version 1607, by Microsoft's documentation.
    /// </summary>
    internal sealed class WindowsKeyboardLayout : IKeyboardLayout
    {
        private readonly LogService _log;

        internal WindowsKeyboardLayout(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public bool TryRead(Key key, out KeyWriting writing)
        {
            writing = default;
            try
            {
                IntPtr layout = WindowsKeyboardNative.GetKeyboardLayout(ThreadOfTheGamesWindow());
                if (layout == IntPtr.Zero)
                {
                    _log.WarnOnce("Windows named no keyboard layout: every key is said by its name on a US keyboard.");
                    return false;
                }

                writing = Read(key, layout);
                return true;
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The keyboard's layout could not be read (WindowsKeyboardLayout.TryRead): every key is said by its name on a US keyboard.", exception);
                return false;
            }
        }

        /// <summary>What a key writes on one layout.</summary>
        internal static KeyWriting Read(Key key, IntPtr layout) => KeyboardTableReader.Read(key, new Tables(layout));

        /// <summary>The layout belongs to a thread: the one of the window in front, where that is the game's. While another program is in front, the calling thread's.</summary>
        private static uint ThreadOfTheGamesWindow()
        {
            uint thread = WindowsKeyboardNative.GetWindowThreadProcessId(WindowsKeyboardNative.GetForegroundWindow(), out uint process);
            return process == WindowsKeyboardNative.GetCurrentProcessId() ? thread : 0;
        }

        /// <summary>One layout's tables, each question the function of Windows that answers it.</summary>
        private sealed class Tables : IKeyboardTables
        {
            // What MapVirtualKeyEx is asked: a place's code, and a code's character with nothing held.
            private const uint CodeOfAPlace = 3;
            private const uint CharacterOfACode = 2;

            private const uint LeaveAWaitingAccentAlone = 4;

            private readonly IntPtr _layout;

            internal Tables(IntPtr layout)
            {
                _layout = layout;
            }

            public uint CodeAt(uint place) => WindowsKeyboardNative.MapVirtualKeyExW(place, CodeOfAPlace, _layout);

            public uint CharacterOf(uint code) => WindowsKeyboardNative.MapVirtualKeyExW(code, CharacterOfACode, _layout);

            public short CodeThatWrites(char character) => WindowsKeyboardNative.VkKeyScanExW(character, _layout);

            public int Written(uint code, uint place, byte[] held, char[] written) =>
                WindowsKeyboardNative.ToUnicodeEx(code, place, held, written, written.Length, LeaveAWaitingAccentAlone, _layout);
        }
    }
}
