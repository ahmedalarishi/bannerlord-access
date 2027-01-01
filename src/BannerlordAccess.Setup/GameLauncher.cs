using System;
using System.Diagnostics;
using System.Linq;
using BannerlordAccess.Setup.Core;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// The play verb: what Steam's Play button runs once the launch options are set.
    /// Finds the game (this program lives inside it), keeps Harmony in sync with the
    /// Workshop, composes the launcher's own argument line from the modules that are
    /// present, says one line, starts Bannerlord.exe from its bin folder, and waits
    /// for it — Steam then sees one continuous play session, and its overlay and
    /// achievements attach to the game as usual. Steam's substituted command arrives
    /// as extra arguments and is ignored.
    /// </summary>
    internal static class GameLauncher
    {
        public static int Play(string programDirectory)
        {
            GameInstall? game = GameInstall.FromProgramLocation(programDirectory) ?? GameInstall.FromSteam();
            if (game == null)
            {
                Speech.Speak("Bannerlord was not found. Run the Bannerlord Access setup program to install the mod.");
                return 2;
            }

            try
            {
                game.SyncHarmonyFromWorkshop(_ => { });
            }
            catch (Exception exception)
            {
                SetupLog.Append(programDirectory, "Harmony sync failed: " + exception);
            }

            var order = game.PresentLoadOrder(AsksForWarSails(game, programDirectory));
            if (!order.Contains(LaunchCommand.ModId))
            {
                Speech.Speak("Bannerlord Access is not installed in this game folder. Run the setup program to install it.");
                return 3;
            }

            if (!order.Contains(LaunchCommand.HarmonyId))
            {
                Speech.Speak("Harmony is missing, so Bannerlord Access cannot load. Subscribe to Harmony on the Steam Workshop, then try again.");
                return 4;
            }

            string arguments = LaunchCommand.SingleplayerFlag + " " + LaunchCommand.ModulesArgument(order);
            Speech.Speak(order.Contains(LaunchCommand.WarSailsId)
                ? "Starting Bannerlord with War Sails and Bannerlord Access."
                : "Starting Bannerlord with Bannerlord Access.");
            SetupLog.Append(programDirectory, "Starting: " + game.GameExe + " " + arguments);
            try
            {
                var startInfo = new ProcessStartInfo(game.GameExe, arguments)
                {
                    WorkingDirectory = game.BinDirectory,
                    UseShellExecute = false,
                };
                using (Process? process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        Speech.Speak("Bannerlord could not be started.");
                        return 5;
                    }

                    process.WaitForExit();
                    return process.ExitCode;
                }
            }
            catch (Exception exception)
            {
                SetupLog.Append(programDirectory, "Start failed: " + exception);
                Speech.Speak("Bannerlord could not be started: " + exception.Message);
                return 5;
            }
        }

        /// <summary>Whether the player's settings ask for the expansion. Settings that cannot be read ask for nothing, and the log says so.</summary>
        private static bool AsksForWarSails(GameInstall game, string programDirectory)
        {
            try
            {
                return game.LoadSettings().StartWithWarSails;
            }
            catch (Exception exception)
            {
                SetupLog.Append(programDirectory, "The mod's settings file could not be read, so War Sails is left out: " + exception);
                return false;
            }
        }
    }
}
