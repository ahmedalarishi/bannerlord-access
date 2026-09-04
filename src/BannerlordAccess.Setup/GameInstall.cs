using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using BannerlordAccess.Setup.Core;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// One Bannerlord installation: its folders, what is installed in it, and the
    /// three writes the setup program makes — the mod's module folder, Harmony (from
    /// the bundled copy or mirrored from the Steam Workshop, the way the run script
    /// does), and a copy of the setup program itself inside the module folder, so the
    /// Steam launch options point at a path that survives deleting the download.
    /// </summary>
    internal sealed class GameInstall
    {
        public const string BinFolder = "bin\\Win64_Shipping_Client";

        public const string SetupFolderName = "Setup";

        public const string SetupExeName = "BannerlordAccess.Setup.exe";

        private static readonly string[] SetupFiles =
        {
            SetupExeName, "BannerlordAccess.Setup.pdb", "BannerlordAccess.Setup.exe.config",
            "Tolk.dll", "nvdaControllerClient64.dll", "SAAPI64.dll",
        };

        public GameInstall(string gameDirectory)
        {
            GameDirectory = gameDirectory;
        }

        public string GameDirectory { get; }

        public string BinDirectory => Path.Combine(GameDirectory, BinFolder);

        public string GameExe => Path.Combine(BinDirectory, "Bannerlord.exe");

        public string ModulesDirectory => Path.Combine(GameDirectory, "Modules");

        public string ModDirectory => Path.Combine(ModulesDirectory, LaunchCommand.ModId);

        public string SetupDirectory => Path.Combine(ModDirectory, SetupFolderName);

        public string SetupExe => Path.Combine(SetupDirectory, SetupExeName);

        /// <summary>The game this program was installed into, when it runs from Modules\BannerlordAccess\Setup.</summary>
        public static GameInstall? FromProgramLocation(string programDirectory)
        {
            DirectoryInfo? setup = new DirectoryInfo(programDirectory);
            DirectoryInfo? mod = setup.Parent;
            DirectoryInfo? modules = mod?.Parent;
            DirectoryInfo? game = modules?.Parent;
            if (game == null || modules == null
                || !string.Equals(setup.Name, SetupFolderName, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(modules.Name, "Modules", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var install = new GameInstall(game.FullName);
            return File.Exists(install.GameExe) ? install : null;
        }

        public static GameInstall? FromSteam()
        {
            string? steam = SteamClient.SteamPath();
            string? game = steam == null ? null : SteamClient.FindGameDirectory(steam);
            return game == null ? null : new GameInstall(game);
        }

        public bool IsModInstalled => File.Exists(Path.Combine(ModDirectory, "SubModule.xml"));

        public string SettingsPath => Path.Combine(ModDirectory, Services.ModSettings.FileName);

        public Services.ModSettings LoadSettings() => Services.ModSettings.Load(SettingsPath);

        public void SaveSettings(Services.ModSettings settings) => settings.Save(SettingsPath);

        public string? InstalledVersion()
        {
            string manifest = Path.Combine(ModDirectory, "SubModule.xml");
            return File.Exists(manifest) ? ModuleManifest.ReadVersion(File.ReadAllText(manifest)) : null;
        }

        public bool IsModulePresent(string id)
        {
            return File.Exists(Path.Combine(ModulesDirectory, id, "SubModule.xml"));
        }

        public IReadOnlyList<string> PresentLoadOrder() => LaunchCommand.LoadOrder(IsModulePresent);

        public static bool IsGameRunning() => Process.GetProcessesByName("Bannerlord").Length > 0;

        /// <summary>
        /// Installs from a payload folder holding Modules\BannerlordAccess (and, when
        /// bundled, Modules\Bannerlord.Harmony), then places the setup program beside
        /// the mod. Reports each step; throws on a failed copy.
        /// </summary>
        public void InstallFrom(string payloadDirectory, string programDirectory, Action<string> report)
        {
            string payloadModules = Path.Combine(payloadDirectory, "Modules");
            string payloadMod = Path.Combine(payloadModules, LaunchCommand.ModId);
            if (!File.Exists(Path.Combine(payloadMod, "SubModule.xml")))
            {
                throw new FileNotFoundException("The download has no Modules\\BannerlordAccess folder beside the setup program.", payloadMod);
            }

            Directory.CreateDirectory(ModulesDirectory);
            CopyDirectory(payloadMod, ModDirectory);
            string? version = InstalledVersion();
            report("Bannerlord Access " + (version ?? "") + " copied into the game's Modules folder.");

            InstallHarmony(payloadModules, report);
            InstallSetupProgram(programDirectory, report);
        }

        /// <summary>
        /// Harmony, in order of trust: a newer Steam Workshop copy (the community's
        /// rebuild for the current game line), then whatever is already installed and
        /// working, and only when nothing exists the copy bundled with the download
        /// (BUTR's own release, whose manifest still names the 1.3 line — untested here
        /// on 1.4.8, so never allowed to replace a working install).
        /// </summary>
        public void InstallHarmony(string? payloadModules, Action<string> report)
        {
            if (SyncHarmonyFromWorkshop(report))
            {
                return;
            }

            string destination = Path.Combine(ModulesDirectory, LaunchCommand.HarmonyId);
            string? installedVersion = ReadModuleVersion(destination);
            if (installedVersion != null)
            {
                report("Harmony " + installedVersion + " is already installed.");
                return;
            }

            string? bundled = payloadModules == null ? null : Path.Combine(payloadModules, LaunchCommand.HarmonyId);
            string? bundledVersion = bundled == null ? null : ReadModuleVersion(bundled);
            if (bundledVersion != null)
            {
                ReplaceDirectory(bundled!, destination);
                report("Harmony " + bundledVersion + " installed from the download.");
                return;
            }

            report("Harmony is missing. Subscribe to Harmony on the Steam Workshop, let Steam download it, and run this setup again.");
        }

        /// <summary>The run script's mirror: a Workshop copy of Harmony replaces an older or missing Modules copy.</summary>
        public bool SyncHarmonyFromWorkshop(Action<string> report)
        {
            string? workshop = SteamClient.WorkshopModuleDirectory(GameDirectory, LaunchCommand.HarmonyId);
            if (workshop == null)
            {
                return false;
            }

            string destination = Path.Combine(ModulesDirectory, LaunchCommand.HarmonyId);
            string? workshopVersion = ReadModuleVersion(workshop);
            string? installedVersion = ReadModuleVersion(destination);
            if (workshopVersion == null)
            {
                return false;
            }

            if (installedVersion != null && ReleaseFeed.CompareVersions(workshopVersion, installedVersion) <= 0)
            {
                report("Harmony " + installedVersion + " is installed and matches the Steam Workshop.");
                return true; // the installed copy is as new as the Workshop's
            }

            ReplaceDirectory(workshop, destination);
            report("Harmony " + workshopVersion + " synced from the Steam Workshop.");
            return true;
        }

        private void InstallSetupProgram(string programDirectory, Action<string> report)
        {
            if (string.Equals(Path.GetFullPath(programDirectory).TrimEnd('\\'), Path.GetFullPath(SetupDirectory).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                return; // already running from inside the game
            }

            Directory.CreateDirectory(SetupDirectory);
            foreach (string name in SetupFiles)
            {
                string source = Path.Combine(programDirectory, name);
                if (File.Exists(source))
                {
                    File.Copy(source, Path.Combine(SetupDirectory, name), overwrite: true);
                }
            }

            report("The setup program was placed inside the module folder for Steam's Play button.");
        }

        private static string? ReadModuleVersion(string moduleDirectory)
        {
            string manifest = Path.Combine(moduleDirectory, "SubModule.xml");
            return File.Exists(manifest) ? ModuleManifest.ReadVersion(File.ReadAllText(manifest)) : null;
        }

        private static void ReplaceDirectory(string source, string destination)
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }

            CopyDirectory(source, destination);
        }

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
            }

            foreach (string folder in Directory.GetDirectories(source))
            {
                CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
            }
        }
    }
}
