using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan
{
    /// <summary>What a scan is asked to look at: the repository, its history or not, built files, and what is accepted.</summary>
    public sealed class ScanOptions
    {
        public string RepositoryRoot { get; set; } = ".";

        /// <summary>Every file version, message and signature in the history, not just the files as they are now.</summary>
        public bool History { get; set; } = true;

        /// <summary>
        /// The push whose sent part alone is read (rounds 115 and 171): the commits and tags that
        /// the remote does not have, with their file versions, file names, messages and signatures.
        /// Neither the working folder nor the local git settings is read: a push sends neither.
        /// </summary>
        public Push? Push { get; set; }

        /// <summary>Folders or files that were built from the repository: programs, libraries, packages.</summary>
        public List<string> BuiltPaths { get; } = new List<string>();

        public IdentityTerms Terms { get; set; } = IdentityTerms.None;

        public AllowList Allow { get; set; } = AllowList.Empty;

        public string? AllowListName { get; set; }
    }

    /// <summary>
    /// One scan of a repository: the files as they are now, every version of every file the
    /// history can reach, the messages and signatures of its commits and tags, the local git
    /// settings, and, when asked, built files.
    /// </summary>
    public sealed class RepositoryScan
    {
        /// <summary>Files beyond this are named as not examined instead of being read.</summary>
        private const long LargestFile = 48L * 1024 * 1024;

        private static readonly Regex CoAuthor = new Regex(
            @"^Co-authored-by:\s*(?<name>.*?)\s*<(?<email>[^>]+)>\s*$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Multiline);

        private readonly ScanOptions _options;
        private readonly TextScanner _scanner;

        public RepositoryScan(ScanOptions options)
        {
            _options = options;
            _scanner = new TextScanner(RuleCatalog.Standard.Concat(options.Terms.ToRules()));
        }

        public ScanReport Run()
        {
            string root = Path.GetFullPath(_options.RepositoryRoot);
            var repository = new GitRepository(root);
            var report = new ScanReport(Path.GetFileName(root.TrimEnd('\\', '/')))
            {
                AllowListName = _options.AllowListName,
            };

            if (_options.Push != null)
            {
                ScanPush(repository, report, _options.Push);
            }
            else
            {
                ScanWorkingTree(repository, report);
                if (_options.History)
                {
                    ScanHistory(repository, report, GitRepository.Everything);
                }

                ScanGitSettings(repository, report);
            }
            foreach (string built in _options.BuiltPaths)
            {
                ScanBuilt(root, built, report);
            }

            report.Problems.AddRange(_scanner.Problems);
            report.Apply(_options.Allow);
            // Only a scan that looked everywhere can call an entry unneeded: an entry for
            // built files accepts nothing in a scan that read none.
            if (_options.History && _options.BuiltPaths.Count > 0)
            {
                foreach (string unused in _options.Allow.UnusedEntries())
                {
                    report.Notes.Add("The allow list's " + unused + " accepted nothing in this scan; it can go.");
                }
            }

            return report;
        }

        private void ScanWorkingTree(GitRepository repository, ScanReport report)
        {
            IReadOnlyList<string> tracked = repository.TrackedFiles();
            IReadOnlyList<string> fresh = repository.UncommittedNewFiles();
            report.Stats.TreeFiles = tracked.Count + fresh.Count;
            report.Stats.UncommittedFiles = fresh.Count;

            foreach (string path in tracked.Concat(fresh))
            {
                AddFileNameFindings(report, path, new Occurrence(Place.WorkingTree, path));
                string full = Path.Combine(repository.Root, path.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(full))
                {
                    continue; // removed from the folder and not committed yet: nothing to read
                }

                byte[]? bytes = ReadFile(full, path, report);
                if (bytes == null)
                {
                    continue;
                }

                foreach (ContentHit hit in ScanContent(bytes, path))
                {
                    report.Add(hit.Rule, hit.Value, new Occurrence(Place.WorkingTree, path, hit.Line));
                }
            }
        }

        /// <summary>
        /// Reads what a push sends. What the remote has is the remote's own answer: git hands it
        /// over for a branch that is there, and for a new one the remote is asked. What this folder
        /// remembers of a remote says nothing about it, since the push can go to another one.
        /// </summary>
        private void ScanPush(GitRepository repository, ScanReport report, Push push)
        {
            report.Stats.PushedTo = push.Where;
            List<string> sent = push.Refs.Where(one => one.Sent != null).Select(one => one.Sent!).ToList();
            if (sent.Count == 0)
            {
                return; // a branch is deleted, or the remote lacks nothing
            }

            List<string> there = push.Refs.Where(one => one.There != null).Select(one => one.There!).ToList();
            if (push.Refs.Any(one => one.Sent != null && one.There == null))
            {
                IReadOnlyList<string>? answer = repository.IdsAt(push.Address);
                if (answer == null)
                {
                    report.Notes.Add("A branch or tag is new at the remote, and the remote did not say what it has."
                        + " So all that stands behind it was read, also what may be there already.");
                }

                there.AddRange(answer ?? new string[0]);
            }

            ScanHistory(repository, report, repository.Beyond(sent, there));
        }

        private void ScanHistory(GitRepository repository, ScanReport report, IReadOnlyList<string> revisions)
        {
            IReadOnlyList<string> ids = repository.ObjectIds(revisions);
            Dictionary<string, BlobOrigin> origins = repository.BlobOrigins(revisions);
            var authors = new Dictionary<string, int>(StringComparer.Ordinal);
            var committers = new Dictionary<string, int>(StringComparer.Ordinal);
            var coAuthors = new Dictionary<string, int>(StringComparer.Ordinal);
            report.Stats.HistoryScanned = true;

            // The names by themselves: a file that gets another name sends that name, and no
            // content that is new.
            foreach (KeyValuePair<string, BlobOrigin> version in origins)
            {
                foreach (string path in version.Value.Paths)
                {
                    AddFileNameFindings(report, path, new Occurrence(Place.History, path, 0, version.Key, version.Value.Commit, version.Value.Date));
                }
            }

            // The file versions in the order in which they came in: the report says in which commit a
            // finding was first, and a day can have many.
            List<string> wanted = ids.Where(id => !origins.ContainsKey(id)).Concat(origins.Keys.Intersect(ids)).ToList();
            int read = repository.ReadObjects(wanted, item =>
            {
                string shortId = GitRepository.Short(item.Id);
                if (item.Type == "commit" || item.Type == "tag")
                {
                    CommitInfo info = GitRepository.ParseCommit(item.Content);
                    string label = item.Type == "tag" ? "tag " + shortId : shortId;
                    if (item.Type == "commit")
                    {
                        report.Stats.Commits++;
                        Tally(authors, info.AuthorName, info.AuthorEmail);
                        Tally(committers, info.CommitterName, info.CommitterEmail);
                        foreach (Match match in CoAuthor.Matches(info.Message.Replace("\r", "")))
                        {
                            Tally(coAuthors, match.Groups["name"].Value, match.Groups["email"].Value);
                        }
                    }

                    foreach (TextHit hit in _scanner.ScanText(info.Message, "the message of " + label))
                    {
                        report.Add(hit.Hit.Rule, hit.Hit.Value, new Occurrence(Place.CommitMessage, label, hit.Line, commit: shortId, date: info.Date));
                    }

                    // A merge carries all that the signed tag said which came in with it.
                    foreach (TextHit hit in _scanner.ScanText(info.Further, "the head of " + label))
                    {
                        report.Add(hit.Hit.Rule, hit.Hit.Value, new Occurrence(Place.CommitMessage, label, commit: shortId, date: info.Date));
                    }

                    // The signatures themselves: a real address there is published with every commit.
                    foreach (string signature in new[] { info.AuthorName + " <" + info.AuthorEmail + ">", info.CommitterName + " <" + info.CommitterEmail + ">" }.Distinct())
                    {
                        foreach (RuleHit hit in _scanner.ScanLine(signature, "the signature of " + label))
                        {
                            report.Add(hit.Rule, hit.Value, new Occurrence(Place.CommitSignature, label, commit: shortId, date: info.Date));
                        }
                    }
                }
                else if (item.Type == "blob")
                {
                    report.Stats.FileVersions++;
                    origins.TryGetValue(item.Id, out BlobOrigin? origin);
                    IEnumerable<string> paths = origin != null && origin.Paths.Count > 0
                        ? (IEnumerable<string>)origin.Paths
                        : new[] { "(a file version no commit lists: " + shortId + ")" };
                    List<ContentHit> hits = ScanContent(item.Content, "file version " + shortId).ToList();
                    foreach (string path in paths)
                    {
                        foreach (ContentHit hit in hits)
                        {
                            report.Add(hit.Rule, hit.Value, new Occurrence(Place.History, path, hit.Line, item.Id, origin?.Commit, origin?.Date));
                        }
                    }
                }
            });

            if (read != ids.Distinct().Count())
            {
                report.Problems.Add("The history lists " + ids.Distinct().Count() + " objects and git stores " + read
                    + " of them; the rest could not be examined.");
            }

            AddSignatures(report, authors, committers, coAuthors);
        }

        private static void AddSignatures(
            ScanReport report,
            Dictionary<string, int> authors,
            Dictionary<string, int> committers,
            Dictionary<string, int> coAuthors)
        {
            foreach (KeyValuePair<string, int> author in authors)
            {
                string[] parts = author.Key.Split('\n');
                bool alsoCommitter = committers.TryGetValue(author.Key, out int committed) && committed == author.Value;
                report.Signatures.Add(new Signature(alsoCommitter ? "Author and committer" : "Author", parts[0], parts[1], author.Value));
            }

            foreach (KeyValuePair<string, int> committer in committers)
            {
                if (authors.TryGetValue(committer.Key, out int authored) && authored == committer.Value)
                {
                    continue;
                }

                string[] parts = committer.Key.Split('\n');
                report.Signatures.Add(new Signature("Committer", parts[0], parts[1], committer.Value));
            }

            foreach (KeyValuePair<string, int> coAuthor in coAuthors)
            {
                string[] parts = coAuthor.Key.Split('\n');
                report.Signatures.Add(new Signature("Co-author", parts[0], parts[1], coAuthor.Value));
            }
        }

        private static void Tally(Dictionary<string, int> tally, string name, string email)
        {
            string key = name.Trim() + "\n" + email.Trim();
            tally.TryGetValue(key, out int count);
            tally[key] = count + 1;
        }

        private void ScanGitSettings(GitRepository repository, ScanReport report)
        {
            string config = Path.Combine(repository.GitFolder(), "config");
            if (!File.Exists(config))
            {
                return;
            }

            report.Stats.GitSettingsScanned = true;
            string text = BinaryText.DecodeText(File.ReadAllBytes(config));
            foreach (TextHit hit in _scanner.ScanText(text, "the local git settings"))
            {
                report.Add(hit.Hit.Rule, hit.Hit.Value, new Occurrence(Place.LocalGitSettings, ".git/config", hit.Line));
            }
        }

        private void ScanBuilt(string root, string built, ScanReport report)
        {
            string full = Path.GetFullPath(Path.IsPathRooted(built) ? built : Path.Combine(root, built));
            IEnumerable<string> files;
            if (Directory.Exists(full))
            {
                files = Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories);
            }
            else if (File.Exists(full))
            {
                files = new[] { full };
            }
            else
            {
                report.Problems.Add("The built path " + built + " does not exist; nothing was examined there.");
                return;
            }

            foreach (string file in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                string name = Relative(root, file);
                report.Stats.BuiltFiles++;
                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (extension == ".zip" || extension == ".nupkg")
                {
                    ScanArchive(file, name, report);
                    continue;
                }

                if (extension == ".7z" || extension == ".rar" || extension == ".gz" || extension == ".tar" || extension == ".xz")
                {
                    report.Notes.Add(name + " was not opened: this scan reads zip archives only.");
                    continue;
                }

                byte[]? bytes = ReadFile(file, name, report);
                if (bytes != null)
                {
                    AddBuiltHits(report, name, bytes);
                }
            }
        }

        private void ScanArchive(string file, string name, ScanReport report)
        {
            try
            {
                using (ZipArchive archive = ZipFile.OpenRead(file))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        if (entry.Length == 0)
                        {
                            continue;
                        }

                        string entryName = name + "!" + entry.FullName;
                        if (entry.Length > LargestFile)
                        {
                            report.Problems.Add(entryName + " is too large to read (" + entry.Length + " bytes); it was not examined.");
                            continue;
                        }

                        using (Stream stream = entry.Open())
                        using (var buffer = new MemoryStream())
                        {
                            stream.CopyTo(buffer);
                            AddBuiltHits(report, entryName, buffer.ToArray());
                        }
                    }
                }
            }
            catch (InvalidDataException problem)
            {
                report.Problems.Add(name + " could not be opened as a zip archive (" + problem.Message + "); it was not examined.");
            }
        }

        private void AddBuiltHits(ScanReport report, string name, byte[] bytes)
        {
            foreach (ContentHit hit in ScanContent(bytes, name))
            {
                report.Add(hit.Rule, hit.Value, new Occurrence(Place.BuiltFile, name, hit.Line));
            }
        }

        private static void AddFileNameFindings(ScanReport report, string path, Occurrence occurrence)
        {
            foreach (FileNameRule rule in RuleCatalog.FileNames)
            {
                if (rule.Matches(path))
                {
                    report.Add(rule.Rule, path, occurrence);
                }
            }
        }

        /// <summary>
        /// The findings in one file's bytes. A text file gives each finding its line; a
        /// binary file gives each distinct finding once, with no line.
        /// </summary>
        private IEnumerable<ContentHit> ScanContent(byte[] bytes, string source)
        {
            if (!BinaryText.LooksBinary(bytes))
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (TextHit hit in _scanner.ScanText(BinaryText.DecodeText(bytes), source))
                {
                    if (seen.Add(hit.Line + "\n" + hit.Hit.Rule.Id + "\n" + hit.Hit.Value))
                    {
                        yield return new ContentHit(hit.Hit.Rule, hit.Hit.Value, hit.Line);
                    }
                }

                yield break;
            }

            var distinct = new HashSet<string>(StringComparer.Ordinal);
            foreach (TextHit hit in _scanner.ScanText(BinaryText.ExtractStrings(bytes), source))
            {
                if (distinct.Add(hit.Hit.Rule.Id + "\n" + hit.Hit.Value))
                {
                    yield return new ContentHit(hit.Hit.Rule, hit.Hit.Value, 0);
                }
            }
        }

        private static byte[]? ReadFile(string full, string name, ScanReport report)
        {
            try
            {
                long length = new FileInfo(full).Length;
                if (length > LargestFile)
                {
                    report.Problems.Add(name + " is too large to read (" + length + " bytes); it was not examined.");
                    return null;
                }

                return File.ReadAllBytes(full);
            }
            catch (IOException problem)
            {
                report.Problems.Add(name + " could not be read (" + problem.Message + "); it was not examined.");
                return null;
            }
            catch (UnauthorizedAccessException problem)
            {
                report.Problems.Add(name + " could not be read (" + problem.Message + "); it was not examined.");
                return null;
            }
        }

        private static string Relative(string root, string file)
        {
            string prefix = root.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            string relative = file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? file.Substring(prefix.Length) : file;
            return relative.Replace('\\', '/');
        }

        private sealed class ContentHit
        {
            public ContentHit(Rule rule, string value, int line)
            {
                Rule = rule;
                Value = value;
                Line = line;
            }

            public Rule Rule { get; }

            public string Value { get; }

            public int Line { get; }
        }
    }
}
