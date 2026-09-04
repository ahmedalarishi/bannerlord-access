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
    /// the game with the mod. The quiet verbs install, check and status write to
    /// standard output for scripts.
    /// </summary>
    internal static class Program
    {
        private static readonly string ProgramDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [STAThread]
        private static int Main(string[] args)
        {
            Speech.Initialize(ProgramDirectory);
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

                    return RunVerb(args[0]);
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

        private static int RunVerb(string verb)
        {
            var actions = new SetupActions(ProgramDirectory, new ConsoleInterface());
            switch (verb.ToLowerInvariant())
            {
                case "install":
                    return actions.Install() ? 0 : 1;
                case "check":
                    return actions.CheckForUpdates(askToInstall: false) ? 0 : 1;
                case "status":
                    return actions.Status() ? 0 : 1;
                default:
                    Console.WriteLine("Unknown option: " + verb + ". Use install, check, status, or play.");
                    return 1;
            }
        }
    }
}
