using System;
using System.IO;
using System.Runtime.InteropServices;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Tolk-backed speech provider. The native DLLs live in the module's bin folder, which is
    /// not on the process's default DLL search path, so each one is preloaded by absolute path
    /// before the first P/Invoke. Single-threaded by contract: call only from the game's main
    /// thread (Tolk and SAPI are not thread-safe).
    /// </summary>
    public sealed class TolkSpeechProvider : ISpeechProvider
    {
        private readonly string _nativeDirectory;
        private readonly LogService _log;
        private bool _loaded;

        public TolkSpeechProvider(string nativeDirectory, LogService log)
        {
            _nativeDirectory = nativeDirectory;
            _log = log;
        }

        public string? DetectedScreenReader { get; private set; }

        public bool Initialize()
        {
            // Optional clients first: Tolk looks them up only when the matching reader runs.
            Preload("nvdaControllerClient64.dll", required: false);

            // The System Access client is not carried since round 104 (the bundled build had
            // no license text). Tolk still looks for it by this name, and its makers publish
            // the library themselves now: a System Access user who puts it here is served.
            Preload("SAAPI64.dll", required: false);
            if (!Preload("Tolk.dll", required: true))
            {
                return false;
            }

            TolkNative.Tolk_TrySAPI(true); // SAPI fallback so speech works with no screen reader running.
            TolkNative.Tolk_Load();
            if (!TolkNative.Tolk_IsLoaded())
            {
                _log.Error("Tolk_Load completed but Tolk reports not loaded.");
                return false;
            }

            IntPtr readerName = TolkNative.Tolk_DetectScreenReader();
            DetectedScreenReader = readerName == IntPtr.Zero ? null : Marshal.PtrToStringUni(readerName);

            if (!TolkNative.Tolk_HasSpeech())
            {
                _log.Error(
                    "Tolk loaded but no speech output is available (no screen reader detected and SAPI unavailable). " +
                    $"Detected reader: {DetectedScreenReader ?? "none"}.");
                return false;
            }

            _loaded = true;
            return true;
        }

        public void Speak(string text, bool interrupt)
        {
            if (!TolkNative.Tolk_Output(text, interrupt))
            {
                _log.Warn($"Tolk_Output returned false for: \"{text}\".");
            }
        }

        public void Silence()
        {
            TolkNative.Tolk_Silence();
        }

        public void Dispose()
        {
            if (_loaded)
            {
                _loaded = false;
                TolkNative.Tolk_Unload();
            }
        }

        private bool Preload(string fileName, bool required)
        {
            string path = Path.Combine(_nativeDirectory, fileName);
            if (!File.Exists(path))
            {
                if (required)
                {
                    _log.Error($"Required native library missing: {path}");
                }
                else
                {
                    _log.Debug($"Optional native library not present (fine unless its reader is used): {path}");
                }

                return false;
            }

            if (TolkNative.LoadLibraryW(path) == IntPtr.Zero)
            {
                int errorCode = Marshal.GetLastWin32Error();
                _log.Error($"LoadLibrary failed for {path} (Win32 error {errorCode}).");
                return false;
            }

            return true;
        }
    }
}
