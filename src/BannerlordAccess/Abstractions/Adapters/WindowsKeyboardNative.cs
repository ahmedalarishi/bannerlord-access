using System;
using System.Runtime.InteropServices;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Windows' own functions about the keyboard's layout (round 164), as Microsoft documents them.
    /// Only <see cref="WindowsKeyboardLayout"/> uses them.
    /// </summary>
    internal static class WindowsKeyboardNative
    {
        private const string User = "user32.dll";

        [DllImport(User)]
        internal static extern IntPtr GetForegroundWindow();

        /// <returns>The thread that made the window; 0 for none.</returns>
        [DllImport(User)]
        internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("kernel32.dll")]
        internal static extern uint GetCurrentProcessId();

        /// <summary>The layout a thread has now; 0 asks for the calling thread's.</summary>
        [DllImport(User)]
        internal static extern IntPtr GetKeyboardLayout(uint thread);

        /// <summary>From one number of a key to another, by the layout's table; what is asked for is in <paramref name="question"/>.</summary>
        [DllImport(User)]
        internal static extern uint MapVirtualKeyExW(uint number, uint question, IntPtr layout);

        /// <summary>The key that writes a character, by the layout's table: its code, and above it what is held.</summary>
        [DllImport(User, CharSet = CharSet.Unicode)]
        internal static extern short VkKeyScanExW(char character, IntPtr layout);

        /// <returns>How many characters the key writes; less than 0 for an accent that waits for the next letter.</returns>
        [DllImport(User, CharSet = CharSet.Unicode)]
        internal static extern int ToUnicodeEx(uint code, uint place, byte[] held, [Out] char[] written, int room, uint flags, IntPtr layout);
    }
}
