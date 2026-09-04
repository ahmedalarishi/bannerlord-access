using System;
using System.IO;
using BannerlordAccess.Services;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// Speech through Tolk to the running screen reader, with SAPI as the fallback when
    /// none runs — the same speech path as the mod. Speech failing never stops the
    /// program: the window's message log and the console text remain.
    /// </summary>
    internal static class Speech
    {
        private static bool _loaded;

        public static void Initialize(string nativeDirectory)
        {
            try
            {
                Preload(nativeDirectory, "nvdaControllerClient64.dll");
                Preload(nativeDirectory, "SAAPI64.dll");
                if (!Preload(nativeDirectory, "Tolk.dll"))
                {
                    return;
                }

                TolkNative.Tolk_TrySAPI(true);
                TolkNative.Tolk_Load();
                _loaded = TolkNative.Tolk_IsLoaded();
            }
            catch (Exception)
            {
                _loaded = false;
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

        private static bool Preload(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            return File.Exists(path) && TolkNative.LoadLibraryW(path) != IntPtr.Zero;
        }
    }
}
