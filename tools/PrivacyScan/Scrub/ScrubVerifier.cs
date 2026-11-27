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
    ///   (which must be the rewritten ids of the original's parents) and its message,
    ///   which must be exactly the original message through the plan;
    /// - the same files at the same places with the same kinds, less the plan's removed
    ///   files and nothing else;
    /// - every file version either the identical object, or exactly the original content
    ///   through the plan, byte for byte.
    ///
    /// Then it searches everything the copy holds for each text the plan looks for.
    /// An empty list of problems means: proven.
    /// </summary>
    public static class ScrubVerifier
    {
        /// <param name="originalRevision">The branch of the original that became the copy's history.</param>
        public static List<string> Verify(GitRepository original, string originalRevision, GitRepository scrubbed, ScrubPlan plan)
        {
            var problems = new List<string>();
            Dictionary<string, GitObject> before = ReadAll(original, new[] { originalRevision });
            Dictionary<string, GitObject> after = ReadAll(scrubbed, new[] { "--all" });

            List<string> oldCommits = HistoryRewriter.Lines(original.Run("rev-list", "--topo-order", "--reverse", originalRevision)).ToList();
            List<string> newCommits = HistoryRewriter.Lines(scrubbed.Run("rev-list", "--all", "--topo-order", "--reverse")).ToList();
            if (oldCommits.Count != newCommits.Count)
            {
                problems.Add("The original has " + oldCommits.Count + " commits and the copy " + newCommits.Count + ".");
                return problems;
            }

            var rewrittenId = new Dictionary<string, string>(StringComparer.Ordinal);
            var comparedBlobs = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < oldCommits.Count && problems.Count < 20; i++)
            {
                string oldId = oldCommits[i];
                string newId = newCommits[i];
                rewrittenId[oldId] = newId;
                string name = "Commit " + (i + 1) + " (" + GitRepository.Short(oldId) + ")";
                if (!before.TryGetValue(oldId, out GitObject? oldItem) || !after.TryGetValue(newId, out GitObject? newItem))
                {
                    problems.Add(name + " could not be read on both sides.");
                    continue;
                }

                StoredCommit oldCommit = GitObjects.ParseCommit(oldItem.Content);
                StoredCommit newCommit = GitObjects.ParseCommit(newItem.Content);
                CompareHeaders(name, oldCommit, newCommit, rewrittenId, problems);
                if (!plan.Apply(oldCommit.Message).SequenceEqual(newCommit.Message))
                {
                    problems.Add(name + ": the message is not the original message through the plan.");
                }

                string? oldTree = Header(oldCommit, "tree ");
                string? newTree = Header(newCommit, "tree ");
                if (oldTree == null || newTree == null)
                {
                    problems.Add(name + " has no folder.");
                    continue;
                }

                CompareFiles(name, Flatten(before, oldTree), Flatten(after, newTree), before, after, plan, comparedBlobs, problems);
            }

            SearchForLeftovers(after, plan, problems);
            return problems;
        }

        private static void CompareHeaders(
            string name, StoredCommit before, StoredCommit after, Dictionary<string, string> rewrittenId, List<string> problems)
        {
            if (before.Headers.Count != after.Headers.Count)
            {
                problems.Add(name + ": " + before.Headers.Count + " header lines became " + after.Headers.Count + ".");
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

                if (was.StartsWith("parent ", StringComparison.Ordinal))
                {
                    if (!rewrittenId.TryGetValue(was.Substring(7), out string? expected) || now != "parent " + expected)
                    {
                        problems.Add(name + ": a parent is not the rewritten form of the original's parent.");
                    }

                    continue;
                }

                // Author, committer, their dates, and anything else: unchanged to the byte.
                if (!string.Equals(was, now, StringComparison.Ordinal))
                {
                    problems.Add(name + ": the header line '" + was.Split(' ')[0] + "' changed.");
                }
            }
        }

        private static void CompareFiles(
            string name,
            Dictionary<string, TreeEntry> before,
            Dictionary<string, TreeEntry> after,
            Dictionary<string, GitObject> oldObjects,
            Dictionary<string, GitObject> newObjects,
            ScrubPlan plan,
            HashSet<string> comparedBlobs,
            List<string> problems)
        {
            foreach (KeyValuePair<string, TreeEntry> file in before)
            {
                if (plan.Removes(file.Key))
                {
                    if (after.ContainsKey(file.Key))
                    {
                        problems.Add(name + ": " + file.Key + " was to be removed and is still there.");
                    }

                    continue;
                }

                if (!after.TryGetValue(file.Key, out TreeEntry? now))
                {
                    problems.Add(name + ": " + file.Key + " is missing from the copy.");
                    continue;
                }

                if (now.Mode != file.Value.Mode)
                {
                    problems.Add(name + ": " + file.Key + " changed its kind.");
                }

                // One pair of versions is compared once, however many commits hold it.
                if (now.Id == file.Value.Id || !comparedBlobs.Add(file.Value.Id + ">" + now.Id))
                {
                    continue;
                }

                if (!oldObjects.TryGetValue(file.Value.Id, out GitObject? oldBlob) || !newObjects.TryGetValue(now.Id, out GitObject? newBlob))
                {
                    problems.Add(name + ": " + file.Key + " could not be read on both sides.");
                }
                else if (!plan.Apply(oldBlob.Content).SequenceEqual(newBlob.Content))
                {
                    problems.Add(name + ": " + file.Key + " differs by more than the plan's replacements.");
                }
            }

            foreach (string path in after.Keys)
            {
                if (!before.ContainsKey(path))
                {
                    problems.Add(name + ": " + path + " is in the copy and not in the original.");
                }
            }
        }

        private static void SearchForLeftovers(Dictionary<string, GitObject> after, ScrubPlan plan, List<string> problems)
        {
            List<byte[]> finds = plan.Finds.ToList();
            foreach (GitObject item in after.Values)
            {
                if (item.Type == "tree")
                {
                    continue;
                }

                for (int i = 0; i < finds.Count; i++)
                {
                    if (ScrubPlan.IndexOf(item.Content, finds[i], 0) >= 0)
                    {
                        // Named by its place in the plan: a report is no place for the text itself.
                        problems.Add("A " + item.Type + " of the copy (" + GitRepository.Short(item.Id)
                            + ") still holds the text of the plan's find number " + (i + 1) + ".");
                        break;
                    }
                }
            }
        }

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

        private static Dictionary<string, GitObject> ReadAll(GitRepository repository, string[] revisions)
        {
            var wanted = new List<string>();
            foreach (string line in HistoryRewriter.Lines(repository.Run(new[] { "rev-list", "--objects" }.Concat(revisions).ToArray())))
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
