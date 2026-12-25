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
    /// run here from a copy in a small repository with two remotes, beside stand-ins for the three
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
        /// push comes first. After it come two commits that the branch "main" of both remotes does
        /// not have, and that a side branch of the first remote has already.
        /// </summary>
        public sealed class Runs : IDisposable
        {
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
                _repository.Commit("Round 6: what the remotes have", ("notes.txt", "one\n"));
                _remote = Remote("first.git");
                _repository.Git.Run("remote", "add", "origin", _remote.Root);
                _repository.Git.Run("push", "-q", "-u", "origin", "main");
                RemoteHad = _remote.Run("rev-parse", "main").Trim();

                // A remote can be fetched from one address and pushed to at another.
                string second = Remote("second.git").Root;
                _repository.Git.Run("remote", "add", "second", Path.Combine(_scratch.Path, "nowhere.git"));
                _repository.Git.Run("remote", "set-url", "--push", "second", second);
                _repository.Git.Run("push", "-q", "second", "main");
                var elsewhere = new SmallRepository(Path.Combine(_scratch.Path, "elsewhere"));
                elsewhere.Commit("Round 7: somebody else's", ("notes.txt", "another one\n"));
                elsewhere.Git.Run("push", "-q", second, "main:ahead");

                Run(new Case("nothing to push"));
                Commits = new[]
                {
                    _repository.Commit("Round 7: a change", ("notes.txt", "one\ntwo\n")),
                    _repository.Commit("Round 7: one more", ("notes.txt", "one\ntwo\nthree\n")),
                };
                _repository.Git.Run("push", "-q", "origin", "main:side");
                _repository.Git.Run("push", "-q", second, "main:refs/pull/1/head"); // as GitHub keeps what a pull request brings

                // What git would start for a remote behind a secure shell: it says whether git may ask back.
                _repository.Git.Run("config", "ssh.variant", "simple");
                _repository.Git.Run("config", "core.sshCommand", "echo git may ask: $GIT_TERMINAL_PROMPT >&2; false");

                foreach (Case one in WithCommits(Remote("empty.git").Root))
                {
                    Run(one);
                }
            }

            private IEnumerable<Case> WithCommits(string emptyRemote)
            {
                yield return new Case("all pass");
                yield return new Case("a commit fails", "--at-once", "1", "--to", "second", "topic") { Each = 1 };
                yield return new Case("the scan has findings", "--round", "7") { Scan = 1, ScanSays = Findings };
                yield return new Case("the comparison stops and the scan could not examine everything") { Compare = 3, Scan = 2, ScanSays = "Result: 0 secrets, 2 places that could not be read." };
                yield return new Case("the scan stops before its result") { ScanSays = "The scan's own program was not found." };
                yield return new Case("another remote", "--to", "second", "main");
                yield return new Case("a new branch", "--to", "origin", "topic");
                yield return new Case("a remote by its address", "--to", _remote.Root, "side");
                yield return new Case("the remote is ahead", "--to", "second", "ahead");
                yield return new Case("an empty remote", "--to", emptyRemote, "main");
                yield return new Case("the remote does not answer", "--to", "ssh://server/project.git", "main");
                yield return new Case("the scratch folder lies in the repository") { ScratchInside = true };
                yield return new Case("a switch with a slip", "--at-onse", "2");
                yield return new Case("a round of zero", "--round", "0");
                yield return new Case("a number in letters", "--at-once", "two");
            }

            private GitRepository Remote(string name)
            {
                string folder = Path.Combine(_scratch.Path, name);
                _repository.Git.Run("init", "-q", "--bare", "-b", "main", folder);
                return new GitRepository(folder);
            }

            /// <summary>
            /// How the script ends in a repository of its own, after something was done to it. No
            /// stand-in lies beside it there: a check that started would say that it found none.
            /// </summary>
            internal Ended Elsewhere(string name, Action<SmallRepository> done, params string[] startedWith)
            {
                var alone = new SmallRepository(Path.Combine(_scratch.Path, name));
                alone.Write(Script, File.ReadAllText(RepositoryTree.FullPath(Root, Script)));
                done(alone);
                (int exitCode, string output) = DevToolsTests.Python(
                    _scratch.Path, RepositoryTree.FullPath(alone.Folder, Script), startedWith.Concat(new[] { Trees }).ToArray());
                return new Ended(exitCode, output, new string[0]);
            }

            /// <summary>The address of the first remote.</summary>
            public string Address => _remote.Root;

            /// <summary>The short names of the two commits that "main" at both remotes does not have, the older first.</summary>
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

        /// <summary>
        /// The commits to check are those that the branch lacks to which the push goes: the one that
        /// the branch here follows, or the one that is named. A side branch of the first remote has
        /// them already.
        /// </summary>
        [Theory]
        [InlineData("all pass")]
        [InlineData("another remote")]
        public void The_three_checks_are_started_in_their_order_over_the_commits_that_the_branch_lacks(string name)
        {
            Ended run = _runs[name];

            Assert.True(run.ExitCode == 0, run.Output);
            Assert.Equal(
                new[]
                {
                    "each " + _runs.Trees + " " + _runs.Commits[0] + " " + _runs.Commits[1],
                    "compare -Range '" + _runs.Commits[0] + "^..HEAD' -Round 0",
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
                    "=== 1 of 3. Each of the 2 commits that main at origin does not have, built and tested by itself",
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
            Assert.Contains("=== The three checks before a push, for 2 commits that second does not have", run.Lines);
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

        /// <summary>
        /// Then there is nothing to push either. A branch that is new at the remote lacks only what
        /// no branch and no tag there has: here a side branch has it all. The case with the commit that
        /// fails is the other half. There only a pull request's own name has the commits, and it does
        /// not count.
        /// </summary>
        [Theory]
        [InlineData("nothing to push", "main at origin")]
        [InlineData("a new branch", "origin")]
        [InlineData("a remote by its address", "side at that address")]
        public void Where_the_remote_has_every_commit_no_check_is_started(string name, string who)
        {
            Ended run = _runs[name];

            Assert.True(run.ExitCode == 0, run.Output);
            Assert.Equal(new[] { "Nothing to check before a push: " + who + " has every commit here already." }, run.Lines);
            Assert.Empty(run.Calls);
        }

        /// <summary>
        /// Where nobody knows what the remote lacks, no check starts. Every commit of the history is
        /// no answer either: a first check over it would run for days. And git never waits for an
        /// answer to a question of its own, which nobody may see.
        /// </summary>
        [Theory]
        [InlineData("the remote is ahead", "Refused: ahead at second has a commit that is not here, so git would refuse the push. Fetch it first.")]
        [InlineData("an empty remote", "Refused: that address has nothing that is known here, so every commit of the history would count as one to check.")]
        [InlineData("the remote does not answer", "Refused: that address did not say what it has. git may ask: 0 fatal: ")]
        public void A_remote_that_does_not_tell_what_it_lacks_is_refused(string name, string said)
        {
            Ended run = _runs[name];

            Assert.NotEqual(0, run.ExitCode);
            Assert.StartsWith(said, run.Output);
            Assert.Empty(run.Calls);
        }

        [Fact]
        public void Where_the_push_goes_has_to_be_known()
        {
            var states = new Dictionary<string, Action<SmallRepository>>
            {
                ["follows nothing"] = alone => alone.Commit("Round 7: a commit"),
                ["follows a branch of its own folder"] = alone =>
                {
                    alone.Commit("Round 7: a commit");
                    alone.Git.Run("branch", "other");
                    alone.Git.Run("branch", "--set-upstream-to=other", "main");
                },
                ["has no branch checked out"] = alone =>
                {
                    alone.Commit("Round 7: a commit");
                    alone.Git.Run("checkout", "-q", "--detach");
                },
            };
            foreach (KeyValuePair<string, Action<SmallRepository>> state in states)
            {
                Ended run = _runs.Elsewhere(state.Key, state.Value);

                Assert.NotEqual(0, run.ExitCode);
                Assert.StartsWith("Refused: no branch of a remote is followed here, so where the push goes is not known.", run.Output);
                Assert.Contains("--to origin main", run.Output);
            }
        }

        /// <summary>A folder that has what the remote has, and no commit checked out.</summary>
        [Fact]
        public void Where_git_cannot_name_the_commits_its_own_words_are_said()
        {
            Ended run = _runs.Elsewhere("nothing checked out", alone => alone.Git.Run("fetch", "-q", _runs.Address, "main"), "--to", _runs.Address, "main");

            Assert.NotEqual(0, run.ExitCode);
            Assert.StartsWith("Refused: git did not name the commits that main at that address does not have. fatal: ", run.Output);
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
