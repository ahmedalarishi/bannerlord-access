using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace BannerlordAccess.PrivacyScan.Git
{
    /// <summary>What went wrong when git was asked for something, in words for the person who runs the tool.</summary>
    public sealed class GitException : Exception
    {
        public GitException(string message)
            : base(message)
        {
        }
    }

    /// <summary>One object as git stores it: a commit, a tag, a tree, or a file version (blob).</summary>
    public sealed class GitObject
    {
        public GitObject(string id, string type, byte[] content)
        {
            Id = id;
            Type = type;
            Content = content;
        }

        public string Id { get; }

        public string Type { get; }

        public byte[] Content { get; }
    }

    /// <summary>Where a file version came from: the commit that first held it, and every path it had.</summary>
    public sealed class BlobOrigin
    {
        public BlobOrigin(string commit, string date)
        {
            Commit = commit;
            Date = date;
        }

        public string Commit { get; }

        public string Date { get; }

        public HashSet<string> Paths { get; } = new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>What a commit or a tag says about itself.</summary>
    public sealed class CommitInfo
    {
        public string AuthorName { get; set; } = "";

        public string AuthorEmail { get; set; } = "";

        public string CommitterName { get; set; } = "";

        public string CommitterEmail { get; set; } = "";

        /// <summary>The author's (or tagger's) day, as yyyy-MM-dd; empty when the object has none.</summary>
        public string Date { get; set; } = "";

        public string Message { get; set; } = "";

        /// <summary>
        /// What else the object's head says, a line each: a tag's name, a signature made with a
        /// key, and in a merge all that a signed tag said which came in with it. The lines that
        /// only name another object are left out.
        /// </summary>
        public string Further { get; set; } = "";
    }

    /// <summary>
    /// The few git questions the scan asks, each answered by git itself. Everything is read
    /// only: no command here writes to the repository.
    /// </summary>
    public sealed class GitRepository
    {
        /// <summary>
        /// How many names go to git before its answers are read. They are shorter than what a pipe
        /// holds at once, so this program never waits for git while git waits for it.
        /// </summary>
        private const int AskedAtOnce = 64;

        /// <summary>Asks for all that any branch, tag or remote branch can reach.</summary>
        public static readonly IReadOnlyList<string> Everything = new[] { "--all" };

        public GitRepository(string root)
        {
            Root = root;
        }

        public string Root { get; }

        /// <summary>The top folder of the repository that holds this folder, or null when there is none.</summary>
        public static string? FindRoot(string folder)
        {
            string? top = new GitRepository(folder).TryRun("rev-parse", "--show-toplevel");
            return top == null ? null : Path.GetFullPath(top.Trim());
        }

        /// <summary>Standard output of a git command. Throws when git reports a failure.</summary>
        public string Run(params string[] arguments)
        {
            string? output = Execute(arguments, out string error);
            if (output == null)
            {
                throw new GitException("git " + string.Join(" ", arguments) + " failed: " + error.Trim());
            }

            return output;
        }

        /// <summary>Standard output of a git command, or null when git reports a failure.</summary>
        public string? TryRun(params string[] arguments)
        {
            return Execute(arguments, out _);
        }

        public IReadOnlyList<string> TrackedFiles() => SplitNul(Run("ls-files", "-z"));

        /// <summary>New files git would add: not tracked yet and not ignored.</summary>
        public IReadOnlyList<string> UncommittedNewFiles() => SplitNul(Run("ls-files", "-z", "--others", "--exclude-standard"));

        /// <summary>The folder that holds this repository's own settings (normally ".git").</summary>
        public string GitFolder()
        {
            string folder = Run("rev-parse", "--git-common-dir").Trim();
            return Path.GetFullPath(Path.IsPathRooted(folder) ? folder : Path.Combine(Root, folder));
        }

        /// <summary>Every object any branch, tag or remote branch can reach: commits, tags, trees, file versions.</summary>
        public IReadOnlyList<string> AllObjectIds() => ObjectIds(Everything);

        /// <summary>Every object that these revisions reach: commits, tags, trees, file versions.</summary>
        public IReadOnlyList<string> ObjectIds(IEnumerable<string> revisions)
        {
            return FirstWords(Run(new[] { "rev-list", "--objects" }.Concat(revisions).ToArray()));
        }

        /// <summary>
        /// The revisions for what a push sends: all that is reached from what is sent and not from
        /// what is there. A commit of the remote's that is not here is passed over, so more is
        /// reached and never less. What is sent has to be here, and git fails where it is not.
        /// </summary>
        public IReadOnlyList<string> Beyond(IReadOnlyCollection<string> sent, IEnumerable<string> there)
        {
            Run(new[] { "rev-list", "--no-walk", "--quiet" }.Concat(sent).ToArray());
            return new[] { "--ignore-missing" }.Concat(sent).Concat(new[] { "--not" }).Concat(there.Distinct()).ToList();
        }

        /// <summary>
        /// What the branches and tags of a remote stand at, by its own answer; null where it gives
        /// none. A remote that has nothing yet answers with nothing, and that is an answer.
        /// </summary>
        public IReadOnlyList<string>? IdsAt(string address)
        {
            // Not everything that it lists: GitHub keeps names of its own for every pull request,
            // and git's command line holds only so many ids. To leave one out reads more, never less.
            string? answer = TryRun("ls-remote", address, "refs/heads/*", "refs/tags/*");
            return answer == null ? null : FirstWords(answer);
        }

        /// <summary>The first word of each line: the id, in what git lists.</summary>
        private static IReadOnlyList<string> FirstWords(string listing)
        {
            return Lines(listing).Select(line => line.Split(' ', '\t')[0]).ToList();
        }

        /// <summary>Path to file version for the commit that is checked out; empty before the first commit.</summary>
        public Dictionary<string, string> HeadFiles()
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal);
            string? listing = TryRun("ls-tree", "-r", "HEAD");
            foreach (string line in Lines(listing ?? ""))
            {
                // "<mode> blob <id>\t<path>"
                int tab = line.IndexOf('\t');
                string[] meta = line.Substring(0, Math.Max(tab, 0)).Split(' ');
                if (tab > 0 && meta.Length == 3 && meta[1] == "blob")
                {
                    files[line.Substring(tab + 1)] = meta[2];
                }
            }

            return files;
        }

        /// <summary>
        /// For every file version that a commit of these revisions brought in: the oldest such
        /// commit, and each path it was stored under. Merges are compared with every parent, so
        /// a version that only a merge introduced is not missed. That is asked for in so many
        /// words: what git's short form "-m" does hangs on a setting of the user's.
        /// </summary>
        public Dictionary<string, BlobOrigin> BlobOrigins(IEnumerable<string> revisions)
        {
            var origins = new Dictionary<string, BlobOrigin>(StringComparer.Ordinal);
            string log = Run(new[]
            {
                "log", "--reverse", "--date=short", "--format=@%H%x09%ad",
                "--raw", "--no-abbrev", "--root", "--diff-merges=separate", "--no-renames",
            }.Concat(revisions).ToArray());
            string commit = "";
            string date = "";
            foreach (string line in Lines(log))
            {
                if (line[0] == '@')
                {
                    int tab = line.IndexOf('\t');
                    commit = Short(tab < 0 ? line.Substring(1) : line.Substring(1, tab - 1));
                    date = tab < 0 ? "" : line.Substring(tab + 1);
                    continue;
                }

                if (line[0] != ':')
                {
                    continue;
                }

                // ":<old mode> <new mode> <old id> <new id> <status>\t<path>"
                int pathStart = line.IndexOf('\t');
                string[] meta = line.Substring(0, Math.Max(pathStart, 0)).Split(' ');
                if (pathStart < 0 || meta.Length < 5)
                {
                    continue;
                }

                string id = meta[3];
                if (id.Trim('0').Length == 0)
                {
                    continue; // a deletion brings no version in
                }

                if (!origins.TryGetValue(id, out BlobOrigin? origin))
                {
                    origin = new BlobOrigin(commit, date);
                    origins.Add(id, origin);
                }

                origin.Paths.Add(line.Substring(pathStart + 1));
            }

            return origins;
        }

        /// <summary>
        /// Hands the content of each wanted object to <paramref name="visit"/>, in the order in which
        /// they are wanted, through one "git cat-file --batch": it is told a name in a line, and
        /// answers with a header line and exactly the object's bytes. What nobody asks for is not
        /// read, however much git stores: a push sends a few objects of many thousand (round 178).
        /// </summary>
        /// <returns>How many of the wanted objects git could give. Fewer than asked means a broken repository.</returns>
        public int ReadObjects(ICollection<string> wanted, Action<GitObject> visit)
        {
            string[] ids = wanted.Distinct(StringComparer.Ordinal).ToArray();
            int found = 0;
            using (Process process = Start(new[] { "cat-file", "--batch" }, redirectInput: true))
            {
                var errors = new StringBuilder();
                process.ErrorDataReceived += (sender, e) => errors.AppendLine(e.Data);
                process.BeginErrorReadLine();
                Stream output = new BufferedStream(process.StandardOutput.BaseStream, 1 << 16);
                try
                {
                    // The first line asks for nothing. On Windows, .NET puts a byte order mark on a
                    // redirected standard input whenever the console speaks UTF-8, and git would
                    // read that mark as part of the first name.
                    Ask(process, new[] { "" });
                    ReadHeader(output);
                    for (int asked = 0; asked < ids.Length; asked += AskedAtOnce)
                    {
                        string[] next = ids.Skip(asked).Take(AskedAtOnce).ToArray();
                        Ask(process, next);
                        foreach (string id in next)
                        {
                            GitObject? stored = ReadAnswer(output, id);
                            if (stored != null)
                            {
                                found++;
                                visit(stored);
                            }
                        }
                    }
                }
                finally
                {
                    process.StandardInput.Close(); // nothing more is asked, and git ends
                    if (!process.WaitForExit(10000))
                    {
                        process.Kill();
                    }
                }

                if (process.ExitCode != 0)
                {
                    throw new GitException("git cat-file failed: " + errors.ToString().Trim());
                }
            }

            return found;
        }

        /// <summary>Hands these names to git, a line each.</summary>
        private static void Ask(Process process, IEnumerable<string> ids)
        {
            byte[] lines = Encoding.ASCII.GetBytes(string.Concat(ids.Select(id => id + "\n")));
            Stream input = process.StandardInput.BaseStream;
            input.Write(lines, 0, lines.Length);
            input.Flush();
        }

        /// <summary>What git answers to one name: the object, or null where git does not have it or cannot read it.</summary>
        private static GitObject? ReadAnswer(Stream output, string id)
        {
            string header = ReadHeader(output) ?? throw new GitException("git cat-file ended before it answered to every name.");
            if (header == id + " missing")
            {
                return null;
            }

            string[] parts = header.Split(' ');
            if (parts.Length != 3 || parts[0] != id || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int size))
            {
                throw new GitException("git cat-file wrote an object header this scan cannot read: '" + header + "'.");
            }

            byte[] content = ReadExactly(output, size);
            output.ReadByte(); // the line break after the content
            return new GitObject(id, parts[1], content);
        }

        /// <summary>A commit's id as people quote it: its first seven characters.</summary>
        public static string Short(string id) => id.Length <= 7 ? id : id.Substring(0, 7);

        /// <summary>The headers and message of a commit or a tag, from its stored form.</summary>
        public static CommitInfo ParseCommit(byte[] content)
        {
            string text = Encoding.UTF8.GetString(content);
            var info = new CommitInfo();
            var further = new StringBuilder();
            int position = 0;
            while (position < text.Length)
            {
                int end = text.IndexOf('\n', position);
                if (end < 0)
                {
                    end = text.Length;
                }

                string line = text.Substring(position, end - position);
                position = end + 1;
                if (line.Length == 0)
                {
                    break; // the message follows the first empty line
                }

                if (line.StartsWith("author ", StringComparison.Ordinal) || line.StartsWith("tagger ", StringComparison.Ordinal))
                {
                    ParseSignature(line.Substring(7), out string name, out string email, out string date);
                    info.AuthorName = name;
                    info.AuthorEmail = email;
                    info.Date = date;
                }
                else if (line.StartsWith("committer ", StringComparison.Ordinal))
                {
                    ParseSignature(line.Substring(10), out string name, out string email, out _);
                    info.CommitterName = name;
                    info.CommitterEmail = email;
                }
                else if (!NamesAnObject(line))
                {
                    further.Append(line).Append('\n');
                }
            }

            info.Further = further.ToString();
            info.Message = position <= text.Length ? text.Substring(Math.Min(position, text.Length)) : "";
            return info;
        }

        /// <summary>A line of the head that holds another object's id and nothing else.</summary>
        private static bool NamesAnObject(string line)
        {
            return line.StartsWith("tree ", StringComparison.Ordinal)
                || line.StartsWith("parent ", StringComparison.Ordinal)
                || line.StartsWith("object ", StringComparison.Ordinal);
        }

        /// <summary>"Name &lt;address&gt; seconds zone" as git writes it.</summary>
        private static void ParseSignature(string text, out string name, out string email, out string date)
        {
            name = text;
            email = "";
            date = "";
            int open = text.LastIndexOf('<');
            int close = text.LastIndexOf('>');
            if (open < 0 || close < open)
            {
                return;
            }

            name = text.Substring(0, open).Trim();
            email = text.Substring(open + 1, close - open - 1).Trim();
            string[] when = text.Substring(close + 1).Trim().Split(' ');
            if (when.Length >= 1 && long.TryParse(when[0], NumberStyles.None, CultureInfo.InvariantCulture, out long seconds))
            {
                TimeSpan zone = TimeSpan.Zero;
                if (when.Length >= 2 && when[1].Length == 5
                    && int.TryParse(when[1].Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out int hhmm))
                {
                    zone = new TimeSpan(hhmm / 100, hhmm % 100, 0);
                    if (when[1][0] == '-')
                    {
                        zone = zone.Negate();
                    }
                }

                date = DateTimeOffset.FromUnixTimeSeconds(seconds).ToOffset(zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }

        private string? Execute(string[] arguments, out string error)
        {
            using (Process process = Start(arguments, redirectInput: false))
            {
                var errors = new StringBuilder();
                process.ErrorDataReceived += (sender, e) => errors.AppendLine(e.Data);
                process.BeginErrorReadLine();
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                error = errors.ToString();
                return process.ExitCode == 0 ? output : null;
            }
        }

        private Process Start(string[] arguments, bool redirectInput)
        {
            // Paths come back as they are, not as quoted escape sequences.
            IEnumerable<string> all = new[] { "-c", "core.quotepath=off" }.Concat(arguments);
            var info = new ProcessStartInfo("git")
            {
                Arguments = string.Join(" ", all.Select(Quote)),
                WorkingDirectory = Root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = redirectInput,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            // A remote can ask for a name and a password. The console here is one that nobody
            // sees, and git would wait at it for good.
            info.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";

            // A folder can hold a note that shows one object in the place of another. It counts
            // here alone: a push sends the object itself, so the object itself is read.
            info.EnvironmentVariables["GIT_NO_REPLACE_OBJECTS"] = "1";

            try
            {
                return Process.Start(info) ?? throw new GitException("git did not start.");
            }
            catch (System.ComponentModel.Win32Exception problem)
            {
                throw new GitException("git could not be started (is it installed and on the PATH?): " + problem.Message);
            }
        }

        /// <summary>One argument as the Windows command line wants it.</summary>
        private static string Quote(string argument)
        {
            if (argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '"' }) < 0)
            {
                return argument;
            }

            var quoted = new StringBuilder("\"");
            int backslashes = 0;
            foreach (char c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }

                if (c == '"')
                {
                    quoted.Append('\\', backslashes * 2 + 1);
                }
                else
                {
                    quoted.Append('\\', backslashes);
                }

                backslashes = 0;
                quoted.Append(c);
            }

            quoted.Append('\\', backslashes * 2);
            quoted.Append('"');
            return quoted.ToString();
        }

        /// <summary>The next header line, or null when git has written everything.</summary>
        private static string? ReadHeader(Stream stream)
        {
            var line = new StringBuilder(64);
            while (true)
            {
                int next = stream.ReadByte();
                if (next < 0)
                {
                    if (line.Length == 0)
                    {
                        return null;
                    }

                    throw new GitException("git cat-file ended in the middle of a header.");
                }

                if (next == '\n')
                {
                    return line.ToString();
                }

                line.Append((char)next);
            }
        }

        private static byte[] ReadExactly(Stream stream, int count)
        {
            var buffer = new byte[count];
            int read = 0;
            while (read < count)
            {
                int got = stream.Read(buffer, read, count - read);
                if (got <= 0)
                {
                    throw new GitException("git cat-file ended in the middle of an object.");
                }

                read += got;
            }

            return buffer;
        }

        private static IReadOnlyList<string> SplitNul(string text)
        {
            return text.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static IEnumerable<string> Lines(string text)
        {
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length > 0)
                {
                    yield return line;
                }
            }
        }
    }
}
