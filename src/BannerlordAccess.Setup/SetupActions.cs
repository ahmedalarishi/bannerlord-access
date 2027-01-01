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
    /// Round 95 (the user's ask): the program is one file to download. Installing
    /// fetches the mod's package from the project's latest release; an unpacked
    /// package beside the program is used instead when there is one (offline installs).
    /// </summary>
    internal sealed class SetupActions
    {
        public const string Version = "0.1.0";

        private readonly string _programDirectory;
        private readonly IUserInterface _ui;
        private readonly string _feedUrl;

        public SetupActions(string programDirectory, IUserInterface ui, string? feedUrl = null)
        {
            _programDirectory = programDirectory;
            _ui = ui;
            _feedUrl = string.IsNullOrWhiteSpace(feedUrl) ? UpdateChecker.DefaultFeedUrl : feedUrl!;
        }

        /// <summary>This program's own file: what gets placed in the module folder when a release offers no newer one.</summary>
        private string RunningExe => Path.Combine(_programDirectory, GameInstall.SetupExeName);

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

            try
            {
                // An unpacked package beside the program installs without a download.
                // Otherwise the newest release is fetched, which is also what a repair
                // is: the mod's files written afresh. With no release to fetch (no
                // connection, or none published yet), a mod that is already installed
                // is checked in place: Harmony and the setup program's own copy.
                string? beside = FindPackageBesideProgram();
                if (beside != null)
                {
                    game.InstallFrom(beside, RunningExe, _ui.Say);
                }
                else
                {
                    _ui.Say("Looking for the newest version of the mod.");
                    Release? latest = UpdateChecker.FetchLatest(_feedUrl, out string? error);
                    if (latest != null)
                    {
                        if (!DownloadAndInstall(game, latest))
                        {
                            return false;
                        }
                    }
                    else
                    {
                        _ui.Say(error ?? "No release information came back.");
                        if (!game.IsModInstalled)
                        {
                            return false;
                        }

                        _ui.Say("Checking what is already installed instead.");
                        game.InstallFrom(game.GameDirectory, RunningExe, _ui.Say);
                    }
                }

                _ui.Say("Installed into " + game.GameDirectory + ". Next, make Steam's Play button start the game with the mod.");
                return true;
            }
            catch (Exception exception)
            {
                _ui.Say("The installation failed: " + exception.Message);
                return false;
            }
        }

        /// <summary>
        /// Downloads a release's mod package, unpacks it and installs from it; the setup
        /// program placed in the module folder is the release's own when it carries one,
        /// else this program. Says what it does; false when the release has no package.
        /// </summary>
        private bool DownloadAndInstall(GameInstall game, Release release)
        {
            if (release.ZipUrl == null)
            {
                _ui.Say("Version " + release.Tag + " has no download attached yet.");
                return false;
            }

            string work = Path.Combine(Path.GetTempPath(), "BannerlordAccess-download");
            if (Directory.Exists(work))
            {
                Directory.Delete(work, recursive: true);
            }

            Directory.CreateDirectory(work);
            try
            {
                string zip = Path.Combine(work, release.ZipName ?? "mod.zip");
                _ui.Say("Downloading Bannerlord Access " + release.Tag + ".");
                UpdateChecker.Download(release.ZipUrl, zip, _ui.Say);
                if (!Checked(zip, release.ZipSha256, "the mod's package"))
                {
                    return false;
                }

                string unpacked = Path.Combine(work, "unpacked");
                ZipFile.ExtractToDirectory(zip, unpacked);
                string? payload = FindPayloadIn(unpacked);
                if (payload == null)
                {
                    _ui.Say("The download has no Modules folder; nothing was installed.");
                    return false;
                }

                string setup = RunningExe;
                if (release.SetupUrl != null)
                {
                    string fetched = Path.Combine(work, GameInstall.SetupExeName);
                    UpdateChecker.Download(release.SetupUrl, fetched, _ui.Say);
                    if (!Checked(fetched, release.SetupSha256, "the setup program"))
                    {
                        return false;
                    }

                    setup = fetched;
                }

                game.InstallFrom(payload, setup, _ui.Say);
                return true;
            }
            finally
            {
                try
                {
                    Directory.Delete(work, recursive: true);
                }
                catch (Exception)
                {
                    // Temporary files Windows will clear; never a reason to fail an install.
                }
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
            if (game.IsModulePresent(LaunchCommand.WarSailsId))
            {
                _ui.Say(StartsWithWarSails()
                    ? "War Sails is installed, and the mod starts the game with it."
                    : "War Sails is installed, and the mod starts the game without it.");
            }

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
            Release? latest = UpdateChecker.FetchLatest(_feedUrl, out string? error);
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

            try
            {
                if (!DownloadAndInstall(game, latest))
                {
                    return false;
                }

                _ui.Say("Update " + latest.Tag + " installed.");
                return true;
            }
            catch (Exception exception)
            {
                _ui.Say("The update failed: " + exception.Message);
                return false;
            }
        }

        /// <summary>The mod's achievement switch as written in its settings file.</summary>
        public bool AchievementsEnabled() => IsOn(settings => settings.EnableAchievements);

        /// <summary>Writes the achievement switch; it takes effect the next time the game starts.</summary>
        public bool SetAchievements(bool enabled) => Write(
            settings => settings.EnableAchievements = enabled,
            enabled
                ? "Steam achievements enabled. The mod will skip the game's unofficial-modules check the next time the game starts. Cheats still disable achievements."
                : "Steam achievements left to the game's own rules, which turn them off while the mod is loaded.");

        /// <summary>Whether the paid expansion lies in the game's folder: the window shows its box only then.</summary>
        public bool IsWarSailsInstalled()
        {
            GameInstall? game = GameInstall.FromProgramLocation(_programDirectory) ?? GameInstall.FromSteam();
            return game != null && game.IsModulePresent(LaunchCommand.WarSailsId);
        }

        /// <summary>Whether the mod starts the game with the expansion, as written in the mod's settings file.</summary>
        public bool StartsWithWarSails() => IsOn(settings => settings.StartWithWarSails);

        /// <summary>Writes whether the mod starts the game with the expansion; it takes effect the next time the game starts.</summary>
        public bool SetStartWithWarSails(bool wanted)
        {
            if (wanted && !IsWarSailsInstalled())
            {
                _ui.Say("War Sails is not installed.");
                return false;
            }

            return Write(
                settings => settings.StartWithWarSails = wanted,
                wanted
                    ? "The mod starts the game with War Sails from now on. It was never tried with it. A campaign begun without War Sails does not load until you turn this off again."
                    : "The mod starts the game without War Sails from now on. A campaign begun with War Sails does not load until you turn this on again.");
        }

        /// <summary>A switch of the mod's settings file; false when the mod is not installed or the file cannot be read.</summary>
        private bool IsOn(Func<Services.ModSettings, bool> read)
        {
            GameInstall? game = GameInstall.FromProgramLocation(_programDirectory) ?? GameInstall.FromSteam();
            try
            {
                return game != null && game.IsModInstalled && read(game.LoadSettings());
            }
            catch (Exception exception)
            {
                _ui.Say("The mod's settings file could not be read: " + exception.Message);
                return false;
            }
        }

        /// <summary>Changes the mod's settings file and says what that means. False when nothing was written.</summary>
        private bool Write(Action<Services.ModSettings> change, string said)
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
                change(settings);
                game.SaveSettings(settings);
                _ui.Say(said);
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

        /// <summary>
        /// A download held against the checksum GitHub published for it (round 115): a file
        /// that differs is not installed; a file GitHub sent no checksum for is, and that is
        /// said. <see cref="DownloadCheck"/> has the reasons.
        /// </summary>
        private bool Checked(string file, string? sha256, string what)
        {
            switch (DownloadCheck.Verify(file, sha256))
            {
                case DownloadVerdict.Differs:
                    _ui.Say("The download of " + what + " does not match the checksum GitHub published for it, so nothing was installed. Try again later.");
                    return false;
                case DownloadVerdict.NotPublished:
                    _ui.Say("GitHub sent no checksum for " + what + ", so the download could not be checked.");
                    return true;
                default:
                    return true;
            }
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

        /// <summary>An unpacked mod package beside this program (an install without a download); null when there is none.</summary>
        private string? FindPackageBesideProgram()
        {
            return File.Exists(Path.Combine(_programDirectory, "Modules", LaunchCommand.ModId, "SubModule.xml"))
                ? _programDirectory
                : null;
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
