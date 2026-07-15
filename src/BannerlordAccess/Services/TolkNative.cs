using System;
using System.Runtime.InteropServices;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Raw P/Invoke surface of Tolk.dll (C API, cdecl, UTF-16 strings, C99 one-byte bools).
    /// Only TolkSpeechProvider may touch this class.
    /// </summary>
    internal static class TolkNative
    {
        private const string Dll = "Tolk.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Tolk_Load();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Tolk_Unload();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool Tolk_IsLoaded();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Tolk_TrySAPI([MarshalAs(UnmanagedType.I1)] bool trySapi);

        /// <returns>Pointer to a static wide string naming the active screen reader, or null.</returns>
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr Tolk_DetectScreenReader();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool Tolk_HasSpeech();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool Tolk_Output(
            [MarshalAs(UnmanagedType.LPWStr)] string str,
            [MarshalAs(UnmanagedType.I1)] bool interrupt);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool Tolk_Silence();

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern IntPtr LoadLibraryW(string path);
    }
}
