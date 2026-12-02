using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>What a rewrite did, as counts: commits, file versions changed and removed, messages changed.</summary>
    public sealed class RewriteOutcome
    {
        public int Commits { get; set; }

        public int ChangedFileVersions { get; set; }

        public int RemovedFileVersions { get; set; }

        public int ChangedMessages { get; set; }
    }

    /// <summary>
    /// Rewrites every branch and tag of a repository through a <see cref="ScrubPlan"/>:
    /// each file version through the plan's replacements, each folder rebuilt from the
    /// rewritten versions without the removed files, each commit stored again with its
    /// new folder, its rewritten parents and its message through the same replacements.
    /// Nothing else of a commit is touched: its author, its dates, every other header
    /// line stay byte for byte, because the commit is its old stored text with those
    /// three things exchanged.
    ///
    /// It rewrites the repository it is given, in place. That repository is always a
    /// scratch copy made for the purpose (<see cref="ScrubCommand"/>); the original is
    /// never touched.
    /// </summary>
    public static class HistoryRewriter
    {
        public static RewriteOutcome Rewrite(GitRepository scratch, ScrubPlan plan)
        {
            string gitFolder = scratch.GitFolder();
            var outcome = new RewriteOutcome();
            var stored = new Dictionary<string, GitObject>(StringComparer.Ordinal);
            var newBlob = new Dictionary<string, string>(StringComparer.Ordinal);

            IReadOnlyList<string> ids = scratch.AllObjectIds();
            scratch.ReadObjects(ids.ToList(), item =>
            {
                if (item.Type != "blob")
                {
                    stored[item.Id] = item;
                    return;
                }

                byte[] rewritten = plan.Apply(item.Content);
                if (!ReferenceEquals(rewritten, item.Content))
                {
                    newBlob[item.Id] = GitObjects.Write(gitFolder, "blob", rewritten);
                    outcome.ChangedFileVersions++;
                }
            });

            var newTree = new Dictionary<string, string?>(StringComparer.Ordinal);
            var newObject = new Dictionary<string, string>(StringComparer.Ordinal);

            // Parents before children, so a commit's rewritten parents are known when it is stored.
            foreach (string id in Lines(scratch.Run("rev-list", "--all", "--topo-order", "--reverse")))
            {
                StoredCommit commit = GitObjects.ParseCommit(Stored(stored, id).Content);
                for (int i = 0; i < commit.Headers.Count; i++)
                {
                    string header = commit.Headers[i];
                    if (header.StartsWith("tree ", StringComparison.Ordinal))
                    {
                        string tree = RewriteTree(header.Substring(5), "", stored, newBlob, newTree, plan, gitFolder, outcome)
                            ?? GitObjects.Write(gitFolder, "tree", new byte[0]);
                        commit.Headers[i] = "tree " + tree;
                    }
                    else if (header.StartsWith("parent ", StringComparison.Ordinal))
                    {
                        commit.Headers[i] = "parent " + newObject[header.Substring(7)];
                    }
                    else if (header.StartsWith("gpgsig", StringComparison.Ordinal) || header.StartsWith("mergetag", StringComparison.Ordinal))
                    {
                        throw new GitException("Commit " + id + " is signed; a rewrite would break its signature, and this tool does not decide that.");
                    }
                }

                byte[] message = plan.Apply(commit.Message);
                if (!ReferenceEquals(message, commit.Message))
                {
                    outcome.ChangedMessages++;
                }

                newObject[id] = GitObjects.Write(gitFolder, "commit", GitObjects.SerializeCommit(new StoredCommit(commit.Headers, message)));
                outcome.Commits++;
            }

            // Tags that are objects of their own (they carry a message) point at the rewritten thing.
            foreach (KeyValuePair<string, GitObject> item in stored.Where(s => s.Value.Type == "tag").ToList())
            {
                StoredCommit tag = GitObjects.ParseCommit(item.Value.Content);
                for (int i = 0; i < tag.Headers.Count; i++)
                {
                    if (tag.Headers[i].StartsWith("object ", StringComparison.Ordinal)
                        && newObject.TryGetValue(tag.Headers[i].Substring(7), out string? target))
                    {
                        tag.Headers[i] = "object " + target;
                    }
                }

                newObject[item.Key] = GitObjects.Write(
                    gitFolder, "tag", GitObjects.SerializeCommit(new StoredCommit(tag.Headers, plan.Apply(tag.Message))));
            }

            foreach (string line in Lines(scratch.Run("for-each-ref", "--format=%(objectname) %(refname)")))
            {
                int space = line.IndexOf(' ');
                string target = line.Substring(0, space);
                string name = line.Substring(space + 1);
                bool kept = name.StartsWith("refs/heads/", StringComparison.Ordinal) || name.StartsWith("refs/tags/", StringComparison.Ordinal);
                if (!kept)
                {
                    // Anything else (a copy of a remote's branches, a stash) would keep the old history reachable.
                    scratch.Run("update-ref", "--no-deref", "-d", name);
                }
                else if (newObject.TryGetValue(target, out string? rewritten) && rewritten != target)
                {
                    scratch.Run("update-ref", name, rewritten);
                }
            }

            return outcome;
        }

        /// <summary>The rewritten folder's id; null when nothing is left in it.</summary>
        private static string? RewriteTree(
            string id,
            string prefix,
            Dictionary<string, GitObject> stored,
            Dictionary<string, string> newBlob,
            Dictionary<string, string?> newTree,
            ScrubPlan plan,
            string gitFolder,
            RewriteOutcome outcome)
        {
            // The same folder content can stand at two places, and a removed path is a place.
            string key = prefix + "\n" + id;
            if (newTree.TryGetValue(key, out string? known))
            {
                return known;
            }

            var entries = new List<TreeEntry>();
            bool changed = false;
            foreach (TreeEntry entry in GitObjects.ParseTree(Stored(stored, id).Content))
            {
                string path = prefix + entry.Name;
                if (entry.IsFolder)
                {
                    string? folder = RewriteTree(entry.Id, path + "/", stored, newBlob, newTree, plan, gitFolder, outcome);
                    changed |= folder != entry.Id;
                    if (folder != null)
                    {
                        entries.Add(new TreeEntry(entry.Mode, entry.NameBytes, folder));
                    }
                }
                else if (plan.Removes(path))
                {
                    changed = true;
                    outcome.RemovedFileVersions++;
                }
                else if (newBlob.TryGetValue(entry.Id, out string? blob))
                {
                    changed = true;
                    entries.Add(new TreeEntry(entry.Mode, entry.NameBytes, blob));
                }
                else
                {
                    entries.Add(entry);
                }
            }

            string? result = !changed ? id : entries.Count == 0 ? null : GitObjects.Write(gitFolder, "tree", GitObjects.SerializeTree(entries));
            newTree[key] = result;
            return result;
        }

        private static GitObject Stored(Dictionary<string, GitObject> stored, string id)
        {
            return stored.TryGetValue(id, out GitObject? item)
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
