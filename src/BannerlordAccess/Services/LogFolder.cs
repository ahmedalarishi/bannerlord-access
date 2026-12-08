using System;
using System.Collections.Generic;
using System.IO;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Where the mod's log lies (round 126): where the game keeps the player's own files,
    /// in a folder BannerlordAccess and then Logs. On a computer that is the game's folder
    /// under Documents, beside its saves. The game is asked for the place
    /// (Abstractions/Adapters/PlayerFiles.cs), and the mod names no such folder itself.
    ///
    /// How it came there. Until round 124 the log lay in the game's folder, and so on the
    /// game's drive. The log is written on the thread that logs, so a drive that is slow to
    /// take a write keeps the game waiting for the line that meets it: one line was seen to
    /// take 214 ms that way. From round 124 it lay in the user's local app data folder.
    /// Windows gives a program that is started from a packaged app a private copy of that
    /// folder, so a check start of the project's own wrote a log that hid the player's real
    /// one from every program of that app. Under Documents every program sees the same
    /// file, and a player can walk to it. A folder that a cloud service keeps was measured
    /// before the move: it held no line for longer than 5 ms.
    ///
    /// The game's folder is the second choice, for a machine where the first cannot be used.
    /// What the mod writes for the sound library stays in the game's folder: it is written
    /// while the sound device opens, away from the game's thread.
    ///
    /// A start can name a folder for its log, through the variable <see cref="NamedBy"/>.
    /// The log then lies there and nowhere else. The check start names one. The mod keeps
    /// the logs of two sessions, and a check start is a session: written where a player's
    /// sessions are, its log pushed one of theirs out.
    /// </summary>
    internal static class LogFolder
    {
        /// <summary>The mod's folder among the player's files.</summary>
        public const string AppFolder = "BannerlordAccess";

        /// <summary>The folder of the log, in either place.</summary>
        public const string Name = "Logs";

        /// <summary>The variable through which a start names a folder for its log.</summary>
        public const string NamedBy = "BANNERLORDACCESS_LOGS";

        /// <summary>The log's folder inside the game's folder for the player's files.</summary>
        public static readonly string InPlayersFiles = Path.Combine(AppFolder, Name);

        /// <summary>
        /// The folders to try, the first choice first. A folder that was named for this start
        /// is the only choice: a log that fell back from it would lie where a player's sessions
        /// do. <paramref name="playersFolder"/> is the log's folder among the player's files
        /// as the game named it; where the game named none, its own folder is the only choice.
        /// </summary>
        public static IReadOnlyList<LogChoice> Choices(string? named, string? playersFolder, string moduleRoot)
        {
            if (!string.IsNullOrWhiteSpace(named))
            {
                return new[] { new LogChoice(LogPlace.Named, named!) };
            }

            var choices = new List<LogChoice>();
            if (!string.IsNullOrWhiteSpace(playersFolder))
            {
                choices.Add(new LogChoice(LogPlace.Usual, playersFolder!));
            }

            choices.Add(new LogChoice(LogPlace.GameFolder, Path.Combine(moduleRoot, Name)));
            return choices;
        }

        /// <summary>
        /// Opens the log in the first folder that takes it. <paramref name="open"/> answers
        /// null for a folder that cannot be used. With no folder left there is no log.
        /// </summary>
        public static T? OpenFirst<T>(IReadOnlyList<LogChoice> choices, Func<string, T?> open, out LogChoice? taken)
            where T : class
        {
            foreach (LogChoice choice in choices)
            {
                T? log = open(choice.Folder);
                if (log != null)
                {
                    taken = choice;
                    return log;
                }
            }

            taken = null;
            return null;
        }

        /// <summary>
        /// What the log says of its own place, or null when it lies where a player's log
        /// does. A log in the game's folder warns and says why it is there, so nobody looks
        /// for it in vain. A log in a folder that was named says so. It also says whether
        /// the game named a place for a player's log, and warns when it did not: the read of
        /// the game that names the place runs in no offline test, and a check start is the
        /// first to meet it.
        /// </summary>
        public static LogNote? NoteFor(LogChoice? taken, string? playersFolder)
        {
            if (taken == null)
            {
                return null;
            }

            bool gameNamedAPlace = !string.IsNullOrWhiteSpace(playersFolder);
            switch (taken.Place)
            {
                case LogPlace.Named:
                    string named = "The log's folder was named for this start, by the variable " + NamedBy + ". ";
                    return gameNamedAPlace
                        ? new LogNote(false, named + "A player's log lies in the game's folder under Documents.")
                        : new LogNote(true, named + "The game named no place under Documents for a player's log.");
                case LogPlace.GameFolder:
                    return new LogNote(
                        true,
                        "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: "
                        + (gameNamedAPlace
                            ? "its place under Documents could not be used."
                            : "the game named no place for it under Documents."));
                default:
                    return null;
            }
        }
    }

    /// <summary>The kinds of place a log can lie in.</summary>
    internal enum LogPlace
    {
        /// <summary>A folder that was named for this one start.</summary>
        Named,

        /// <summary>Where the log of a player's session lies.</summary>
        Usual,

        /// <summary>The mod's own folder inside the game's folder: the second choice.</summary>
        GameFolder,
    }

    /// <summary>One folder to try for the log, and what kind of place it is.</summary>
    internal sealed class LogChoice
    {
        public LogChoice(LogPlace place, string folder)
        {
            Place = place;
            Folder = folder;
        }

        public LogPlace Place { get; }

        public string Folder { get; }
    }

    /// <summary>What a log says of its own place, and whether that is a warning.</summary>
    internal sealed class LogNote
    {
        public LogNote(bool isWarning, string text)
        {
            IsWarning = isWarning;
            Text = text;
        }

        public bool IsWarning { get; }

        public string Text { get; }
    }
}
