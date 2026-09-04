using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using BannerlordAccess.Setup.Core;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// Bannerlord Access setup, experimental. Opened by hand it is a spoken menu:
    /// install or repair the mod, check GitHub for an update and install it on a yes,
    /// point Steam's Play button at the mod, take that back, exit. Run by Steam with
    /// the play verb it shows nothing and starts the game with the mod. Built as a
    /// windowed program so the play verb has no console; the menu allocates one so
    /// NVDA reads it, and everything is spoken through Tolk as well.
    /// </summary>
    internal static class Program
    {
        private const string Version = "0.1.0";

        private static readonly string ProgramDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], LaunchCommand.PlayVerb, StringComparison.OrdinalIgnoreCase))
            {
                Speech.Initialize(ProgramDirectory, consoleAvailable: false);
                try
                {
                    return GameLauncher.Play(ProgramDirectory);
                }
                finally
                {
                    Speech.Shutdown();
                }
            }

            // The menu needs a window to read: the parent's console when started from
            // one, a new one otherwise. The quiet verbs make do with whatever standard
            // output they were given (a terminal, a pipe), so scripts can read them.
            bool attached = AttachConsole(-1);
            if (!attached && args.Length == 0)
            {
                AllocConsole();
            }

            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch (Exception)
            {
                // No console and no redirection: speech alone.
            }

            Speech.Initialize(ProgramDirectory, consoleAvailable: true);
            try
            {
                if (args.Length > 0)
                {
                    return RunVerb(args[0]);
                }

                return Menu();
            }
            finally
            {
                Speech.Shutdown();
            }
        }

        /// <summary>Quiet verbs for scripts and tests: install, check, status.</summary>
        private static int RunVerb(string verb)
        {
            switch (verb.ToLowerInvariant())
            {
                case "install":
                    return Install() ? 0 : 1;
                case "check":
                    return CheckForUpdates(askToInstall: false) ? 0 : 1;
                case "status":
                    return Status() ? 0 : 1;
                default:
                    Speech.Say("Unknown option: " + verb + ". Use install, check, status, or play.");
                    return 1;
            }
        }

        private static int Menu()
        {
            Speech.Say("Bannerlord Access setup, experimental version " + Version + ".");
            while (true)
            {
                Speech.Say("Press 1 to install or repair the mod. 2 to check for updates. 3 to make Steam's Play button start the game with the mod. 4 to undo that. 5 to exit.");
                char key = ReadKey();
                switch (key)
                {
                    case '1':
                        Install();
                        break;
                    case '2':
                        CheckForUpdates(askToInstall: true);
                        break;
                    case '3':
                        SetUpSteamPlay();
                        break;
                    case '4':
                        UndoSteamPlay();
                        break;
                    case '5':
                    case '':
                        Speech.Say("Goodbye.");
                        return 0;
                    default:
                        break;
                }
            }
        }

        private static GameInstall? FindGame()
        {
            GameInstall? game = GameInstall.FromProgramLocation(ProgramDirectory) ?? GameInstall.FromSteam();
            if (game == null)
            {
                Speech.Say("Bannerlord was not found in your Steam libraries. Install the game with Steam first.");
            }

            return game;
        }

        private static bool Install()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            if (GameInstall.IsGameRunning())
            {
                Speech.Say("Bannerlord is running. Close the game, then try again.");
                return false;
            }

            string payload = FindPayload();
            if (payload == null)
            {
                Speech.Say("The Modules folder that belongs beside this program is missing. Unpack the whole download and run the setup program from that folder.");
                return false;
            }

            try
            {
                game.InstallFrom(payload, ProgramDirectory, Speech.Say);
                Speech.Say("Installed into " + game.GameDirectory + ". Press 3 next to make Steam's Play button start the game with the mod.");
                return true;
            }
            catch (Exception exception)
            {
                Speech.Say("The installation failed: " + exception.Message);
                return false;
            }
        }

        private static string FindPayload()
        {
            // The download: the setup program at its root, Modules beside it. Running
            // from inside the game (Modules\BannerlordAccess\Setup), the game itself is
            // the payload of the modules already there.
            if (File.Exists(Path.Combine(ProgramDirectory, "Modules", LaunchCommand.ModId, "SubModule.xml")))
            {
                return ProgramDirectory;
            }

            GameInstall? here = GameInstall.FromProgramLocation(ProgramDirectory);
            return here?.GameDirectory ?? null!;
        }

        private static bool Status()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            string? version = game.InstalledVersion();
            Speech.Say(version == null
                ? "Bannerlord Access is not installed in " + game.GameDirectory + "."
                : "Bannerlord Access " + version + " is installed in " + game.GameDirectory + ".");
            Speech.Say(game.IsModulePresent(LaunchCommand.HarmonyId) ? "Harmony is installed." : "Harmony is missing.");
            string? steam = SteamClient.SteamPath();
            string? config = steam == null ? null : SteamClient.LocalConfigPath(steam);
            string? current = config == null ? null : SteamLocalConfig.GetLaunchOptions(File.ReadAllText(config), SteamLibraries.BannerlordAppId);
            Speech.Say(LaunchCommand.IsOurs(current)
                ? "Steam's Play button starts the game with the mod."
                : "Steam's Play button still opens the normal launcher.");
            return true;
        }

        private static bool CheckForUpdates(bool askToInstall)
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            string installed = game.InstalledVersion() ?? "v0.0.0";
            Speech.Say("Checking for updates. Installed version " + installed + ".");
            Release? latest = UpdateChecker.FetchLatest(UpdateChecker.DefaultFeedUrl, out string? error);
            if (latest == null)
            {
                Speech.Say(error ?? "No release information came back.");
                return false;
            }

            if (ReleaseFeed.CompareVersions(latest.Tag, installed) <= 0)
            {
                Speech.Say("You have the latest version, " + installed + ".");
                return true;
            }

            Speech.Say("There is a new update, version " + latest.Tag + (latest.Name == null ? "" : ", " + latest.Name) + ".");
            if (latest.ZipUrl == null)
            {
                Speech.Say("The release has no download attached yet.");
                return false;
            }

            if (!askToInstall || !AskYesNo("Do you want to install it?"))
            {
                return true;
            }

            if (GameInstall.IsGameRunning())
            {
                Speech.Say("Bannerlord is running. Close the game, then try again.");
                return false;
            }

            string work = Path.Combine(Path.GetTempPath(), "BannerlordAccess-update");
            try
            {
                if (Directory.Exists(work))
                {
                    Directory.Delete(work, recursive: true);
                }

                Directory.CreateDirectory(work);
                string zip = Path.Combine(work, latest.ZipName ?? "update.zip");
                Speech.Say("Downloading " + (latest.ZipName ?? "the update") + ".");
                UpdateChecker.Download(latest.ZipUrl, zip);
                string unpacked = Path.Combine(work, "unpacked");
                ZipFile.ExtractToDirectory(zip, unpacked);
                string? payload = FindPayloadIn(unpacked);
                if (payload == null)
                {
                    Speech.Say("The download has no Modules folder; nothing was installed.");
                    return false;
                }

                string newProgram = File.Exists(Path.Combine(payload, GameInstall.SetupExeName)) ? payload : ProgramDirectory;
                game.InstallFrom(payload, newProgram, Speech.Say);
                Speech.Say("Update " + latest.Tag + " installed.");
                return true;
            }
            catch (Exception exception)
            {
                Speech.Say("The update failed: " + exception.Message);
                return false;
            }
        }

        private static string? FindPayloadIn(string unpacked)
        {
            if (Directory.Exists(Path.Combine(unpacked, "Modules")))
            {
                return unpacked;
            }

            foreach (string folder in Directory.GetDirectories(unpacked))
            {
                if (Directory.Exists(Path.Combine(folder, "Modules")))
                {
                    return folder;
                }
            }

            return null;
        }

        private static bool SetUpSteamPlay()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            if (!File.Exists(game.SetupExe))
            {
                Speech.Say("Install the mod first, with option 1.");
                return false;
            }

            string? steam = SteamClient.SteamPath();
            string? config = steam == null ? null : SteamClient.LocalConfigPath(steam);
            if (steam == null || config == null)
            {
                Speech.Say("Steam's settings file was not found on this computer.");
                return false;
            }

            string desired = LaunchCommand.SteamLaunchOptions(game.SetupExe);
            string text = File.ReadAllText(config);
            string? current = SteamLocalConfig.GetLaunchOptions(text, SteamLibraries.BannerlordAppId);
            if (current == desired)
            {
                Speech.Say("Steam's Play button already starts the game with the mod.");
                return true;
            }

            if (!string.IsNullOrWhiteSpace(current) && !LaunchCommand.IsOurs(current))
            {
                if (!AskYesNo("Steam already has launch options for Bannerlord: " + current + ". Replace them?"))
                {
                    return false;
                }
            }

            bool restart = false;
            if (SteamClient.IsRunning())
            {
                if (!AskYesNo("Steam must be closed to change this, and it will be started again afterwards. Close Steam now?"))
                {
                    return false;
                }

                Speech.Say("Closing Steam.");
                if (!SteamClient.Shutdown(steam, TimeSpan.FromSeconds(90)))
                {
                    Speech.Say("Steam did not close. Close it yourself, then try again.");
                    return false;
                }

                restart = true;
            }

            try
            {
                text = File.ReadAllText(config); // re-read after Steam's exit write
                File.Copy(config, config + ".bannerlordaccess.bak", overwrite: true);
                File.WriteAllText(config, SteamLocalConfig.SetLaunchOptions(text, SteamLibraries.BannerlordAppId, desired), new UTF8Encoding(false));
                Speech.Say("Done. Steam's Play button now starts Bannerlord with Bannerlord Access.");
            }
            catch (Exception exception)
            {
                Speech.Say("Steam's settings could not be changed: " + exception.Message);
                return false;
            }
            finally
            {
                if (restart)
                {
                    SteamClient.Start(steam);
                    Speech.Say("Steam is starting again.");
                }
            }

            return true;
        }

        private static bool UndoSteamPlay()
        {
            string? steam = SteamClient.SteamPath();
            string? config = steam == null ? null : SteamClient.LocalConfigPath(steam);
            if (steam == null || config == null)
            {
                Speech.Say("Steam's settings file was not found on this computer.");
                return false;
            }

            string? current = SteamLocalConfig.GetLaunchOptions(File.ReadAllText(config), SteamLibraries.BannerlordAppId);
            if (!LaunchCommand.IsOurs(current))
            {
                Speech.Say("Steam's Play button is not set up for the mod; nothing to undo.");
                return true;
            }

            bool restart = false;
            if (SteamClient.IsRunning())
            {
                if (!AskYesNo("Steam must be closed to change this, and it will be started again afterwards. Close Steam now?"))
                {
                    return false;
                }

                Speech.Say("Closing Steam.");
                if (!SteamClient.Shutdown(steam, TimeSpan.FromSeconds(90)))
                {
                    Speech.Say("Steam did not close. Close it yourself, then try again.");
                    return false;
                }

                restart = true;
            }

            try
            {
                string text = File.ReadAllText(config);
                File.Copy(config, config + ".bannerlordaccess.bak", overwrite: true);
                File.WriteAllText(config, SteamLocalConfig.SetLaunchOptions(text, SteamLibraries.BannerlordAppId, string.Empty), new UTF8Encoding(false));
                Speech.Say("Done. Steam's Play button opens the normal launcher again.");
            }
            catch (Exception exception)
            {
                Speech.Say("Steam's settings could not be changed: " + exception.Message);
                return false;
            }
            finally
            {
                if (restart)
                {
                    SteamClient.Start(steam);
                    Speech.Say("Steam is starting again.");
                }
            }

            return true;
        }

        private static bool AskYesNo(string question)
        {
            Speech.Say(question + " Press Y for yes or N for no.");
            while (true)
            {
                char key = ReadKey();
                if (key == 'y' || key == 'Y')
                {
                    Speech.Say("Yes.");
                    return true;
                }

                if (key == 'n' || key == 'N' || key == '')
                {
                    Speech.Say("No.");
                    return false;
                }
            }
        }

        private static char ReadKey()
        {
            try
            {
                return Console.ReadKey(intercept: true).KeyChar;
            }
            catch (InvalidOperationException)
            {
                // No console to read from (input redirected): read a line instead.
                string? line = Console.ReadLine();
                return string.IsNullOrEmpty(line) ? '' : line![0];
            }
        }
    }
}
