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
    /// does), and a copy of the setup program inside the module folder, so the Steam
    /// launch options point at a path that survives deleting the download. Since round
    /// 95 the setup program is a single file and the mod's package holds only the
    /// Modules folders.
    /// </summary>
    internal sealed class GameInstall
    {
        public const string BinFolder = "bin\\Win64_Shipping_Client";

        public const string SetupFolderName = "Setup";

        public const string SetupExeName = ReleaseFeed.SetupAssetName;

        /// <summary>The name a replaced copy of the running setup program is parked under until the next start.</summary>
        private const string ReplacedSuffix = ".old";

        /// <summary>
        /// What earlier versions placed beside the setup program (before round 95 it was
        /// several files); removed when the single-file program takes its place.
        /// </summary>
        private static readonly string[] EarlierLayoutFiles =
        {
            "BannerlordAccess.Setup.pdb", "BannerlordAccess.Setup.exe.config",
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

        public IReadOnlyList<string> PresentLoadOrder(bool withWarSails) => LaunchCommand.LoadOrder(IsModulePresent, withWarSails);

        public static bool IsGameRunning() => Process.GetProcessesByName("Bannerlord").Length > 0;

        /// <summary>
        /// Installs from a payload folder holding Modules\BannerlordAccess (and, when
        /// bundled, Modules\Bannerlord.Harmony), then places the given setup program
        /// beside the mod. Reports each step; throws on a failed copy. A payload that is
        /// this very game folder (a repair run from inside the game) copies nothing onto
        /// itself.
        /// </summary>
        public void InstallFrom(string payloadDirectory, string setupExePath, Action<string> report)
        {
            string payloadModules = Path.Combine(payloadDirectory, "Modules");
            string payloadMod = Path.Combine(payloadModules, LaunchCommand.ModId);
            if (!File.Exists(Path.Combine(payloadMod, "SubModule.xml")))
            {
                throw new FileNotFoundException("The mod's package has no Modules\\BannerlordAccess folder.", payloadMod);
            }

            Directory.CreateDirectory(ModulesDirectory);
            if (!SamePath(payloadMod, ModDirectory))
            {
                CopyDirectory(payloadMod, ModDirectory);
            }

            string? version = InstalledVersion();
            report("Bannerlord Access " + (version ?? "") + " is in the game's Modules folder.");

            InstallHarmony(payloadModules, report);
            InstallSetupProgram(setupExePath, report);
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

        /// <summary>
        /// Places a setup program (one file) inside the module folder, where Steam's Play
        /// button runs it. When the copy there cannot be overwritten — it is the program
        /// running right now, or a scanner holds it — Windows still lets it be renamed:
        /// the old copy is parked under another name and the new one takes its place,
        /// effective at the next start (CleanUpReplacedSetup then removes the parked
        /// file). Each step is tried for a few seconds, because an antivirus holds a
        /// program it has just seen for a moment (in one trial the rename
        /// was refused one second after the program started and allowed five seconds
        /// in). If the new copy cannot be placed, the old one is put back: the folder is
        /// never left without a setup program.
        /// </summary>
        public void InstallSetupProgram(string setupExePath, Action<string> report)
        {
            if (!File.Exists(setupExePath) || SamePath(setupExePath, SetupExe))
            {
                return; // nothing to place, or it is the installed copy itself
            }

            Directory.CreateDirectory(SetupDirectory);
            try
            {
                File.Copy(setupExePath, SetupExe, overwrite: true);
            }
            catch (Exception exception) when (IsFileBusy(exception))
            {
                string parked = SetupExe + ReplacedSuffix;
                Patiently(() =>
                {
                    if (File.Exists(parked))
                    {
                        File.Delete(parked);
                    }

                    File.Move(SetupExe, parked);
                });
                try
                {
                    Patiently(() => File.Copy(setupExePath, SetupExe, overwrite: false));
                }
                catch (Exception)
                {
                    if (!File.Exists(SetupExe) && File.Exists(parked))
                    {
                        File.Move(parked, SetupExe);
                    }

                    throw;
                }

                RemoveEarlierLayout();
                report("The setup program was replaced with the new version. It takes effect the next time it starts.");
                return;
            }

            RemoveEarlierLayout();
            report("The setup program is inside the module folder for Steam's Play button.");
        }

        private static bool IsFileBusy(Exception exception) =>
            exception is IOException || exception is UnauthorizedAccessException;

        /// <summary>Runs a file step, trying again for about five seconds while the file is busy; the last refusal is thrown.</summary>
        private static void Patiently(Action step)
        {
            const int Tries = 10;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    step();
                    return;
                }
                catch (Exception exception) when (IsFileBusy(exception) && attempt < Tries)
                {
                    System.Threading.Thread.Sleep(500);
                }
            }
        }

        /// <summary>Best effort: a leftover library that is still loaded simply stays until a later install.</summary>
        private void RemoveEarlierLayout()
        {
            foreach (string name in EarlierLayoutFiles)
            {
                try
                {
                    string leftover = Path.Combine(SetupDirectory, name);
                    if (File.Exists(leftover))
                    {
                        File.Delete(leftover);
                    }
                }
                catch (Exception)
                {
                    // Harmless either way: the single-file program reads none of them.
                }
            }
        }

        /// <summary>Removes a setup program parked by an earlier update, once it no longer runs. Failing is harmless.</summary>
        public static void CleanUpReplacedSetup(string programDirectory)
        {
            try
            {
                string parked = Path.Combine(programDirectory, SetupExeName + ReplacedSuffix);
                if (File.Exists(parked))
                {
                    File.Delete(parked);
                }
            }
            catch (Exception)
            {
                // Still in use, or not ours to delete: the next start tries again.
            }
        }

        private static bool SamePath(string left, string right)
        {
            return string.Equals(
                Path.GetFullPath(left).TrimEnd('\\'), Path.GetFullPath(right).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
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
