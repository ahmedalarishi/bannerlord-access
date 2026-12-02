using System;
using System.Collections.Generic;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>What a scrub ended with: the rewrite's counts, the problems its proof found, and the copy's folder.</summary>
    public sealed class ScrubResult
    {
        public ScrubResult(RewriteOutcome outcome, List<string> problems, string folder)
        {
            Outcome = outcome;
            Problems = problems;
            Folder = folder;
        }

        public RewriteOutcome Outcome { get; }

        /// <summary>Empty when the copy is proven to differ from the original by the plan and nothing else.</summary>
        public List<string> Problems { get; }

        public string Folder { get; }
    }

    /// <summary>
    /// Makes a scrubbed copy of a repository in a new folder and proves it. The original
    /// is only read: it is cloned, the clone is cut loose from it, the clone's history is
    /// rewritten through the plan, everything the rewrite replaced is deleted from the
    /// clone, and the clone is then compared with the original commit by commit.
    ///
    /// The copy has one branch, "main", made from the branch that was asked for. It has no
    /// remote: where it goes next is a decision, not a step of this tool.
    /// </summary>
    public static class ScrubCommand
    {
        public static ScrubResult Run(string originalRoot, string branch, string targetFolder, ScrubPlan plan)
        {
            if (Directory.Exists(targetFolder) && Directory.GetFileSystemEntries(targetFolder).Length > 0)
            {
                throw new GitException(targetFolder + " already exists and is not empty; a scrub always starts from a fresh copy.");
            }

            var original = new GitRepository(originalRoot);
            if (original.TryRun("rev-parse", "--verify", "--quiet", branch + "^{commit}") == null)
            {
                throw new GitException("The repository has no branch or commit named " + branch + ".");
            }

            // No hard links: the copy shares no file with the original. No checkout yet:
            // the files are written once, after the rewrite.
            original.Run("clone", "--quiet", "--no-hardlinks", "--no-checkout", "--single-branch", "--branch", branch, originalRoot, targetFolder);
            var copy = new GitRepository(targetFolder);
            if (copy.TryRun("config", "extensions.objectformat") is string format && format.Trim().Length > 0 && format.Trim() != "sha1")
            {
                throw new GitException("This repository numbers its objects with " + format.Trim() + "; the scrub writes SHA-1 objects only.");
            }

            copy.Run("remote", "remove", "origin");
            if (branch != "main")
            {
                copy.Run("branch", "-m", branch, "main");
            }

            RewriteOutcome outcome = HistoryRewriter.Rewrite(copy, plan);

            // The files of the rewritten tip, and nothing of the old history left behind:
            // no record of where branches used to point, and no object nothing points at.
            copy.Run("reset", "--quiet", "--hard", "main");
            copy.Run("reflog", "expire", "--expire=now", "--all");
            copy.Run("gc", "--quiet", "--prune=now");

            var problems = new List<string>();
            string? check = copy.TryRun("fsck", "--strict", "--no-progress");
            if (check == null)
            {
                problems.Add("git fsck found a fault in the copy's objects.");
            }

            problems.AddRange(ScrubVerifier.Verify(original, branch, copy, plan));
            return new ScrubResult(outcome, problems, targetFolder);
        }
    }
}
