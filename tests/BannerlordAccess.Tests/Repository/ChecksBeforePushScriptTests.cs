using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The script that runs the three checks before a push, tools/dev/checks-before-push.py. It is
    /// run here from a copy in a small repository, beside stand-ins for the three tools that it
    /// starts. A stand-in writes down that it was started and with what, says a line or two, and
    /// ends as its case tells it to. No test starts the script where it lies: there it would build
    /// and search the real repository. Which commits a push sends is held by CommitsOfAPushTests.
    /// </summary>
    public sealed class ChecksBeforePushScriptTests : IClassFixture<ChecksBeforePushScriptTests.Runs>
    {
        private const string Script = "tools/dev/checks-before-push.py";

        private readonly Runs _runs;

        public ChecksBeforePushScriptTests(Runs runs)
        {
            _runs = runs;
        }

        /// <summary>One start of the script: how each stand-in ends, what the scan says last, and what the script is started with.</summary>
        internal sealed class Case
        {
            public Case(string name, params string[] startedWith)
            {
                Name = name;
                StartedWith = startedWith;
            }

            public string Name { get; }

            public string[] StartedWith { get; }

            public int Each { get; set; }

            public int Compare { get; set; }

            public int Scan { get; set; }

            public string ScanSays { get; set; } = "Result: nothing open.";

            /// <summary>The scratch folder is named inside the repository.</summary>
            public bool ScratchInside { get; set; }
        }

        /// <summary>How one start ended: its exit code, the lines it wrote, and the stand-ins that were started, in their order.</summary>
        internal sealed class Ended
        {
            public Ended(int exitCode, string output, string[] calls)
            {
                ExitCode = exitCode;
                Output = output;
                Lines = output.Replace("\r\n", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                Calls = calls;
            }

            public int ExitCode { get; }

            public string Output { get; }

            public string[] Lines { get; }

            public string[] Calls { get; }
        }

        /// <summary>
        /// Every case, run once for the whole class: starting PowerShell twice for each is the slow
        /// part. One repository serves them all, one after another. At first the remote has every
        /// commit, then it lacks one, and from then on two.
        /// </summary>
        public sealed class Runs : IDisposable
        {
            private const string Starter = "tools/hooks/starter";
            private const string HookInForce = ".git/hooks/pre-push";

            /// <summary>In the starter's place. The script compares it and never runs it: its own push only pretends.</summary>
            private const string StarterText = "#!/bin/sh\necho the hook ran >&2\nexit 1\n";

            private const string Findings = "Result: 0 secrets, 1 of this machine's names, 0 personal findings, 1 thing worth a look.";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("checks-before-push");
            private readonly Dictionary<string, Ended> _ended = new Dictionary<string, Ended>(StringComparer.Ordinal);
            private readonly SmallRepository _repository;
            private readonly GitRepository _remote;

            public Runs()
            {
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                _repository.Write(Script, File.ReadAllText(RepositoryTree.FullPath(Root, Script)));
                _repository.Commit("Round 6: what the remotes have", (Starter, StarterText), ("notes.txt", "one\n"));
                _remote = new GitRepository(Path.Combine(_scratch.Path, "remote.git"));
                _repository.Git.Run("init", "-q", "--bare", "-b", "main", _remote.Root);
                _repository.Git.Run("remote", "add", "origin", _remote.Root);
                _repository.Git.Run("push", "-q", "-u", "origin", "main");
                RemoteHad = _remote.Run("rev-parse", "main").Trim();
                _repository.Write(HookInForce, StarterText);

                Run(new Case("nothing to push"));
                string older = _repository.Commit("Round 7: a change", ("notes.txt", "one\ntwo\n"));
                Run(new Case("one commit, and the scan stops before its result") { ScanSays = "The scan's own program was not found." });
                Commits = new[] { older, _repository.Commit("Round 7: one more", ("notes.txt", "one\ntwo\nthree\n")) };
                foreach (Case one in WithCommits())
                {
                    Run(one);
                }

                // The scan before the push itself: git would run none, or an older one.
                _repository.Git.Run("config", "core.hooksPath", "tools/hooks");
                Run(new Case("git looks for the hook elsewhere"));
                _repository.Git.Run("config", "--unset", "core.hooksPath");
                _repository.Write(HookInForce, StarterText + "# older\n");
                Run(new Case("an older starter"));
                File.Delete(RepositoryTree.FullPath(_repository.Folder, HookInForce));
                Run(new Case("no starter"));
                File.Delete(RepositoryTree.FullPath(_repository.Folder, Starter));
                Run(new Case("no starter, and none to copy"));
            }

            private IEnumerable<Case> WithCommits()
            {
                yield return new Case("all pass");
                yield return new Case("a commit fails", "--at-once", "1", "--to", _remote.Root, "HEAD:main") { Each = 1 };
                yield return new Case("the scan has findings", "--round", "7") { Scan = 1, ScanSays = Findings };
                yield return new Case("the comparison stops and the scan could not examine everything") { Compare = 3, Scan = 2, ScanSays = "Result: 0 secrets, 2 places that could not be read." };
                yield return new Case("git would not push", "--to", "origin", "topic");
                yield return new Case("the scratch folder lies in the repository") { ScratchInside = true };
                yield return new Case("a switch with a slip", "--at-onse", "2");
                yield return new Case("a round of zero", "--round", "0");
                yield return new Case("a number in letters", "--at-once", "two");
            }

            /// <summary>The short names of the two commits that the remote does not have, the older first.</summary>
            public string[] Commits { get; }

            /// <summary>The folder that the script is handed for its clones.</summary>
            public string Trees => Path.Combine(_scratch.Path, "trees");

            /// <summary>Where the remote's branch stood before the first start of the script.</summary>
            public string RemoteHad { get; }

            /// <summary>Where the remote's branch stands now.</summary>
            public string RemoteHas => _remote.Run("rev-parse", "main").Trim();

            internal Ended this[string name] => _ended[name];

            public void Dispose()
            {
                _scratch.Dispose();
            }

            /// <summary>
            /// Writes the three stand-ins for a case, starts the copy of the script, and keeps how it
            /// ended. A stand-in finds the list of calls from where it lies itself: a script for Windows
            /// PowerShell holds no letter outside ASCII, and the scratch folder's name has many.
            /// </summary>
            private void Run(Case one)
            {
                string calls = Path.Combine(_scratch.Path, "calls.txt");
                File.Delete(calls);
                _repository.Write(
                    "tools/dev/check-each-commit.py",
                    "import io, os, sys\n"
                    + "here = os.path.dirname(os.path.abspath(__file__))\n"
                    + "with io.open(os.path.join(here, '..', '..', '..', 'calls.txt'), 'a', encoding='utf-8') as calls:\n"
                    + "    calls.write('each ' + ' '.join(sys.argv[1:]) + '\\n')\n"
                    + "print('the first check says its lines')\n"
                    + "print('" + (one.Each == 0 ? "2 commits passed, in 9 s" : "1 of 2 commits did not pass, in 9 s") + "')\n"
                    + "sys.exit(" + one.Each + ")\n");
                _repository.Write(
                    "tools/compare-commits.ps1",
                    "[CmdletBinding(PositionalBinding = $false)]\n"
                    + "param([string]$Commits, [int]$Round = 0)\n"
                    + "[System.IO.File]::AppendAllText((Join-Path $PSScriptRoot '..\\..\\calls.txt'), \"compare -Commits '$Commits' -Round $Round`n\")\n"
                    + "Write-Output 'the comparison says its lines'\n"
                    + "exit " + one.Compare + "\n");
                _repository.Write(
                    "tools/privacy-scan.ps1",
                    "[CmdletBinding(PositionalBinding = $false)]\n"
                    + "param([string]$Push, [switch]$NoHistory)\n"
                    + "[System.IO.File]::AppendAllText((Join-Path $PSScriptRoot '..\\..\\calls.txt'), \"scan Push='$Push' NoHistory=$NoHistory`n\")\n"
                    + "Write-Output 'the scan says its lines'\n"
                    + "Write-Output '" + one.ScanSays.Replace("'", "''") + "'\n"
                    + "exit " + one.Scan + "\n");

                string scratch = one.ScratchInside ? Path.Combine(_repository.Folder, "trees") : Trees;
                (int exitCode, string output) = DevToolsTests.Python(
                    _scratch.Path, RepositoryTree.FullPath(_repository.Folder, Script), one.StartedWith.Concat(new[] { scratch }).ToArray());
                _ended.Add(one.Name, new Ended(exitCode, output, File.Exists(calls) ? File.ReadAllLines(calls) : new string[0]));
            }
        }

        [Fact]
        public void The_three_checks_are_started_in_their_order_over_the_commits_that_the_push_sends()
        {
            Ended run = _runs["all pass"];

            Assert.True(run.ExitCode == 0, run.Output);
            Assert.Equal(
                new[]
                {
                    "each " + _runs.Trees + " " + _runs.Commits[0] + " " + _runs.Commits[1],
                    "compare -Commits '" + _runs.Commits[0] + " " + _runs.Commits[1] + "' -Round 0",
                    "scan Push='' NoHistory=False",
                },
                run.Calls);
        }

        [Fact]
        public void What_each_check_says_stands_under_its_heading_and_a_closing_list_names_how_each_ended()
        {
            Ended run = _runs["all pass"];

            Assert.Equal(
                new[]
                {
                    "=== 1 of 3. Every commit built and tested by itself: 2 commits that main at origin does not have",
                    "the first check says its lines",
                    "2 commits passed, in 9 s",
                    "=== 2 of 3. The comparison of the same commits with each other",
                    "the comparison says its lines",
                    "=== 3 of 3. The search for private things",
                    "the scan says its lines",
                    "Result: nothing open.",
                    "=== The three checks before a push, for 2 commits that main at origin does not have",
                    "1. Each commit by itself: passed. 2 commits passed, in 9 s",
                    "2. The comparison: it ran. It has no pass or fail: read what stands under its heading.",
                    "3. The privacy scan: nothing open. Result: nothing open.",
                    "Result: every commit passed by itself, and the scan left nothing open. Read the comparison. Nothing was pushed.",
                },
                run.Lines);
        }

        [Fact]
        public void A_commit_that_does_not_pass_is_named_and_the_two_other_checks_still_run()
        {
            Ended run = _runs["a commit fails"];

            Assert.Equal(1, run.ExitCode);
            Assert.Contains("1. Each commit by itself: NOT PASSED. 1 of 2 commits did not pass, in 9 s", run.Lines);
            Assert.Equal("Result: not ready for a push: a commit did not pass by itself. Nothing was pushed.", run.Lines.Last());
            Assert.Equal(3, run.Calls.Length);
            Assert.Equal("each --at-once 1 " + _runs.Trees + " " + _runs.Commits[0] + " " + _runs.Commits[1], run.Calls[0]);
            Assert.Contains("=== The three checks before a push, for 2 commits that main at that address does not have", run.Lines);
        }

        [Fact]
        public void A_finding_of_the_scan_is_said_in_the_scans_own_words_and_the_script_does_not_end_with_0()
        {
            Ended run = _runs["the scan has findings"];

            Assert.Equal(1, run.ExitCode);
            Assert.Contains("3. The privacy scan: FINDINGS to decide on. Result: 0 secrets, 1 of this machine's names, 0 personal findings, 1 thing worth a look.", run.Lines);
            Assert.Contains("   A finding is told to the owner before anything is done about it.", run.Lines);
            Assert.Equal("Result: not ready for a push: the scan has findings. Nothing was pushed.", run.Lines.Last());
        }

        [Fact]
        public void With_a_round_named_the_comparison_takes_all_commits_of_that_round()
        {
            Ended run = _runs["the scan has findings"];

            Assert.Contains("=== 2 of 3. The comparison of all commits of round 7 with each other", run.Lines);
            Assert.Equal("compare -Commits '' -Round 7", run.Calls[1]);
        }

        [Fact]
        public void A_comparison_that_stops_and_a_scan_that_could_not_examine_everything_are_each_named()
        {
            Ended run = _runs["the comparison stops and the scan could not examine everything"];

            Assert.Equal(1, run.ExitCode);
            Assert.Contains("1. Each commit by itself: passed. 2 commits passed, in 9 s", run.Lines);
            Assert.Contains("2. The comparison: IT DID NOT RUN to its end. It ended with 3.", run.Lines);
            Assert.Contains("3. The privacy scan: SOMETHING COULD NOT BE EXAMINED. It ended with 2. Result: 0 secrets, 2 places that could not be read.", run.Lines);
            Assert.Equal(
                "Result: not ready for a push: the comparison did not run; the scan could not examine everything. Nothing was pushed.", run.Lines.Last());
        }

        /// <summary>
        /// The scan's last line begins "Result:". Where it has none, nothing was examined, also
        /// where the scan ended with 0: a start that only looks clean is the worst one.
        /// </summary>
        [Fact]
        public void A_scan_that_ends_without_its_result_examined_nothing_whatever_it_ended_with()
        {
            Ended run = _runs["one commit, and the scan stops before its result"];

            Assert.Equal(1, run.ExitCode);
            Assert.Contains("3. The privacy scan: IT STOPPED before its result, so nothing was examined. It ended with 0.", run.Lines);
            Assert.Equal("Result: not ready for a push: the scan examined nothing. Nothing was pushed.", run.Lines.Last());
        }

        [Fact]
        public void Where_the_remote_has_every_commit_no_check_is_started()
        {
            Ended run = _runs["nothing to push"];

            Assert.True(run.ExitCode == 0, run.Output);
            Assert.Equal(new[] { "Nothing to check before a push: it sends no commit that main at origin does not have." }, run.Lines);
            Assert.Empty(run.Calls);
        }

        [Fact]
        public void Where_git_would_not_push_no_check_is_started()
        {
            Ended run = _runs["git would not push"];

            Assert.NotEqual(0, run.ExitCode);
            Assert.StartsWith("Refused: git would not make this push. ", run.Output);
            Assert.Empty(run.Calls);
        }

        /// <summary>
        /// The three checks run before a push, and the scan of what it sends at the push itself. Git
        /// says nothing where it finds no hook, so the script looks for it before any check.
        /// </summary>
        [Theory]
        [InlineData("git looks for the hook elsewhere", "git config --local --unset core.hooksPath")]
        [InlineData("an older starter", "cp tools/hooks/starter .git/hooks/pre-push")]
        [InlineData("no starter", "cp tools/hooks/starter .git/hooks/pre-push")]
        [InlineData("no starter, and none to copy", "on a commit that has the file")]
        public void Where_the_push_would_run_no_scan_of_today_no_check_is_started(string name, string mend)
        {
            Ended run = _runs[name];

            Assert.NotEqual(0, run.ExitCode);
            Assert.StartsWith("Refused: ", run.Output);
            Assert.Contains(mend, run.Output);
            Assert.Empty(run.Calls);
        }

        [Fact]
        public void One_commit_alone_is_checked_and_said_as_one()
        {
            Ended run = _runs["one commit, and the scan stops before its result"];

            Assert.Equal("compare -Commits '" + _runs.Commits[0] + "' -Round 0", run.Calls[1]);
            Assert.Contains("=== The three checks before a push, for 1 commit that main at origin does not have", run.Lines);
        }

        [Fact]
        public void A_scratch_folder_inside_the_repository_is_refused_before_any_check()
        {
            Ended run = _runs["the scratch folder lies in the repository"];

            Assert.NotEqual(0, run.ExitCode);
            Assert.Contains("Refused: the scratch folder lies inside the repository.", run.Output);
            Assert.Empty(run.Calls);
        }

        /// <summary>A switch with a slip in it stops the script, and does not become the name of the scratch folder.</summary>
        [Theory]
        [InlineData("a switch with a slip", "--at-onse")]
        [InlineData("a round of zero", "--round")]
        [InlineData("a number in letters", "--at-once")]
        public void A_switch_that_the_script_does_not_understand_stops_it_before_any_check(string name, string named)
        {
            Ended run = _runs[name];

            Assert.NotEqual(0, run.ExitCode);
            Assert.Contains("error: ", run.Output);
            Assert.Contains(named, run.Output);
            Assert.Empty(run.Calls);
        }

        [Fact]
        public void No_start_of_the_script_pushes_anything()
        {
            Assert.Equal(_runs.RemoteHad, _runs.RemoteHas);
        }
    }
}
