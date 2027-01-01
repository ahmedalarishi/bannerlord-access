using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using BannerlordAccess.Setup.Core;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// Bannerlord Access setup, experimental. Opened by hand it is a window with
    /// buttons (MainForm). Run by Steam with the play verb it shows nothing and starts
    /// the game with the mod. The quiet verbs install, check, update and status write
    /// to standard output for scripts.
    /// </summary>
    internal static class Program
    {
        private static readonly string ProgramDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [STAThread]
        private static int Main(string[] args)
        {
            GameInstall.CleanUpReplacedSetup(ProgramDirectory);
            Speech.Initialize(SetupActions.Version);
            try
            {
                if (args.Length > 0 && string.Equals(args[0], LaunchCommand.PlayVerb, StringComparison.OrdinalIgnoreCase))
                {
                    return GameLauncher.Play(ProgramDirectory);
                }

                if (args.Length > 0)
                {
                    AttachConsole(-1);
                    try
                    {
                        Console.OutputEncoding = Encoding.UTF8;
                    }
                    catch (Exception)
                    {
                        // No console and no redirection: speech alone.
                    }

                    return RunVerb(args);
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(ProgramDirectory));
                return 0;
            }
            finally
            {
                Speech.Shutdown();
            }
        }

        /// <summary>
        /// The quiet verbs. A trailing "--feed address" points the release lookup
        /// somewhere else: another web address, or a release description file in a
        /// folder on this computer (its downloads may be files there too). That is how
        /// a release is checked before it is published, and how the mod is installed
        /// without an internet connection.
        /// </summary>
        private static int RunVerb(string[] args)
        {
            string? feed = null;
            int feedAt = Array.IndexOf(args, "--feed");
            if (feedAt >= 0 && feedAt + 1 < args.Length)
            {
                feed = args[feedAt + 1];
            }

            var actions = new SetupActions(ProgramDirectory, new ConsoleInterface(), feed);
            string verb = args[0].ToLowerInvariant();
            switch (verb)
            {
                case "install":
                    return actions.Install() ? 0 : 1;
                case "check":
                    return actions.CheckForUpdates(askToInstall: false) ? 0 : 1;
                case "update":
                    // Check, and on a newer version ask (Y or N) and install it.
                    return actions.CheckForUpdates(askToInstall: true) ? 0 : 1;
                case "status":
                    return actions.Status() ? 0 : 1;
                case "achievements":
                    if (args.Length < 2 || (args[1] != "on" && args[1] != "off"))
                    {
                        Console.WriteLine("Use: achievements on, or achievements off. Currently " + (actions.AchievementsEnabled() ? "on" : "off") + ".");
                        return 1;
                    }

                    return actions.SetAchievements(args[1] == "on") ? 0 : 1;
                case "warsails":
                    if (args.Length < 2 || (args[1] != "on" && args[1] != "off"))
                    {
                        Console.WriteLine("Use: warsails on, or warsails off. Currently " + (actions.StartsWithWarSails() ? "on" : "off") + ".");
                        return 1;
                    }

                    return actions.SetStartWithWarSails(args[1] == "on") ? 0 : 1;
                default:
                    Console.WriteLine("Unknown option: " + verb + ". Use install, check, update, status, achievements, warsails, or play.");
                    return 1;
            }
        }
    }
}
