using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using BannerlordAccess.Setup.Core;
using Microsoft.Win32;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// The Steam client on this machine: where it is (the registry), which library
    /// holds Bannerlord (libraryfolders.vdf), which account's localconfig.vdf to edit
    /// (loginusers.vdf, newest login first), whether it is running, and the graceful
    /// shutdown and restart the launch-options edit needs — Steam rewrites
    /// localconfig.vdf on exit, so the file is only safe to change while it is closed.
    /// </summary>
    internal static class SteamClient
    {
        private const long SteamId64Base = 76561197960265728L;

        public static string? SteamPath()
        {
            try
            {
                string? path = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
                if (string.IsNullOrEmpty(path))
                {
                    path = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string;
                }

                if (string.IsNullOrEmpty(path))
                {
                    return null;
                }

                string normalized = path!.Replace('/', '\\');
                return Directory.Exists(normalized) ? normalized : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string? FindGameDirectory(string steamPath)
        {
            string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf))
            {
                return null;
            }

            string? library = SteamLibraries.FindLibraryForApp(File.ReadAllText(vdf), SteamLibraries.BannerlordAppId);
            if (library == null)
            {
                return null;
            }

            string game = SteamLibraries.GameDirectory(library);
            return File.Exists(Path.Combine(game, "bin", "Win64_Shipping_Client", "Bannerlord.exe")) ? game : null;
        }

        /// <summary>The Steam library folder that contains a game folder, or null.</summary>
        public static string? LibraryOf(string gameDirectory)
        {
            // {library}\steamapps\common\{game}
            DirectoryInfo? common = Directory.GetParent(gameDirectory);
            DirectoryInfo? steamapps = common?.Parent;
            DirectoryInfo? library = steamapps?.Parent;
            return steamapps != null && string.Equals(steamapps.Name, "steamapps", StringComparison.OrdinalIgnoreCase)
                ? library?.FullName
                : null;
        }

        /// <summary>The localconfig.vdf of the account that logged in most recently.</summary>
        public static string? LocalConfigPath(string steamPath)
        {
            string userdata = Path.Combine(steamPath, "userdata");
            if (!Directory.Exists(userdata))
            {
                return null;
            }

            string? accountId = MostRecentAccountId(steamPath);
            if (accountId != null)
            {
                string candidate = Path.Combine(userdata, accountId, "config", "localconfig.vdf");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            string? newest = null;
            DateTime newestTime = DateTime.MinValue;
            foreach (string folder in Directory.GetDirectories(userdata))
            {
                string candidate = Path.Combine(folder, "config", "localconfig.vdf");
                if (File.Exists(candidate) && File.GetLastWriteTimeUtc(candidate) > newestTime)
                {
                    newest = candidate;
                    newestTime = File.GetLastWriteTimeUtc(candidate);
                }
            }

            return newest;
        }

        public static bool IsRunning() => Process.GetProcessesByName("steam").Length > 0;

        public static string ExePath(string steamPath) => Path.Combine(steamPath, "steam.exe");

        /// <summary>Asks Steam to exit and waits for it; true once no Steam process remains.</summary>
        public static bool Shutdown(string steamPath, TimeSpan timeout)
        {
            try
            {
                using (Process.Start(new ProcessStartInfo(ExePath(steamPath), "-shutdown") { UseShellExecute = false }))
                {
                }
            }
            catch (Exception)
            {
                return false;
            }

            DateTime deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (!IsRunning())
                {
                    Thread.Sleep(2000); // let the file writes settle
                    return true;
                }

                Thread.Sleep(500);
            }

            return !IsRunning();
        }

        public static void Start(string steamPath)
        {
            try
            {
                using (Process.Start(new ProcessStartInfo(ExePath(steamPath)) { UseShellExecute = true }))
                {
                }
            }
            catch (Exception)
            {
                // The user can start Steam by hand.
            }
        }

        /// <summary>The Workshop copy of a module by id, under the library that holds the game.</summary>
        public static string? WorkshopModuleDirectory(string gameDirectory, string moduleId)
        {
            string? library = LibraryOf(gameDirectory);
            if (library == null)
            {
                return null;
            }

            string content = Path.Combine(library, "steamapps", "workshop", "content", SteamLibraries.BannerlordAppId);
            if (!Directory.Exists(content))
            {
                return null;
            }

            foreach (string item in Directory.GetDirectories(content))
            {
                string manifest = Path.Combine(item, "SubModule.xml");
                if (File.Exists(manifest)
                    && string.Equals(ModuleManifest.ReadId(File.ReadAllText(manifest)), moduleId, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
        }

        private static string? MostRecentAccountId(string steamPath)
        {
            string loginUsers = Path.Combine(steamPath, "config", "loginusers.vdf");
            if (!File.Exists(loginUsers))
            {
                return null;
            }

            try
            {
                List<VdfScanner.Token> tokens = VdfScanner.Tokenize(File.ReadAllText(loginUsers));
                if (!VdfScanner.TryFindBlock(tokens, new[] { "users" }, out int open, out int close))
                {
                    return null;
                }

                string? bestId = null;
                long bestTimestamp = -1;
                int depth = 0;
                for (int i = open + 1; i < close; i++)
                {
                    VdfScanner.Token token = tokens[i];
                    if (token.Kind == VdfScanner.TokenKind.Open)
                    {
                        depth++;
                        continue;
                    }

                    if (token.Kind == VdfScanner.TokenKind.Close)
                    {
                        depth--;
                        continue;
                    }

                    if (depth != 0 || i + 1 >= close || tokens[i + 1].Kind != VdfScanner.TokenKind.Open
                        || !long.TryParse(token.Text, out long steamId64))
                    {
                        continue;
                    }

                    if (!VdfScanner.TryFindChildBlock(tokens, i, close, token.Text, out int userOpen, out int userClose))
                    {
                        continue;
                    }

                    long timestamp = 0;
                    if (VdfScanner.TryFindChildValue(tokens, userOpen, userClose, "Timestamp", out _, out int valueIndex))
                    {
                        long.TryParse(tokens[valueIndex].Text, out timestamp);
                    }

                    if (VdfScanner.TryFindChildValue(tokens, userOpen, userClose, "MostRecent", out _, out int recentIndex)
                        && tokens[recentIndex].Text == "1")
                    {
                        timestamp = long.MaxValue;
                    }

                    if (timestamp > bestTimestamp)
                    {
                        bestTimestamp = timestamp;
                        bestId = (steamId64 - SteamId64Base).ToString();
                    }

                    i = userClose;
                }

                return bestId;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
