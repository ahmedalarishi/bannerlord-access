using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using BannerlordAccess.Setup.Core;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// The things the setup program can do, independent of how they are shown:
    /// install or repair, check for an update and install it on a yes, point Steam's
    /// Play button at the mod (one graceful Steam close and reopen, since Steam reads
    /// that setting only when it starts), undo that, report status, and hand the
    /// Steam setting over as text for players who prefer Steam's own dialog.
    /// </summary>
    internal sealed class SetupActions
    {
        public const string Version = "0.1.0";

        private readonly string _programDirectory;
        private readonly IUserInterface _ui;

        public SetupActions(string programDirectory, IUserInterface ui)
        {
            _programDirectory = programDirectory;
            _ui = ui;
        }

        public bool Install()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            if (GameInstall.IsGameRunning())
            {
                _ui.Say("Bannerlord is running. Close the game, then try again.");
                return false;
            }

            string? payload = FindPayload();
            if (payload == null)
            {
                _ui.Say("The Modules folder that belongs beside this program is missing. Unpack the whole download and run the setup program from that folder.");
                return false;
            }

            try
            {
                game.InstallFrom(payload, _programDirectory, _ui.Say);
                _ui.Say("Installed into " + game.GameDirectory + ". Next, make Steam's Play button start the game with the mod.");
                return true;
            }
            catch (Exception exception)
            {
                _ui.Say("The installation failed: " + exception.Message);
                return false;
            }
        }

        public bool Status()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            string? version = game.InstalledVersion();
            _ui.Say(version == null
                ? "Bannerlord Access is not installed in " + game.GameDirectory + "."
                : "Bannerlord Access " + version + " is installed in " + game.GameDirectory + ".");
            _ui.Say(game.IsModulePresent(LaunchCommand.HarmonyId) ? "Harmony is installed." : "Harmony is missing.");
            _ui.Say(IsSteamSetUp(game)
                ? "Steam's Play button starts the game with the mod."
                : "Steam's Play button still opens the normal launcher.");
            return true;
        }

        public bool CheckForUpdates(bool askToInstall)
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            string installed = game.InstalledVersion() ?? "v0.0.0";
            _ui.Say("Checking for updates. Installed version " + installed + ".");
            Release? latest = UpdateChecker.FetchLatest(UpdateChecker.DefaultFeedUrl, out string? error);
            if (latest == null)
            {
                _ui.Say(error ?? "No release information came back.");
                return false;
            }

            if (ReleaseFeed.CompareVersions(latest.Tag, installed) <= 0)
            {
                _ui.Say("You have the latest version, " + installed + ".");
                return true;
            }

            _ui.Say("There is a new update, version " + latest.Tag + (latest.Name == null ? "" : ", " + latest.Name) + ".");
            if (latest.ZipUrl == null)
            {
                _ui.Say("The release has no download attached yet.");
                return false;
            }

            if (!askToInstall || !_ui.Ask("Do you want to install it?"))
            {
                return true;
            }

            if (GameInstall.IsGameRunning())
            {
                _ui.Say("Bannerlord is running. Close the game, then try again.");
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
                _ui.Say("Downloading " + (latest.ZipName ?? "the update") + ".");
                UpdateChecker.Download(latest.ZipUrl, zip);
                string unpacked = Path.Combine(work, "unpacked");
                ZipFile.ExtractToDirectory(zip, unpacked);
                string? payload = FindPayloadIn(unpacked);
                if (payload == null)
                {
                    _ui.Say("The download has no Modules folder; nothing was installed.");
                    return false;
                }

                string newProgram = File.Exists(Path.Combine(payload, GameInstall.SetupExeName)) ? payload : _programDirectory;
                game.InstallFrom(payload, newProgram, _ui.Say);
                _ui.Say("Update " + latest.Tag + " installed.");
                return true;
            }
            catch (Exception exception)
            {
                _ui.Say("The update failed: " + exception.Message);
                return false;
            }
        }

        /// <summary>The mod's achievement switch as written in its settings file; false when not installed.</summary>
        public bool AchievementsEnabled()
        {
            GameInstall? game = GameInstall.FromProgramLocation(_programDirectory) ?? GameInstall.FromSteam();
            return game != null && game.IsModInstalled && game.LoadSettings().EnableAchievements;
        }

        /// <summary>Writes the achievement switch; it takes effect the next time the game starts.</summary>
        public bool SetAchievements(bool enabled)
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            if (!game.IsModInstalled)
            {
                _ui.Say("Install the mod first.");
                return false;
            }

            try
            {
                Services.ModSettings settings = game.LoadSettings();
                settings.EnableAchievements = enabled;
                game.SaveSettings(settings);
                _ui.Say(enabled
                    ? "Steam achievements enabled. The mod will skip the game's unofficial-modules check the next time the game starts. Cheats still disable achievements."
                    : "Steam achievements left to the game's own rules, which turn them off while the mod is loaded.");
                return true;
            }
            catch (Exception exception)
            {
                _ui.Say("The setting could not be saved: " + exception.Message);
                return false;
            }
        }

        /// <summary>The exact launch-options line, for pasting into Steam's own dialog.</summary>
        public string? SteamSettingText()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return null;
            }

            if (!File.Exists(game.SetupExe))
            {
                _ui.Say("Install the mod first.");
                return null;
            }

            return LaunchCommand.SteamLaunchOptions(game.SetupExe);
        }

        public bool SetUpSteamPlay()
        {
            GameInstall? game = FindGame();
            if (game == null)
            {
                return false;
            }

            if (!File.Exists(game.SetupExe))
            {
                _ui.Say("Install the mod first.");
                return false;
            }

            if (!TryLocateSteamConfig(out string steam, out string config))
            {
                return false;
            }

            string desired = LaunchCommand.SteamLaunchOptions(game.SetupExe);
            string? current = SteamLocalConfig.GetLaunchOptions(File.ReadAllText(config), SteamLibraries.BannerlordAppId);
            if (current == desired)
            {
                _ui.Say("Steam's Play button already starts the game with the mod.");
                return true;
            }

            if (!string.IsNullOrWhiteSpace(current) && !LaunchCommand.IsOurs(current)
                && !_ui.Ask("Steam already has launch options for Bannerlord: " + current + ". Replace them?"))
            {
                return false;
            }

            return WriteSteamSetting(steam, config, desired,
                "Done. Steam's Play button now starts Bannerlord with Bannerlord Access.");
        }

        public bool UndoSteamPlay()
        {
            if (!TryLocateSteamConfig(out string steam, out string config))
            {
                return false;
            }

            string? current = SteamLocalConfig.GetLaunchOptions(File.ReadAllText(config), SteamLibraries.BannerlordAppId);
            if (!LaunchCommand.IsOurs(current))
            {
                _ui.Say("Steam's Play button is not set up for the mod; nothing to undo.");
                return true;
            }

            return WriteSteamSetting(steam, config, string.Empty,
                "Done. Steam's Play button opens the normal launcher again.");
        }

        private bool WriteSteamSetting(string steam, string config, string value, string doneMessage)
        {
            bool restart = false;
            if (SteamClient.IsRunning())
            {
                if (!_ui.Ask("Steam reads this setting only when it starts, so Steam will close and open again by itself. That takes about half a minute; downloads resume afterwards. Go ahead?"))
                {
                    return false;
                }

                _ui.Say("Closing Steam.");
                if (!SteamClient.Shutdown(steam, TimeSpan.FromSeconds(90)))
                {
                    _ui.Say("Steam did not close. Close it yourself, then try again.");
                    return false;
                }

                restart = true;
            }

            try
            {
                string text = File.ReadAllText(config); // after Steam's exit write
                File.Copy(config, config + ".bannerlordaccess.bak", overwrite: true);
                File.WriteAllText(config, SteamLocalConfig.SetLaunchOptions(text, SteamLibraries.BannerlordAppId, value), new UTF8Encoding(false));
                _ui.Say(doneMessage);
                return true;
            }
            catch (Exception exception)
            {
                _ui.Say("Steam's settings could not be changed: " + exception.Message);
                return false;
            }
            finally
            {
                if (restart)
                {
                    SteamClient.Start(steam);
                    _ui.Say("Steam is starting again.");
                }
            }
        }

        private bool TryLocateSteamConfig(out string steam, out string config)
        {
            steam = SteamClient.SteamPath() ?? string.Empty;
            config = steam.Length == 0 ? string.Empty : SteamClient.LocalConfigPath(steam) ?? string.Empty;
            if (steam.Length == 0 || config.Length == 0)
            {
                _ui.Say("Steam's settings file was not found on this computer.");
                return false;
            }

            return true;
        }

        private static bool IsSteamSetUp(GameInstall game)
        {
            string? steam = SteamClient.SteamPath();
            string? config = steam == null ? null : SteamClient.LocalConfigPath(steam);
            string? current = config == null ? null : SteamLocalConfig.GetLaunchOptions(File.ReadAllText(config), SteamLibraries.BannerlordAppId);
            return LaunchCommand.IsOurs(current) && File.Exists(game.SetupExe);
        }

        private GameInstall? FindGame()
        {
            GameInstall? game = GameInstall.FromProgramLocation(_programDirectory) ?? GameInstall.FromSteam();
            if (game == null)
            {
                _ui.Say("Bannerlord was not found in your Steam libraries. Install the game with Steam first.");
            }

            return game;
        }

        private string? FindPayload()
        {
            // The download: this program at its root, Modules beside it. Running from
            // inside the game (Modules\BannerlordAccess\Setup), the game itself holds the
            // modules already there.
            if (File.Exists(Path.Combine(_programDirectory, "Modules", LaunchCommand.ModId, "SubModule.xml")))
            {
                return _programDirectory;
            }

            return GameInstall.FromProgramLocation(_programDirectory)?.GameDirectory;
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
    }
}
