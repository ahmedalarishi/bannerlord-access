using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.PrivacyScan.Scrub;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The scrub against the scratch repository: a copy is made, a planted token, a planted
    /// account folder, a planted number in a commit message and a file are taken out of
    /// every commit, and the copy must then be provably the original with exactly that
    /// done to it, while the original is not touched at all.
    /// </summary>
    [Collection(ScratchRepositoryCollection.Name)]
    public sealed class HistoryScrubTests : IClassFixture<HistoryScrubTests.ScrubbedCopy>
    {
        private readonly ScratchRepository _scratch;
        private readonly ScrubbedCopy _copy;

        public HistoryScrubTests(ScratchRepository scratch, ScrubbedCopy copy)
        {
            _scratch = scratch;
            _copy = copy;
        }

        private static ScrubPlan Plan(bool withTheToken = true, string? alsoFind = null)
        {
            var text = new StringBuilder();
            if (withTheToken)
            {
                text.Append("find: ").Append(Sample.GitHubToken).Append("\nwith: <token>\n");
            }

            text.Append("find: ").Append(Sample.Profile("Leopold", "project")).Append("\nwith: <the project folder>\n");
            text.Append("find: ").Append(Sample.SteamId).Append("\nwith: <an account>\n");
            if (alsoFind != null)
            {
                text.Append("find: ").Append(alsoFind).Append("\nwith: <gone>\n");
            }

            text.Append("remove: .env\n");
            return ScrubPlan.Parse(text.ToString());
        }

        [Fact]
        public void TheCopyIsTheOriginalWithThePlanApplied_AndIsProvenSo()
        {
            ScrubResult result = _copy.Result;

            Assert.Empty(result.Problems);
            Assert.Equal(4, result.Outcome.Commits); // the four commits of main; the side branch is not in the copy
            Assert.True(result.Outcome.ChangedFileVersions >= 1);
            Assert.Equal(1, result.Outcome.ChangedMessages);
            Assert.True(result.Outcome.RemovedFileVersions >= 1);

            // The original was only read.
            Assert.Equal(_copy.OriginalObjectsBefore, _scratch.Git.Run("rev-list", "--all", "--objects"));
        }

        [Fact]
        public void WhatThePlanNamesIsGone_AndNothingElseIs()
        {
            var options = new ScanOptions
            {
                RepositoryRoot = _copy.Folder,
                Terms = new IdentityTerms("Leopold", Sample.Profile("Leopold"), "SCRATCH-PC"),
            };
            ScanReport copy = new RepositoryScan(options).Run();

            Assert.DoesNotContain(copy.Findings, f => f.Rule.Id == "github-token");
            Assert.DoesNotContain(copy.Findings, f => f.Rule.Id == "own-account-folder");
            Assert.DoesNotContain(copy.Findings, f => f.Rule.Id == "steam-id");
            Assert.DoesNotContain(copy.Findings, f => f.Rule.Id == "key-file");

            Assert.Contains(copy.Findings, f => f.Rule.Id == "email" && f.Value == _scratch.ContactAddress);
            Assert.Contains(copy.Findings, f => f.Rule.Id == "account-folder" && f.Value == "ottilie");
        }

        [Fact]
        public void TheCopysHistoryReadsTheSame_WithOneBranchAndNoRemote()
        {
            var copy = new GitRepository(_copy.Folder);

            // Same subjects, same days, same signatures, in the same order.
            Assert.Equal(
                _scratch.Git.Run("log", "--format=%s|%an|%ae|%ad|%cd", "main"),
                copy.Run("log", "--format=%s|%an|%ae|%ad|%cd", "main"));
            Assert.Equal("main", copy.Run("branch", "--format=%(refname:short)").Trim());
            Assert.Equal("", copy.Run("remote").Trim());
            Assert.Contains("release by", copy.Run("tag", "-l", "-n1", "v1"));

            // The tip's files are written out; the first commit's removed lines read as planned.
            Assert.True(File.Exists(Path.Combine(_copy.Folder, "contact.md")));
            string first = copy.Run("rev-list", "--max-parents=0", "main").Trim();
            string notes = copy.Run("show", first + ":notes.txt");
            Assert.Contains("token <token>", notes);
            Assert.Contains("folder <the project folder>", notes);
            Assert.Contains("steam <an account>", copy.Run("log", "--format=%B", "main"));
        }

        [Fact]
        public void ACopyThatDiffersByMoreThanThePlanIsNotProven()
        {
            // Judged by a plan that does not know about the token, the copy changed "too much".
            List<string> problems = ScrubVerifier.Verify(_scratch.Git, "main", new GitRepository(_copy.Folder), Plan(withTheToken: false));

            Assert.Contains(problems, p => p.Contains("notes.txt") && p.Contains("more than the plan"));
        }

        [Fact]
        public void ATextThePlanLooksForThatIsStillThere_IsFound_AndNotSpelledOut()
        {
            // The contact line was never in the plan the copy was made with; a plan that names it must object.
            ScrubPlan stricter = Plan(alsoFind: "Write to");

            List<string> problems = ScrubVerifier.Verify(_scratch.Git, "main", new GitRepository(_copy.Folder), stricter);

            Assert.Contains(problems, p => p.Contains("still holds the text of the plan's find number 4"));
            Assert.DoesNotContain(problems, p => p.Contains("Write to"));
        }

        [Fact]
        public void AFolderThatIsNotEmptyIsNeverScrubbedInto()
        {
            GitException problem = Assert.Throws<GitException>(() => ScrubCommand.Run(_scratch.Root, "main", _copy.Folder, Plan()));

            Assert.Contains("not empty", problem.Message);
        }

        [Fact]
        public void AStoredFolderReadsAndWritesBackUnchanged()
        {
            string tree = _scratch.Git.Run("rev-parse", "main^{tree}").Trim();
            byte[]? content = null;
            _scratch.Git.ReadObjects(new List<string> { tree }, item => content = item.Content);

            List<TreeEntry> entries = GitObjects.ParseTree(content!);

            Assert.Contains(entries, e => e.Name == "contact.md" && e.Mode == "100644");
            Assert.Equal(content, GitObjects.SerializeTree(entries));
            Assert.Equal(tree, GitObjects.IdOf("tree", content!));
        }

        /// <summary>One scrubbed copy for the whole class: making it is a clone and a dozen git commands.</summary>
        public sealed class ScrubbedCopy : IDisposable
        {
            public ScrubbedCopy(ScratchRepository scratch)
            {
                Folder = Path.Combine(Path.GetTempPath(), "privacy-scrub-test-" + Guid.NewGuid().ToString("N"));
                OriginalObjectsBefore = scratch.Git.Run("rev-list", "--all", "--objects");
                Result = ScrubCommand.Run(scratch.Root, "main", Folder, Plan());
            }

            public string Folder { get; }

            public string OriginalObjectsBefore { get; }

            public ScrubResult Result { get; }

            public void Dispose()
            {
                if (!Directory.Exists(Folder))
                {
                    return;
                }

                foreach (string file in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(Folder, recursive: true);
            }
        }
    }
}
