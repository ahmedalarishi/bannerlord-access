using System;
using System.IO;
using BannerlordAccess.Services;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// Speech through Tolk to the running screen reader, with SAPI as the fallback when
    /// none runs — the same speech path as the mod. The libraries are carried inside
    /// the program (EmbeddedNatives) and unpacked to the user's profile before loading,
    /// so the program is a single file. Speech failing never stops the program: the
    /// window's message log and the console text remain, and the reason is kept for
    /// the window to show.
    /// </summary>
    internal static class Speech
    {
        private static bool _loaded;

        /// <summary>Why speech is not available, for the message log; null while it works.</summary>
        public static string? Unavailable { get; private set; }

        public static void Initialize(string version)
        {
            try
            {
                string? directory = EmbeddedNatives.ExtractTo(EmbeddedNatives.DefaultDirectory(version), out string? error);
                if (directory == null)
                {
                    Unavailable = "The speech library could not be unpacked: " + error;
                    return;
                }

                foreach (string fileName in EmbeddedNatives.FileNames)
                {
                    if (TolkNative.LoadLibraryW(Path.Combine(directory, fileName)) == IntPtr.Zero)
                    {
                        Unavailable = "The speech library " + fileName + " could not be loaded.";
                        return;
                    }
                }

                TolkNative.Tolk_TrySAPI(true);
                TolkNative.Tolk_Load();
                _loaded = TolkNative.Tolk_IsLoaded();
                if (!_loaded)
                {
                    Unavailable = "The speech library did not start.";
                }
            }
            catch (Exception exception)
            {
                _loaded = false;
                Unavailable = "Speech is not available: " + exception.Message;
            }
        }

        public static void Speak(string text)
        {
            if (!_loaded)
            {
                return;
            }

            try
            {
                TolkNative.Tolk_Output(text, true);
            }
            catch (Exception)
            {
                // The visible text stands on its own.
            }
        }

        public static void Shutdown()
        {
            if (_loaded)
            {
                try
                {
                    TolkNative.Tolk_Unload();
                }
                catch (Exception)
                {
                }

                _loaded = false;
            }
        }
    }
}
