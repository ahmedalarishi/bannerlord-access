using System;
using System.Diagnostics;
using System.IO;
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
                Log(programDirectory, "Harmony sync failed: " + exception);
            }

            var order = game.PresentLoadOrder();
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
            Speech.Speak("Starting Bannerlord with Bannerlord Access.");
            Log(programDirectory, "Starting: " + game.GameExe + " " + arguments);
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
                Log(programDirectory, "Start failed: " + exception);
                Speech.Speak("Bannerlord could not be started: " + exception.Message);
                return 5;
            }
        }

        private static void Log(string programDirectory, string line)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(programDirectory, "BannerlordAccess.Setup.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line + Environment.NewLine);
            }
            catch (Exception)
            {
            }
        }
    }
}
