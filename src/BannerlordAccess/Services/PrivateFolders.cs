using System;
using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The folders Windows keeps for the person at the computer, and the short names the
    /// log writes in their place (round 127, the owner's word). The path of such a folder
    /// holds the name of the Windows account. It can hold more: a folder that a cloud
    /// service keeps for an employer or a school carries that name, and a folder on a
    /// network carries the network's. A player who sends a log would send all of it.
    ///
    /// So every line of the log passes <see cref="Shorten"/> on its way into the file
    /// (<see cref="FileLogSink"/>): one place, for the lines of today and for those a later
    /// round adds. A line can carry such a path out of the sound library's own log, which
    /// names where it looked for its settings, and out of the message of an exception,
    /// which names the file that failed.
    ///
    /// A folder is found in either case of its letters, with slashes of either kind, and
    /// with one slash or several between two names, as an escaped path has them. Where one
    /// folder lies inside another, the inner one gives its name. What follows the folder's
    /// last name must not be a letter or a digit: a folder whose name only begins alike is
    /// another folder.
    ///
    /// What this does not reach: a folder that only the player chose, such as the game's
    /// own, where it lies outside these folders and has a name in its path; and a path in
    /// the short form that Windows makes with a tilde.
    /// </summary>
    internal sealed class PrivateFolders
    {
        /// <summary>The user's own folder, by the name Windows itself has for it.</summary>
        public const string UsersFolder = "%USERPROFILE%";

        /// <summary>
        /// The folder for the settings of programs that travel with the account, by the name
        /// Windows itself has for it. The sound library looks for a settings file there.
        /// </summary>
        public const string RoamingAppData = "%APPDATA%";

        /// <summary>The Documents folder, wherever it lies. Windows has no such short name for it, so this one is the log's own.</summary>
        public const string Documents = "<Documents>";

        private readonly Entry[] _entries;

        /// <summary>
        /// The characters to look for in a line: each folder's mark, see <see cref="Entry.MarkAt"/>.
        /// A line is written on the thread that logs, so it is not searched for every
        /// folder at every character. That way was written first. Measured on the
        /// development machine, on the Debug build, it took 5.9 microseconds for a line of
        /// 23 characters and 831 for an exception's text of 2076. This way takes 0.3 and
        /// 11 there, and on the Release build 0.05 and 3.7.
        /// </summary>
        private readonly char[] _marks;

        private PrivateFolders(Entry[] entries, IReadOnlyList<string> unknown)
        {
            _entries = entries;
            Unknown = unknown;
            var marks = new List<char>();
            foreach (Entry entry in entries)
            {
                char mark = entry.Folder[entry.MarkAt];
                foreach (char one in mark == '\\' ? new[] { '\\', '/' } : new[] { mark, char.ToLowerInvariant(mark) })
                {
                    if (!marks.Contains(one))
                    {
                        marks.Add(one);
                    }
                }
            }

            _marks = marks.ToArray();
        }

        /// <summary>No folder at all: every text stays as it is.</summary>
        public static PrivateFolders None { get; } = new PrivateFolders(new Entry[0], new string[0]);

        /// <summary>
        /// The short names of the folders that were declared without a path: Windows did not
        /// name them. A path into such a folder stands in the log in full, and the log says
        /// so at its start.
        /// </summary>
        public IReadOnlyList<string> Unknown { get; }

        /// <summary>
        /// These folders, each with the name the log writes for it. A folder without a path
        /// is listed in <see cref="Unknown"/>. A folder that is no more than a drive is not
        /// looked for: its path names nobody, and every path on that drive begins with it.
        /// </summary>
        public static PrivateFolders Of(params (string WrittenAs, string? Folder)[] folders)
        {
            var entries = new List<Entry>();
            var unknown = new List<string>();
            foreach ((string writtenAs, string? folder) in folders)
            {
                if (string.IsNullOrWhiteSpace(folder))
                {
                    unknown.Add(writtenAs);
                    continue;
                }

                string path = Plain(folder!);
                if (path.Length > 2)
                {
                    entries.Add(new Entry(path, writtenAs));
                }
            }

            // The inner folder first. The sort keeps the declared order between two of one length.
            var sorted = new List<Entry>(entries.Count);
            foreach (Entry entry in entries)
            {
                int at = 0;
                while (at < sorted.Count && sorted[at].Folder.Length >= entry.Folder.Length)
                {
                    at++;
                }

                sorted.Insert(at, entry);
            }

            return new PrivateFolders(sorted.ToArray(), unknown);
        }

        /// <summary>
        /// The folders of the person at this computer, asked of Windows. The answer is taken
        /// as Windows gives it, without a look at the drive: a folder on a network that
        /// cannot be reached must not keep the game's start waiting.
        /// </summary>
        public static PrivateFolders OnThisComputer()
        {
            return Of(
                (RoamingAppData, Named(Environment.SpecialFolder.ApplicationData)),
                (Documents, Named(Environment.SpecialFolder.Personal)),
                (UsersFolder, Named(Environment.SpecialFolder.UserProfile)));
        }

        /// <summary>
        /// The text with every path into one of the folders written by the folder's short
        /// name. A text that names none of them is handed back as it came.
        /// </summary>
        public string Shorten(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (_entries.Length == 0)
            {
                return text!;
            }

            StringBuilder? written = null;
            int copied = 0;
            int from = 0;
            while (from < text!.Length)
            {
                // Folders on drives share one mark, the colon; the search for one character is the quicker call.
                int mark = _marks.Length == 1 ? text.IndexOf(_marks[0], from) : text.IndexOfAny(_marks, from);
                if (mark < 0)
                {
                    break;
                }

                from = mark + 1;
                foreach (Entry entry in _entries)
                {
                    // The folder would begin this far before its mark; not inside what was written already.
                    int at = mark - entry.MarkAt;
                    int end = at < copied ? -1 : EndOf(entry.Folder, text, at);
                    if (end < 0 || (end < text.Length && char.IsLetterOrDigit(text[end])))
                    {
                        continue;
                    }

                    written ??= new StringBuilder(text.Length);
                    written.Append(text, copied, at - copied).Append(entry.WrittenAs);
                    copied = end;
                    from = end;
                    break;
                }
            }

            return written == null ? text : written.Append(text, copied, text.Length - copied).ToString();
        }

        /// <summary>
        /// Where the folder's path ends in the text when it begins at this place, or -1 when
        /// it does not stand there. The folder is given in capital letters. A backslash of
        /// it stands for the slashes between two names, of either kind and however many.
        /// </summary>
        private static int EndOf(string folder, string text, int at)
        {
            foreach (char wanted in folder)
            {
                if (at >= text.Length)
                {
                    return -1;
                }

                char found = text[at];
                if (wanted == '\\')
                {
                    if (!IsSlash(found))
                    {
                        return -1;
                    }

                    while (at < text.Length && IsSlash(text[at]))
                    {
                        at++;
                    }
                }
                else if (found == wanted || Capital(found) == wanted)
                {
                    at++;
                }
                else
                {
                    return -1;
                }
            }

            return at;
        }

        /// <summary>The capital of a letter, as Windows' file names count two letters as one. The plain letters need no table.</summary>
        private static char Capital(char letter)
        {
            if (letter < 'a')
            {
                return letter;
            }

            return letter <= 'z' ? (char)(letter - ('a' - 'A')) : letter < 128 ? letter : char.ToUpperInvariant(letter);
        }

        /// <summary>Where Windows keeps this folder, or null where it names none.</summary>
        private static string? Named(Environment.SpecialFolder folder)
        {
            try
            {
                return Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is PlatformNotSupportedException)
            {
                // Nothing can be logged here: the log is being opened. The folder counts as
                // unknown, and the log's first lines say which one that is.
                return null;
            }
        }

        /// <summary>A folder's path in capital letters, with one backslash between two names and none at its end.</summary>
        private static string Plain(string folder)
        {
            var plain = new StringBuilder(folder.Length);
            foreach (char letter in folder.Trim())
            {
                bool slash = IsSlash(letter);
                if (!slash || plain.Length == 0 || plain[plain.Length - 1] != '\\')
                {
                    plain.Append(slash ? '\\' : Capital(letter));
                }
            }

            while (plain.Length > 0 && plain[plain.Length - 1] == '\\')
            {
                plain.Length--;
            }

            return plain.ToString();
        }

        private static bool IsSlash(char letter)
        {
            return letter == '\\' || letter == '/';
        }

        /// <summary>One folder, as <see cref="Plain"/> writes it, and the name the log writes for it.</summary>
        private sealed class Entry
        {
            public Entry(string folder, string writtenAs)
            {
                Folder = folder;
                WrittenAs = writtenAs;
                int mark = 0;
                while (mark < folder.Length && char.IsLetter(folder[mark]))
                {
                    mark++;
                }

                MarkAt = mark < folder.Length ? mark : 0;
            }

            public string Folder { get; }

            public string WrittenAs { get; }

            /// <summary>
            /// Where the folder's mark stands in its path: the first character that is no
            /// letter. That is the colon after a drive's letter, and the first slash of a
            /// folder on a network. Only letters stand before it, so the folder begins
            /// exactly this far before its mark. A path of letters alone is marked by its
            /// first letter.
            /// </summary>
            public int MarkAt { get; }
        }
    }
}
