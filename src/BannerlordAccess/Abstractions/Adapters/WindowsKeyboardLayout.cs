using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The layout of the player's keyboard, asked of Windows at every question (round 164). The
    /// number of a key is its place: the scan code the keyboard sends, with 0x80 added for a key
    /// that sends a second code before it. So the game's engine numbers the keys (read from the
    /// engine's own library, v1.5.7, whose window takes both from the key's message).
    ///
    /// No question may disturb what the player types. A typed accent, such as a German circumflex,
    /// waits in Windows for its letter. The layout's tables know nothing of it, and they are asked
    /// first. For the rest there is ToUnicodeEx, with the flag that leaves a waiting accent alone:
    /// Windows 10 has it since its version 1607, by Microsoft's documentation.
    /// </summary>
    internal sealed class WindowsKeyboardLayout : IKeyboardLayout
    {
        private const uint SecondCode = 0x80;

        // What MapVirtualKeyEx is asked: a place's code, and a code's character with nothing held.
        private const uint CodeOfAPlace = 3;
        private const uint CharacterOfACode = 2;

        /// <summary>The bit that marks an accent which waits for the next letter.</summary>
        private const uint Waits = 0x80000000;

        private const uint LeaveAWaitingAccentAlone = 4;

        // Windows' codes of keys.
        private const uint Delete = 0x2E;
        private const uint NumpadsDecimal = 0x6E;
        private const int Shift = 0x10;
        private const int Control = 0x11;
        private const int Alt = 0x12;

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
        internal static KeyWriting Read(Key key, IntPtr layout)
        {
            uint place = (uint)key < SecondCode ? (uint)key : 0xE000 | ((uint)key - SecondCode);
            uint code = WindowsKeyboardNative.MapVirtualKeyExW(place, CodeOfAPlace, layout);
            if (code == Delete && (uint)key < SecondCode)
            {
                // The numpad's decimal key deletes while NumLock is off, and its place has that code.
                code = NumpadsDecimal;
            }

            char? alone = Alone(code, place, layout, out bool isDead);
            return new KeyWriting(alone, isDead, Written(code, place, layout, out _, Shift), Written(code, place, layout, out _, Control, Alt));
        }

        /// <summary>The layout belongs to a thread: the one of the window in front, where that is the game's. While another program is in front, the calling thread's.</summary>
        private static uint ThreadOfTheGamesWindow()
        {
            uint thread = WindowsKeyboardNative.GetWindowThreadProcessId(WindowsKeyboardNative.GetForegroundWindow(), out uint process);
            return process == WindowsKeyboardNative.GetCurrentProcessId() ? thread : 0;
        }

        private static char? Alone(uint code, uint place, IntPtr layout, out bool isDead)
        {
            uint said = WindowsKeyboardNative.MapVirtualKeyExW(code, CharacterOfACode, layout);
            var character = (char)(said & 0xFFFF);
            isDead = (said & Waits) != 0;
            if (code < 'A' || code > 'Z')
            {
                return character == 0 ? (char?)null : character;
            }

            // The codes A to Z are said to write their own letter on every layout. A Lithuanian
            // keyboard has another one there, and a Russian one all others.
            char letter = char.ToLowerInvariant(character);
            return WindowsKeyboardNative.VkKeyScanExW(letter, layout) == (short)code ? letter : Written(code, place, layout, out isDead);
        }

        /// <summary>What the key writes with these held. An accent that waits stands before it, so the last character is the key's own.</summary>
        private static char? Written(uint code, uint place, IntPtr layout, out bool isDead, params int[] held)
        {
            var state = new byte[256];
            foreach (int key in held)
            {
                state[key] = 0x80;
            }

            var written = new char[8];
            int count = WindowsKeyboardNative.ToUnicodeEx(code, place, state, written, written.Length, LeaveAWaitingAccentAlone, layout);
            isDead = count < 0;
            return count == 0 ? (char?)null : written[Math.Abs(count) - 1];
        }
    }
}
