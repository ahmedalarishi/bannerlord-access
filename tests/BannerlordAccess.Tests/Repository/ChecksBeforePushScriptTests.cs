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
    /// run here from a copy in a small repository with a remote, beside stand-ins for the three
    /// tools that it starts. A stand-in writes down that it was started and with what, says a
    /// line or two, and ends as its case tells it to. No test starts the script where it lies:
    /// there it would build and search the real repository.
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
        /// part. One repository serves them all, one after another. The case without a commit to
        /// push comes first, and the two commits that the remote does not have come after it.
        /// </summary>
        public sealed class Runs : IDisposable
        {
            private const string Findings = "Result: 0 secrets, 1 of this machine's names, 0 personal findings, 1 thing worth a look.";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private static readonly Case[] WithCommits =
            {
                new Case("all pass"),
                new Case("a commit fails", "--at-once", "1") { Each = 1 },
                new Case("the scan has findings", "--round", "7") { Scan = 1, ScanSays = Findings },
                new Case("the comparison stops and the scan could not examine everything") { Compare = 3, Scan = 2, ScanSays = "Result: 0 secrets, 2 places that could not be read." },
                new Case("the scan stops before its result") { ScanSays = "The scan's own program was not found." },
                new Case("the scratch folder lies in the repository") { ScratchInside = true },
                new Case("a switch with a slip", "--at-onse", "2"),
                new Case("a round of zero", "--round", "0"),
                new Case("a number in letters", "--at-once", "two"),
            };

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("checks-before-push");
            private readonly Dictionary<string, Ended> _ended = new Dictionary<string, Ended>(StringComparer.Ordinal);
            private readonly SmallRepository _repository;
            private readonly GitRepository _remote;

            public Runs()
            {
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                _repository.Write(Script, File.ReadAllText(RepositoryTree.FullPath(Root, Script)));
                _repository.Commit("Round 6: what the remote has", ("notes.txt", "one\n"));
                string remote = Path.Combine(_scratch.Path, "remote.git");
                _repository.Git.Run("init", "-q", "--bare", "-b", "main", remote);
                _repository.Git.Run("remote", "add", "origin", remote);
                _repository.Git.Run("push", "-q", "origin", "main");
                _remote = new GitRepository(remote);
                RemoteHad = _remote.Run("rev-parse", "main").Trim();

                Run(new Case("nothing to push"));
                Commits = new[]
                {
                    _repository.Commit("Round 7: a change", ("notes.txt", "one\ntwo\n")),
                    _repository.Commit("Round 7: one more", ("notes.txt", "one\ntwo\nthree\n")),
                };
                foreach (Case one in WithCommits)
                {
                    Run(one);
                }
            }

            /// <summary>
            /// How the script ends in a repository that knows no remote at all. No stand-in lies beside
            /// it there: a check that started would say that it found none.
            /// </summary>
            internal Ended WithoutARemote()
            {
                var alone = new SmallRepository(Path.Combine(_scratch.Path, "alone"));
                alone.Commit("Round 7: a commit", (Script, File.ReadAllText(RepositoryTree.FullPath(Root, Script))));
                (int exitCode, string output) = DevToolsTests.Python(_scratch.Path, RepositoryTree.FullPath(alone.Folder, Script), Trees);
                return new Ended(exitCode, output, new string[0]);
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
                    + "param([string]$Range, [int]$Round = 0)\n"
                    + "[System.IO.File]::AppendAllText((Join-Path $PSScriptRoot '..\\..\\calls.txt'), \"compare -Range '$Range' -Round $Round`n\")\n"
                    + "Write-Output 'the comparison says its lines'\n"
                    + "exit " + one.Compare + "\n");
                _repository.Write(
                    "tools/privacy-scan.ps1",
                    "[CmdletBinding(PositionalBinding = $false)]\n"
                    + "param([switch]$Unpushed, [switch]$NoHistory, [string]$FailOn = 'personal')\n"
                    + "[System.IO.File]::AppendAllText((Join-Path $PSScriptRoot '..\\..\\calls.txt'), \"scan Unpushed=$Unpushed NoHistory=$NoHistory FailOn=$FailOn`n\")\n"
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
        public void The_three_checks_are_started_in_their_order_over_the_commits_that_no_remote_has()
        {
            Ended run = _runs["all pass"];

            Assert.True(run.ExitCode == 0, run.Output);
            Assert.Equal(
                new[]
                {
                    "each " + _runs.Trees + " " + _runs.Commits[0] + " " + _runs.Commits[1],
                    "compare -Range '" + _runs.Commits[0] + "^..HEAD' -Round 0",
                    "scan Unpushed=False NoHistory=False FailOn=personal",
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
                    "=== 1 of 3. Each of the 2 commits that no remote has, built and tested by itself",
                    "the first check says its lines",
                    "2 commits passed, in 9 s",
                    "=== 2 of 3. The comparison of the same commits with each other",
                    "the comparison says its lines",
                    "=== 3 of 3. The search for private things",
                    "the scan says its lines",
                    "Result: nothing open.",
                    "=== The three checks before a push, for 2 commits that no remote has",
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
            Assert.Equal("compare -Range '' -Round 7", run.Calls[1]);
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
            Ended run = _runs["the scan stops before its result"];

            Assert.Equal(1, run.ExitCode);
            Assert.Contains("3. The privacy scan: IT STOPPED before its result, so nothing was examined. It ended with 0.", run.Lines);
            Assert.Equal("Result: not ready for a push: the scan examined nothing. Nothing was pushed.", run.Lines.Last());
        }

        [Fact]
        public void Where_every_commit_is_on_a_remote_no_check_is_started()
        {
            Ended run = _runs["nothing to push"];

            Assert.True(run.ExitCode == 0, run.Output);
            Assert.Equal(new[] { "Every commit here is on a remote already: there is nothing to check before a push." }, run.Lines);
            Assert.Empty(run.Calls);
        }

        /// <summary>
        /// The commits to check are those that no remote has. Where no remote is known, that is the
        /// whole history, and a first check over it would run for days.
        /// </summary>
        [Fact]
        public void A_repository_that_knows_no_remote_is_refused()
        {
            Ended run = _runs.WithoutARemote();

            Assert.NotEqual(0, run.ExitCode);
            Assert.Contains("Refused: no branch of a remote is known here", run.Output);
            Assert.DoesNotContain("===", run.Output);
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
