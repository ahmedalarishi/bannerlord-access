using System;
using System.Collections.Generic;
using System.IO;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Where the mod's log lies (round 124): in the user's local app data folder, under
    /// BannerlordAccess and then Logs. Until then it lay in the game's folder, and so on the
    /// game's drive. The log is written on the thread that logs, so a drive that is slow to
    /// take a write keeps the game waiting for the line that meets it: one line was seen to
    /// take 214 ms that way. The user's own folder can lie on another drive, and
    /// a log there does not hang on the game's drive. Other accessibility mods
    /// keep their logs in the user's folders too.
    ///
    /// The game's folder is the second choice, for a machine where the first cannot be used.
    /// What the mod writes for the sound library stays in the game's folder: it is written
    /// while the sound device opens, away from the game's thread.
    /// </summary>
    internal static class LogFolder
    {
        /// <summary>The mod's folder inside the user's local app data folder.</summary>
        public const string AppFolder = "BannerlordAccess";

        /// <summary>The folder of the log, in either place.</summary>
        public const string Name = "Logs";

        /// <summary>
        /// The folders to try, the first choice first. Windows names no local app data folder
        /// to a process whose user has none; the game's folder is then the only choice.
        /// </summary>
        public static IReadOnlyList<string> Choices(string? localAppData, string moduleRoot)
        {
            var choices = new List<string>();
            if (!string.IsNullOrWhiteSpace(localAppData))
            {
                choices.Add(Path.Combine(localAppData, AppFolder, Name));
            }

            choices.Add(Path.Combine(moduleRoot, Name));
            return choices;
        }

        /// <summary>
        /// Opens the log in the first folder that takes it. <paramref name="open"/> answers
        /// null for a folder that cannot be used. With no folder left there is no log.
        /// </summary>
        public static T? OpenFirst<T>(IReadOnlyList<string> choices, Func<string, T?> open, out string? folder)
            where T : class
        {
            foreach (string choice in choices)
            {
                T? log = open(choice);
                if (log != null)
                {
                    folder = choice;
                    return log;
                }
            }

            folder = null;
            return null;
        }

        /// <summary>
        /// What the log says of its own place, or null when it lies where it should. A log
        /// in the game's folder says why it is there, so nobody looks for it in vain.
        /// </summary>
        public static string? NoteFor(IReadOnlyList<string> choices, string? folder)
        {
            if (folder == null || choices.Count == 0 || (choices.Count > 1 && folder == choices[0]))
            {
                return null;
            }

            return "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: "
                + (choices.Count > 1
                    ? "the user's local app data folder could not be used for it."
                    : "Windows named no local app data folder.");
        }
    }
}
