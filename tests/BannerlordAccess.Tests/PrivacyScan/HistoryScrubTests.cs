using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.PrivacyScan.Scrub;
using BannerlordAccess.Tests.Fakes;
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

        private static ScrubPlan Plan(bool withTheToken = true, string? alsoFind = null) => ScrubPlan.Parse(PlanText(withTheToken, alsoFind));

        private static string PlanText(bool withTheToken = true, string? alsoFind = null)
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

            return text.Append("remove: .env\n").ToString();
        }

        [Fact]
        public void TheCopyIsTheOriginalWithThePlanApplied_AndIsProvenSo()
        {
            // The four commits of main; the side branch is not in the copy.
            Assert.Contains("Rewritten: 4 commits; 1 file versions changed; 1 file entries removed; 1 commit messages and 0 signatures changed.", _copy.Said);
            Assert.Contains("Proven: every commit of the copy is its original with the plan applied and nothing else,", _copy.Said);

            // The original was only read.
            Assert.Equal(_copy.OriginalObjectsBefore, _scratch.Git.Run("rev-list", "--all", "--objects"));
        }

        /// <summary>
        /// Whoever starts a scrub goes by how the program ends. A copy that is proven can still hold
        /// something, and this one does. So it is the copy that is scanned last, for the private
        /// terms of the original too: the copy has no list of its own.
        /// </summary>
        [Fact]
        public void TheProgramEndsAsAScanOfTheCopyDoes()
        {
            Assert.Equal(1, _copy.Ended);
            Assert.Contains("Privacy scan of \"" + Path.GetFileName(_copy.Folder) + "\"", _copy.Said);
            Assert.Contains("This machine's own names: 1 finding.", _copy.Said);
        }

        [Fact]
        public void WhereTheCopyIsNotProven_TheProgramSaysWhyAndEndsWithoutAScan()
        {
            var said = new StringWriter();
            var result = new ScrubResult(new RewriteOutcome(), new List<string> { "a file more than there was" }, _copy.Folder);

            Assert.Equal(2, Program.EndOfScrub(result, _scratch.Git, said));

            Assert.Contains("NOT PROVEN.", said.ToString());
            Assert.EndsWith("- a file more than there was" + Environment.NewLine, said.ToString());
        }

        /// <summary>The plan names what is private, so it lies in the git folder. Without one a copy would be made that nothing was taken out of.</summary>
        [Fact]
        public void WithoutAPlanInTheGitFolder_NoCopyIsMade()
        {
            string into = _copy.Folder + " two";

            Assert.EndsWith(Path.Combine(".git", "info", Program.ScrubPlanFileName) + ".", Refusal("--into", into));
            Assert.False(Directory.Exists(into));
        }

        /// <summary>A slip in the name of an option, passed over in silence, would let another plan or another branch be taken.</summary>
        [Fact]
        public void AnOptionThatItDoesNotKnow_OrNoPlaceForTheCopy_StopsTheScrub()
        {
            Assert.Equal("Unknown option --plna for scrub.", Refusal("--into", _copy.Folder + " two", "--plna", "plan.txt"));
            Assert.Equal("scrub needs --into, the new folder for the copy.", Refusal());
        }

        private string Refusal(params string[] more)
        {
            string[] words = new[] { "scrub", "--repo", _scratch.Root, "--branch", "main" }.Concat(more).ToArray();
            return Assert.Throws<FormatException>(() => Program.Run(words, TextWriter.Null)).Message;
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

        /// <summary>
        /// One scrubbed copy for the whole class, made as a person makes it, through the program:
        /// that is a clone, a dozen git commands, and a scan of the copy.
        /// </summary>
        public sealed class ScrubbedCopy : IDisposable
        {
            private readonly ManyScriptsFolder _folder = new ManyScriptsFolder("privacy-scrub");

            public ScrubbedCopy(ScratchRepository scratch)
            {
                Folder = Path.Combine(_folder.Path, "copy");
                OriginalObjectsBefore = scratch.Git.Run("rev-list", "--all", "--objects");
                string plan = _folder.File("plan.txt");
                File.WriteAllText(plan, PlanText());
                var said = new StringWriter();
                Ended = Program.Run(new[] { "scrub", "--repo", scratch.Root, "--branch", "main", "--into", Folder, "--plan", plan }, said);
                Said = said.ToString();
            }

            public string Folder { get; }

            public string OriginalObjectsBefore { get; }

            /// <summary>What the program said of this scrub, and how it ended.</summary>
            public string Said { get; }

            public int Ended { get; }

            public void Dispose() => _folder.Dispose();
        }
    }
}
