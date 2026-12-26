using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>What a rewrite did, as counts.</summary>
    public sealed class RewriteOutcome
    {
        public int Commits { get; set; }

        public int ChangedFileVersions { get; set; }

        public int RemovedFileVersions { get; set; }

        public int ChangedMessages { get; set; }

        /// <summary>Commits whose author's or committer's name or address changed.</summary>
        public int ChangedSignatures { get; set; }

        /// <summary>Names of commits in files and messages that now give the commit's new id.</summary>
        public int CarriedNames { get; set; }

        /// <summary>Versions of a file of checksums that were written anew for the files beside it.</summary>
        public int RenewedChecksumFiles { get; set; }
    }

    /// <summary>
    /// Rewrites every branch and tag of a repository through a <see cref="ScrubPlan"/>:
    /// each file version through the plan's replacements, each folder rebuilt from the
    /// rewritten versions without the removed files, each commit stored again with its
    /// new folder, its rewritten parents, and its message and its signatures through the
    /// same replacements. Two things follow from the rewrite itself and are carried over
    /// with it: the names of commits in the texts (<see cref="CommitNames"/>), and the
    /// checksums in the files that the plan names for them (<see cref="ChecksumFile"/>).
    ///
    /// Nothing else of a commit is touched: its dates and every other header line stay
    /// byte for byte, because the commit is its old stored text with those things exchanged.
    ///
    /// It rewrites the repository it is given, in place. That repository is always a
    /// scratch copy made for the purpose (<see cref="ScrubCommand"/>); the original is
    /// never touched.
    /// </summary>
    public sealed class HistoryRewriter
    {
        private readonly GitRepository _scratch;
        private readonly ScrubPlan _plan;
        private readonly string _gitFolder;
        private readonly RewriteOutcome _outcome = new RewriteOutcome();

        /// <summary>The old objects by their ids. A file version leaves as it is rewritten.</summary>
        private readonly Dictionary<string, GitObject> _stored = new Dictionary<string, GitObject>(StringComparer.Ordinal);
        private readonly List<string> _commits;
        private readonly CommitNames _names;
        private readonly Dictionary<string, GitObject> _newFiles = new Dictionary<string, GitObject>(StringComparer.Ordinal);

        /// <summary>By place and id: the same folder can stand at two places, and a removed path is a place.</summary>
        private readonly Dictionary<string, string?> _newFolders = new Dictionary<string, string?>(StringComparer.Ordinal);

        private HistoryRewriter(GitRepository scratch, ScrubPlan plan)
        {
            _scratch = scratch;
            _plan = plan;
            _gitFolder = scratch.GitFolder();
            _commits = CommitsOf(scratch, "--all");
            _names = new CommitNames(_commits);
        }

        public static RewriteOutcome Rewrite(GitRepository scratch, ScrubPlan plan) => new HistoryRewriter(scratch, plan).Rewrite();

        /// <summary>
        /// The commits that a revision reaches, parents before children, and otherwise in the
        /// order of their time. A text can only name a commit that was there when it was
        /// written, also one of another branch, so this order knows every named commit in time.
        /// </summary>
        public static List<string> CommitsOf(GitRepository repository, string revision)
        {
            return Lines(repository.Run("rev-list", "--date-order", "--reverse", revision)).ToList();
        }

        private RewriteOutcome Rewrite()
        {
            _scratch.ReadObjects(_scratch.AllObjectIds().ToList(), item => _stored[item.Id] = item);
            foreach (string id in _commits)
            {
                _names.Add(id, NewCommit(id));
                _outcome.Commits++;
            }

            foreach (string line in Lines(_scratch.Run("for-each-ref", "--format=%(objectname) %(refname)")))
            {
                int space = line.IndexOf(' ');
                string target = line.Substring(0, space);
                string name = line.Substring(space + 1);
                bool kept = name.StartsWith("refs/heads/", StringComparison.Ordinal) || name.StartsWith("refs/tags/", StringComparison.Ordinal);
                if (!kept)
                {
                    // Anything else (a copy of a remote's branches, a stash) would keep the old history reachable.
                    _scratch.Run("update-ref", "--no-deref", "-d", name);
                }
                else if (NewTarget(target) is string rewritten && rewritten != target)
                {
                    _scratch.Run("update-ref", name, rewritten);
                }
            }

            _outcome.CarriedNames = _names.Carried;
            return _outcome;
        }

        private string NewCommit(string id)
        {
            StoredCommit commit = GitObjects.ParseCommit(Stored(id).Content);
            bool signature = false;
            for (int i = 0; i < commit.Headers.Count; i++)
            {
                string line = commit.Headers[i];
                if (line.StartsWith("tree ", StringComparison.Ordinal))
                {
                    commit.Headers[i] = "tree " + (NewFolder(line.Substring(5), "") ?? GitObjects.Write(_gitFolder, "tree", new byte[0]));
                }
                else if (line.StartsWith("parent ", StringComparison.Ordinal))
                {
                    commit.Headers[i] = "parent " + _names.NewIdOf(line.Substring(7));
                }
                else if (line.StartsWith("gpgsig", StringComparison.Ordinal) || line.StartsWith("mergetag", StringComparison.Ordinal))
                {
                    throw new GitException("Commit " + id + " is signed; a rewrite would break its signature, and this tool does not decide that.");
                }
                else
                {
                    commit.Headers[i] = _plan.ApplyToHead(line);
                    signature |= commit.Headers[i] != line;
                }
            }

            byte[] message = Through(commit.Message);
            _outcome.ChangedMessages += ReferenceEquals(message, commit.Message) ? 0 : 1;
            _outcome.ChangedSignatures += signature ? 1 : 0;
            return GitObjects.Write(_gitFolder, "commit", GitObjects.SerializeCommit(new StoredCommit(commit.Headers, message)));
        }

        /// <summary>What a branch or a tag points at now; null where it points at neither a commit nor a tag.</summary>
        private string? NewTarget(string id)
        {
            if (_names.NewIdOf(id) is string commit)
            {
                return commit;
            }

            if (Stored(id).Type != "tag")
            {
                return null;
            }

            // A tag that is an object of its own carries a message, and points at the rewritten thing.
            StoredCommit tag = GitObjects.ParseCommit(Stored(id).Content);
            List<string> head = tag.Headers.Select(line =>
                line.StartsWith("object ", StringComparison.Ordinal) ? "object " + (NewTarget(line.Substring(7)) ?? line.Substring(7)) : _plan.ApplyToHead(line)).ToList();
            return GitObjects.Write(_gitFolder, "tag", GitObjects.SerializeCommit(new StoredCommit(head, Through(tag.Message))));
        }

        /// <summary>The rewritten folder's id; null when nothing is left in it.</summary>
        private string? NewFolder(string id, string place)
        {
            string key = place + "\n" + id;
            if (_newFolders.TryGetValue(key, out string? known))
            {
                return known;
            }

            List<TreeEntry> old = GitObjects.ParseTree(Stored(id).Content);
            List<TreeEntry> kept = old.Where(entry => entry.IsFolder || !_plan.Removes(place + entry.Name)).ToList();
            _outcome.RemovedFileVersions += old.Count - kept.Count;
            var entries = new List<TreeEntry>();
            foreach (TreeEntry entry in kept)
            {
                string? rewritten = entry.IsFolder ? NewFolder(entry.Id, place + entry.Name + "/")
                    : _plan.HoldsChecksums(place + entry.Name) ? WithNewSums(entry, kept)
                    : entry.IsFile ? NewFile(entry.Id).Id
                    : entry.Id;
                if (rewritten != null)
                {
                    entries.Add(new TreeEntry(entry.Mode, entry.NameBytes, rewritten));
                }
            }

            string? result = entries.Count == 0 ? null : GitObjects.Write(_gitFolder, "tree", GitObjects.SerializeTree(entries));
            _newFolders[key] = result;
            return result;
        }

        /// <summary>A file of checksums, rewritten like every other one and then made to fit the new files beside it.</summary>
        private string WithNewSums(TreeEntry sums, List<TreeEntry> folder)
        {
            byte[] content = NewFile(sums.Id).Content;
            byte[] renewed = ChecksumFile.Renew(
                content, name => folder.FirstOrDefault(entry => entry.IsFile && entry.Name == name) is TreeEntry file ? NewFile(file.Id).Content : null);
            _outcome.RenewedChecksumFiles += renewed.SequenceEqual(content) ? 0 : 1;
            return GitObjects.Write(_gitFolder, "blob", renewed);
        }

        /// <summary>Each file version is rewritten once, at the first commit that holds it.</summary>
        private GitObject NewFile(string id)
        {
            if (!_newFiles.TryGetValue(id, out GitObject? file))
            {
                file = Stored(id);
                byte[] content = Through(file.Content);
                if (!ReferenceEquals(content, file.Content))
                {
                    file = new GitObject(GitObjects.Write(_gitFolder, "blob", content), "blob", content);
                    _outcome.ChangedFileVersions++;
                }

                _newFiles[id] = file;
                _stored.Remove(id);
            }

            return file;
        }

        private byte[] Through(byte[] content) => _names.Carry(_plan.Apply(content));

        private GitObject Stored(string id)
        {
            return _stored.TryGetValue(id, out GitObject? item)
                ? item
                : throw new GitException("The history names object " + id + ", which the repository does not hold.");
        }

        internal static IEnumerable<string> Lines(string text)
        {
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0)
                {
                    yield return line;
                }
            }
        }
    }
}
