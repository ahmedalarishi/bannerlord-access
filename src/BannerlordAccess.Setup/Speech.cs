using System;
using System.IO;
using BannerlordAccess.Services;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// Everything the setup program says goes to the console (NVDA reads console text
    /// as it appears) and through Tolk to the running screen reader, with SAPI as the
    /// fallback when none runs — the same speech path as the mod. Speech failing
    /// never stops the program: the console text remains.
    /// </summary>
    internal static class Speech
    {
        private static bool _loaded;
        private static bool _consoleAvailable;

        public static void Initialize(string nativeDirectory, bool consoleAvailable)
        {
            _consoleAvailable = consoleAvailable;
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

        public static void Say(string text)
        {
            if (_consoleAvailable)
            {
                Console.WriteLine(text);
            }

            if (_loaded)
            {
                try
                {
                    TolkNative.Tolk_Output(text, true);
                }
                catch (Exception)
                {
                    // The console line stands on its own.
                }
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
