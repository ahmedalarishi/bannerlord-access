using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>
    /// The proof that a scrub took out what the plan names and nothing else. It reads the
    /// original repository and the scrubbed copy side by side, commit by commit in the
    /// same order, and requires of every pair:
    ///
    /// - the commit's stored text is the same but for its folder id, its parents' ids
    ///   (which must be the rewritten ids of the original's parents), the names and
    ///   addresses it is signed with, and its message: these must be exactly the original
    ///   ones through the plan;
    /// - the same files at the same places with the same kinds, less the plan's removed
    ///   files and nothing else;
    /// - every file version exactly the original content through the plan, byte for byte.
    ///
    /// "Through the plan" holds the names of commits in it, each carried over to the commit
    /// that stands at the same place in the copy, and for a file of checksums the sums of
    /// the copy's own files.
    ///
    /// Then it searches everything the copy holds for each text the plan looks for.
    /// An empty list of problems means: proven.
    /// </summary>
    public sealed class ScrubVerifier
    {
        private const int MostProblems = 20;

        private readonly ScrubPlan _plan;
        private readonly Dictionary<string, GitObject> _before;
        private readonly Dictionary<string, GitObject> _after;
        private readonly List<string> _oldCommits;
        private readonly List<string> _newCommits;
        private readonly CommitNames _names;
        private readonly HashSet<string> _comparedFiles = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _problems = new List<string>();

        private ScrubVerifier(GitRepository original, string originalRevision, GitRepository scrubbed, ScrubPlan plan)
        {
            _plan = plan;
            _before = ReadAll(original, originalRevision);
            _after = ReadAll(scrubbed, "--all");
            _oldCommits = HistoryRewriter.CommitsOf(original, originalRevision);
            _newCommits = HistoryRewriter.CommitsOf(scrubbed, "--all");
            _names = new CommitNames(_oldCommits);
        }

        /// <param name="originalRevision">The branch of the original that became the copy's history.</param>
        public static List<string> Verify(GitRepository original, string originalRevision, GitRepository scrubbed, ScrubPlan plan)
        {
            return new ScrubVerifier(original, originalRevision, scrubbed, plan).Verify();
        }

        private List<string> Verify()
        {
            if (_oldCommits.Count != _newCommits.Count)
            {
                _problems.Add("The original has " + _oldCommits.Count + " commits and the copy " + _newCommits.Count + ".");
                return _problems;
            }

            for (int i = 0; i < _oldCommits.Count; i++)
            {
                _names.Add(_oldCommits[i], _newCommits[i]);
            }

            for (int i = 0; i < _oldCommits.Count && _problems.Count < MostProblems; i++)
            {
                CompareCommits("Commit " + (i + 1) + " (" + GitRepository.Short(_oldCommits[i]) + ")", _oldCommits[i], _newCommits[i]);
            }

            _problems.AddRange(_names.OfSeveral().Select(name => "The copy names a commit " + name + ", and that fits more than one of its commits."));
            SearchForLeftovers();
            return _problems;
        }

        private void CompareCommits(string name, string oldId, string newId)
        {
            if (!_before.TryGetValue(oldId, out GitObject? oldItem) || !_after.TryGetValue(newId, out GitObject? newItem))
            {
                _problems.Add(name + " could not be read on both sides.");
                return;
            }

            StoredCommit before = GitObjects.ParseCommit(oldItem.Content);
            StoredCommit after = GitObjects.ParseCommit(newItem.Content);
            CompareHeads(name, before, after);
            if (!Through(before.Message).SequenceEqual(after.Message))
            {
                _problems.Add(name + ": the message is not the original message through the plan.");
            }

            string? oldTree = Header(before, "tree ");
            string? newTree = Header(after, "tree ");
            if (oldTree == null || newTree == null)
            {
                _problems.Add(name + " has no folder.");
                return;
            }

            CompareFiles(name, Flatten(_before, oldTree), Flatten(_after, newTree));
        }

        private void CompareHeads(string name, StoredCommit before, StoredCommit after)
        {
            if (before.Headers.Count != after.Headers.Count)
            {
                _problems.Add(name + ": " + before.Headers.Count + " header lines became " + after.Headers.Count + ".");
                return;
            }

            for (int i = 0; i < before.Headers.Count; i++)
            {
                string was = before.Headers[i];
                string now = after.Headers[i];
                if (was.StartsWith("tree ", StringComparison.Ordinal) && now.StartsWith("tree ", StringComparison.Ordinal))
                {
                    continue; // the folders are compared file by file
                }

                // The times, and anything else that is no name or address: unchanged to the byte.
                string expected = was.StartsWith("parent ", StringComparison.Ordinal) ? "parent " + _names.NewIdOf(was.Substring(7)) : _plan.ApplyToHead(was);
                if (now != expected)
                {
                    _problems.Add(name + ": the header line '" + was.Split(' ')[0] + "' is not the original one through the plan.");
                }
            }
        }

        private void CompareFiles(string name, Dictionary<string, TreeEntry> before, Dictionary<string, TreeEntry> after)
        {
            foreach (KeyValuePair<string, TreeEntry> file in before)
            {
                if (_plan.Removes(file.Key))
                {
                    if (after.ContainsKey(file.Key))
                    {
                        _problems.Add(name + ": " + file.Key + " was to be removed and is still there.");
                    }

                    continue;
                }

                if (!after.TryGetValue(file.Key, out TreeEntry? now))
                {
                    _problems.Add(name + ": " + file.Key + " is missing from the copy.");
                    continue;
                }

                if (now.Mode != file.Value.Mode)
                {
                    _problems.Add(name + ": " + file.Key + " changed its kind.");
                }

                CompareVersions(name + ": " + file.Key, file.Key, file.Value, now, after);
            }

            foreach (string path in after.Keys)
            {
                if (!before.ContainsKey(path))
                {
                    _problems.Add(name + ": " + path + " is in the copy and not in the original.");
                }
            }
        }

        private void CompareVersions(string what, string path, TreeEntry before, TreeEntry after, Dictionary<string, TreeEntry> files)
        {
            string folder = path.Substring(0, path.LastIndexOf('/') + 1);
            bool sums = _plan.HoldsChecksums(path);

            // One pair of versions is compared once, however many commits hold it. What a file of
            // checksums has to say hangs on the files beside it too.
            string beside = sums ? string.Concat(files.Where(file => file.Key.StartsWith(folder, StringComparison.Ordinal)).Select(file => file.Value.Id)) : string.Empty;
            if (!_comparedFiles.Add(before.Id + ">" + after.Id + beside))
            {
                return;
            }

            if (!before.IsFile)
            {
                if (after.Id != before.Id)
                {
                    _problems.Add(what + " names another commit of another repository.");
                }

                return;
            }

            if (!_before.TryGetValue(before.Id, out GitObject? oldFile) || !_after.TryGetValue(after.Id, out GitObject? newFile))
            {
                _problems.Add(what + " could not be read on both sides.");
                return;
            }

            byte[] expected = Through(oldFile.Content);
            if (sums)
            {
                try
                {
                    expected = ChecksumFile.Renew(
                        expected, name => files.TryGetValue(folder + name, out TreeEntry? file) && _after.TryGetValue(file.Id, out GitObject? item) ? item.Content : null);
                }
                catch (GitException problem)
                {
                    _problems.Add(what + ": " + problem.Message);
                    return;
                }
            }

            if (!expected.SequenceEqual(newFile.Content))
            {
                _problems.Add(what + " differs by more than the plan's replacements.");
            }
        }

        private void SearchForLeftovers()
        {
            foreach (GitObject item in _after.Values.Where(item => item.Type != "tree"))
            {
                if (_plan.FirstFind(item.Content, 0, out int number) >= 0)
                {
                    // Named by its place in the plan: a report is no place for the text itself.
                    _problems.Add("A " + item.Type + " of the copy (" + GitRepository.Short(item.Id) + ") still holds the text of the plan's find number " + number + ".");
                }
            }
        }

        private byte[] Through(byte[] content) => _names.Carry(_plan.Apply(content));

        /// <summary>Every file of a folder and of the folders inside it, by its path.</summary>
        private static Dictionary<string, TreeEntry> Flatten(Dictionary<string, GitObject> objects, string treeId)
        {
            var files = new Dictionary<string, TreeEntry>(StringComparer.Ordinal);
            Flatten(objects, treeId, "", files);
            return files;
        }

        private static void Flatten(Dictionary<string, GitObject> objects, string treeId, string prefix, Dictionary<string, TreeEntry> files)
        {
            if (!objects.TryGetValue(treeId, out GitObject? tree))
            {
                throw new GitException("Folder " + treeId + " is named by a commit and not held by its repository.");
            }

            foreach (TreeEntry entry in GitObjects.ParseTree(tree.Content))
            {
                if (entry.IsFolder)
                {
                    Flatten(objects, entry.Id, prefix + entry.Name + "/", files);
                }
                else
                {
                    files[prefix + entry.Name] = entry;
                }
            }
        }

        private static string? Header(StoredCommit commit, string start)
        {
            string? line = commit.Headers.FirstOrDefault(h => h.StartsWith(start, StringComparison.Ordinal));
            return line?.Substring(start.Length);
        }

        private static Dictionary<string, GitObject> ReadAll(GitRepository repository, string revision)
        {
            var wanted = new List<string>();
            foreach (string line in HistoryRewriter.Lines(repository.Run("rev-list", "--objects", revision)))
            {
                int space = line.IndexOf(' ');
                wanted.Add(space < 0 ? line : line.Substring(0, space));
            }

            var objects = new Dictionary<string, GitObject>(StringComparer.Ordinal);
            repository.ReadObjects(wanted, item => objects[item.Id] = item);
            return objects;
        }
    }
}
