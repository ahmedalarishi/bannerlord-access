using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The script that runs the three checks before a push, tools/dev/checks-before-push.py. Twice
    /// it is started as a person starts it, from a copy in a small repository, beside stand-ins for
    /// the three tools that it starts: once every check passes, and once none does. A stand-in
    /// writes down that it was started and with what, says a line or two, and ends as it is told
    /// to. All that hangs on no start of a program runs in one Python process: there the script is
    /// handed the commits, and how each check ended. No test starts the script where it lies: there
    /// it would build and search the real repository. Which commits a push sends is held by
    /// CommitsOfAPushTests.
    /// </summary>
    public sealed class ChecksBeforePushScriptTests : IClassFixture<ChecksBeforePushScriptTests.Runs>
    {
        private const string Script = "tools/dev/checks-before-push.py";

        private readonly Runs _runs;

        public ChecksBeforePushScriptTests(Runs runs)
        {
            _runs = runs;
        }

        /// <summary>How one run ended: its exit code, the lines it wrote, and the checks that were started, in their order.</summary>
        internal sealed class Ended
        {
            public Ended(int exitCode, IEnumerable<string> lines, IEnumerable<string> calls)
            {
                ExitCode = exitCode;
                Lines = lines.ToArray();
                Calls = calls.ToArray();
            }

            public int ExitCode { get; }

            public string[] Lines { get; }

            public string[] Calls { get; }
        }

        /// <summary>Every run, made once for the whole class. The remote lacks two commits.</summary>
        public sealed class Runs : IDisposable
        {
            private const string Starter = "tools/hooks/starter";
            private const string HookInForce = ".git/hooks/pre-push";

            /// <summary>What the first check says before a sign that no console's own code page has.</summary>
            internal const string BeforeTheSign = "a sign for a console: ";

            /// <summary>In the starter's place. The script compares it and never runs it: its own push only pretends.</summary>
            private const string StarterText = "#!/bin/sh\necho the hook ran >&2\nexit 1\n";

            /// <summary>
            /// Runs the script once for each line: the case's name, the script's path, the commits
            /// that the push sends, how the three checks end, what each says last, or all three of
            /// them, and the words behind the script's name. What comes back for a case begins with
            /// its name and its end. A call goes by the tool's file and the words behind it. No case
            /// changes its repository, so git is asked there once for what several want to know.
            /// </summary>
            private const string Driver =
                "import contextlib, functools, importlib.util, io, os, sys\n"
                + "@functools.lru_cache(None)\n"
                + "def loaded(script):\n"
                + "    spec = importlib.util.spec_from_file_location('checks', script)\n"
                + "    checks = importlib.util.module_from_spec(spec)\n"
                + "    spec.loader.exec_module(checks)\n"
                + "    checks.git = functools.lru_cache(None)(checks.git)\n"
                + "    return checks\n"
                + "def run(name, script, commits, ends, says, *words):\n"
                + "    checks = loaded(script)\n"
                + "    calls, ends, says = [], [int(end) for end in ends.split()], says.split('|')\n"
                + "    def shown(heading, command):\n"
                + "        tool = next(at for at, word in enumerate(command) if word.endswith(('.py', '.ps1')))\n"
                + "        calls.append('call ' + ' '.join([os.path.basename(command[tool])] + command[tool + 1:]))\n"
                + "        return ends[len(calls) - 1], [says[min(len(calls), len(says)) - 1]]\n"
                + "    checks.shown, checks.lacking = shown, lambda to: (commits.split(), 'main at origin')\n"
                + "    sys.argv, said = [script, *words], io.TextIOWrapper(io.BytesIO(), encoding='utf-8')\n"
                + "    with contextlib.redirect_stdout(said), contextlib.redirect_stderr(said):\n"
                + "        try:\n"
                + "            ended = checks.main()\n"
                + "        except SystemExit as refused:\n"
                + "            ended = refused.code if isinstance(refused.code, int) else print(refused) or 1\n"
                + "    said.seek(0)\n"
                + "    return ['case %d %s' % (ended, name)] + calls + ['said ' + line for line in said.read().splitlines()]\n"
                + "sys.stdout.reconfigure(errors='backslashreplace')\n"
                + "with io.open(sys.argv[1], encoding='utf-8') as cases:\n"
                + "    for line in cases.read().splitlines():\n"
                + "        print('\\n'.join(run(*line.split('\\t'))))\n";

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("checks-before-push");
            private readonly Dictionary<string, Ended> _ended = new Dictionary<string, Ended>(StringComparer.Ordinal);
            private readonly SmallRepository _repository;
            private readonly string _remote;

            public Runs()
            {
                _repository = WithTheScript("repository", StarterText, StarterText);
                string before = _repository.Commit("Round 70: what the remotes have\n\nRound 7: in no first line.", ("notes.txt", "one\n"));
                _remote = SmallRepository.Remote(Path.Combine(_scratch.Path, "remote.git"));
                _repository.Bring(_remote, "origin", ("refs/heads/main", _repository.Id("HEAD")!));
                _repository.Set(
                    "[remote \"origin\"]\n\turl = " + _remote.Replace('\\', '/') + "\n\tfetch = +refs/heads/*:refs/remotes/origin/*\n"
                    + "[branch \"main\"]\n\tremote = origin\n\tmerge = refs/heads/main\n");
                RemoteHad = RemoteHas;
                Commits = new[]
                {
                    _repository.Commit("Round 7: a change", ("notes.txt", "one\ntwo\n")),
                    _repository.Commit("Round 7: one more", ("notes.txt", "one\ntwo\nthree\n")),
                };

                Start("every check passes", 0, 0, 0, "2 commits passed, in 9 s", "Result: nothing open.");
                Start(
                    "no check passes", 1, 3, 1, "1 of 2 commits did not pass, in 9 s", "Result: 0 secrets, 1 of this machine's names, 0 personal findings, 1 thing worth a look.",
                    "--at-once", "1", "--round", "7", "--to", _remote, "HEAD:main");

                // The scan before the push itself: git would run none, or an older one.
                SmallRepository elsewhere = WithTheScript("elsewhere", StarterText, StarterText);
                elsewhere.Set("[core]\n\thooksPath = tools/hooks\n");
                SmallRepository older = WithTheScript("older", StarterText, StarterText + "# older\n");
                SmallRepository fresh = WithTheScript("fresh", StarterText, null);
                SmallRepository without = WithTheScript("without", null, null);

                RunInOneProcess(
                    Case("nothing to push", _repository, string.Empty, "0 0 0", string.Empty, Trees),
                    Case("one commit, and the scan stops before its result", _repository, "1234567", "0 0 0", "The scan's own program was not found.", Trees),
                    Case("the scan could not examine everything", _repository, "1234567 89abcde", "0 0 2", "Result: 0 secrets, 2 places that could not be read.", Trees),
                    Case("git looks for the hook elsewhere", elsewhere, "1234567", "0 0 0", string.Empty, Trees),
                    Case("an older starter", older, "1234567", "0 0 0", string.Empty, Trees),
                    Case("no starter", fresh, "1234567", "0 0 0", string.Empty, Trees),
                    Case("no starter, and none to copy", without, "1234567", "0 0 0", string.Empty, Trees),
                    Case("the scratch folder lies in the repository", _repository, "1234567", "0 0 0", string.Empty, Path.Combine(_repository.Folder, "trees")),
                    Case("a switch with a slip", _repository, "1234567", "0 0 0", string.Empty, "--at-onse", "2", Trees),
                    Case("a round of zero", _repository, "1234567", "0 0 0", string.Empty, "--round", "0", Trees),
                    Case("no commit is of the round", _repository, string.Join(" ", Commits), "0 0 0", "Result: nothing open.", "--round", "71", Trees),
                    Case("one commit is of another round", _repository, before + " " + Commits[1], "0 0 0", "Result: nothing open.", "--round", "7", Trees),
                    Case(
                        "the comparison finds no commit", _repository, string.Join(" ", Commits), "0 0 0",
                        "2 commits passed, in 9 s|No commits to compare (the commits of round 7).|Result: nothing open.", "--round", "7", Trees),
                    Case("a number in letters", _repository, "1234567", "0 0 0", string.Empty, "--at-once", "two", Trees));
            }

            /// <summary>The short names of the two commits that the remote does not have, the older first.</summary>
            public string[] Commits { get; }

            /// <summary>The folder that the script is handed for its clones.</summary>
            public string Trees => Path.Combine(_scratch.Path, "trees");

            /// <summary>Where the remote's branch stood before the first start of the script, and where it stands now.</summary>
            public string RemoteHad { get; }

            public string RemoteHas => File.ReadAllText(Path.Combine(_remote, "refs", "heads", "main"));

            internal Ended this[string name] => _ended[name];

            public void Dispose()
            {
                _scratch.Dispose();
            }

            /// <summary>A repository with a copy of the script, and with a starter in the main folder and one in the git folder, where it has them.</summary>
            private SmallRepository WithTheScript(string name, string? starter, string? inForce)
            {
                var repository = new SmallRepository(Path.Combine(_scratch.Path, name));
                repository.Write(Script, File.ReadAllText(RepositoryTree.FullPath(RepositoryTree.Root, Script)));
                if (starter != null)
                {
                    repository.Write(Starter, starter);
                }

                if (inForce != null)
                {
                    repository.Write(HookInForce, inForce);
                }

                return repository;
            }

            /// <summary>
            /// Writes the three stand-ins, starts the copy of the script, and keeps how it ended. A
            /// stand-in finds the list of calls from where it lies itself: a script for Windows
            /// PowerShell holds no letter outside ASCII, and the scratch folder's name has many.
            /// </summary>
            private void Start(string name, int each, int compare, int scan, string eachSays, string scanSays, params string[] with)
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
                    + "print('" + BeforeTheSign + "\\u2603')\n"
                    + "print('" + eachSays + "')\n"
                    + "sys.exit(" + each + ")\n");
                _repository.Write(
                    "tools/compare-commits.ps1",
                    "[CmdletBinding(PositionalBinding = $false)]\n"
                    + "param([string]$Commits, [int]$Round = 0)\n"
                    + "[System.IO.File]::AppendAllText((Join-Path $PSScriptRoot '..\\..\\calls.txt'), \"compare -Commits '$Commits' -Round $Round`n\")\n"
                    + "Write-Output 'the comparison says its lines'\n"
                    + "exit " + compare + "\n");
                _repository.Write(
                    "tools/privacy-scan.ps1",
                    "[CmdletBinding(PositionalBinding = $false)]\n"
                    + "param([switch]$NoHistory)\n"
                    + "[System.IO.File]::AppendAllText((Join-Path $PSScriptRoot '..\\..\\calls.txt'), \"scan NoHistory=$NoHistory`n\")\n"
                    + "Write-Output 'the scan says its lines'\n"
                    + "Write-Output '" + scanSays.Replace("'", "''") + "'\n"
                    + "exit " + scan + "\n");

                (int exitCode, string output) = DevToolsTests.Python(
                    _scratch.Path, RepositoryTree.FullPath(_repository.Folder, Script), with.Concat(new[] { Trees }).ToArray());
                _ended.Add(name, new Ended(exitCode, Lines(output), File.Exists(calls) ? File.ReadAllLines(calls) : new string[0]));
            }

            private static string[] Lines(string output) => output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            private static string Case(string name, SmallRepository repository, string commits, string ends, string says, params string[] with) =>
                string.Join("\t", new[] { name, RepositoryTree.FullPath(repository.Folder, Script), commits, ends, says }.Concat(with));

            private void RunInOneProcess(params string[] cases)
            {
                string driver = _scratch.File("driver.py");
                File.WriteAllText(driver, Driver);
                File.WriteAllLines(_scratch.File("cases.txt"), cases);
                (int exitCode, string output) = DevToolsTests.Python(_scratch.Path, driver, _scratch.File("cases.txt"));
                Assert.True(exitCode == 0, output);

                // A line's first word says what it is.
                string[] lines = Lines(output);
                string[] Of(string word, IEnumerable<string> among) =>
                    among.Where(line => line.StartsWith(word + " ", StringComparison.Ordinal)).Select(line => line.Substring(word.Length + 1)).ToArray();
                for (int start = 0; start < lines.Length;)
                {
                    string[] one = lines.Skip(start).TakeWhile((line, at) => at == 0 || !line.StartsWith("case ", StringComparison.Ordinal)).ToArray();
                    string[] head = Of("case", one).Single().Split(new[] { ' ' }, 2);
                    _ended.Add(head[1], new Ended(int.Parse(head[0], System.Globalization.CultureInfo.InvariantCulture), Of("said", one), Of("call", one)));
                    start += one.Length;
                }
            }
        }

        [Fact]
        public void The_three_checks_are_started_in_their_order_over_the_commits_that_the_push_sends()
        {
            Ended run = _runs["every check passes"];

            Assert.True(run.ExitCode == 0, string.Join("\n", run.Lines));
            Assert.Equal(
                new[]
                {
                    "each " + _runs.Trees + " " + _runs.Commits[0] + " " + _runs.Commits[1],
                    "compare -Commits '" + _runs.Commits[0] + " " + _runs.Commits[1] + "' -Round 0",
                    "scan NoHistory=False",
                },
                run.Calls);
        }

        /// <summary>Such a sign is written by its number, or as it is where the console can show it. Without that the script would stop at it.</summary>
        [Fact]
        public void A_sign_that_the_console_does_not_have_stops_nothing()
        {
            Assert.All(new[] { _runs["every check passes"], _runs["no check passes"] }, run =>
            {
                Assert.Single(run.Lines, line => line.StartsWith(Runs.BeforeTheSign, StringComparison.Ordinal));
                Assert.StartsWith("Result: ", run.Lines.Last());
            });
        }

        [Fact]
        public void What_each_check_says_stands_under_its_heading_and_a_closing_list_names_how_each_ended()
        {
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
                _runs["every check passes"].Lines.Where(line => !line.StartsWith(Runs.BeforeTheSign, StringComparison.Ordinal)));
        }

        /// <summary>Every check runs, also after one that did not pass, and each is named with its own last words.</summary>
        [Fact]
        public void Where_no_check_passes_each_is_named_and_the_script_does_not_end_with_0()
        {
            Ended run = _runs["no check passes"];

            Assert.Equal(1, run.ExitCode);
            Assert.Equal(3, run.Calls.Length);
            Assert.Equal(
                new[]
                {
                    "=== The three checks before a push, for 2 commits that main at that address does not have",
                    "1. Each commit by itself: NOT PASSED. 1 of 2 commits did not pass, in 9 s",
                    "2. The comparison: IT DID NOT RUN to its end. It ended with 3.",
                    "3. The privacy scan: FINDINGS to decide on. Result: 0 secrets, 1 of this machine's names, 0 personal findings, 1 thing worth a look.",
                    "   A finding is told to the owner before anything is done about it.",
                    "Result: not ready for a push: a commit did not pass by itself; the comparison did not run; the scan has findings. Nothing was pushed.",
                },
                run.Lines.Skip(run.Lines.Length - 6));
        }

        [Fact]
        public void What_the_script_is_told_reaches_the_check_that_it_is_meant_for()
        {
            Ended run = _runs["no check passes"];

            Assert.Equal("each --at-once 1 " + _runs.Trees + " " + _runs.Commits[0] + " " + _runs.Commits[1], run.Calls[0]);
            Assert.Equal("compare -Commits '' -Round 7", run.Calls[1]);
            Assert.Contains("=== 2 of 3. The comparison of all commits of round 7 with each other", run.Lines);
        }

        /// <summary>The comparison of a round leaves out a commit of another one. What it did not look at is said, for nobody else looks at it.</summary>
        [Fact]
        public void A_commit_that_the_comparison_leaves_out_is_counted()
        {
            Ended run = _runs["one commit is of another round"];

            Assert.Equal(0, run.ExitCode);
            int at = Array.IndexOf(run.Lines, "2. The comparison: it ran. It has no pass or fail: read what stands under its heading.");
            Assert.Equal("   Left out of it, as commits of another round: 1 of 2.", run.Lines[at + 1]);
            Assert.DoesNotContain(_runs["no check passes"].Lines, line => line.StartsWith("   Left out", StringComparison.Ordinal));
        }

        /// <summary>
        /// It looks for the round's commits among those that lead to the one that is checked out. A push of
        /// another branch can send some that are not there.
        /// </summary>
        [Fact]
        public void A_comparison_that_compared_nothing_counts_against_the_push()
        {
            Ended run = _runs["the comparison finds no commit"];

            Assert.Equal(1, run.ExitCode);
            Assert.Equal(3, run.Calls.Length);
            Assert.Contains("2. The comparison: IT COMPARED NOTHING. No commits to compare (the commits of round 7).", run.Lines);
            Assert.Equal("Result: not ready for a push: the comparison compared nothing. Nothing was pushed.", run.Lines.Last());
        }

        [Fact]
        public void A_scan_that_could_not_examine_everything_is_said_so()
        {
            Ended run = _runs["the scan could not examine everything"];

            Assert.Equal(1, run.ExitCode);
            Assert.Contains("3. The privacy scan: SOMETHING COULD NOT BE EXAMINED. It ended with 2. Result: 0 secrets, 2 places that could not be read.", run.Lines);
            Assert.Equal("Result: not ready for a push: the scan could not examine everything. Nothing was pushed.", run.Lines.Last());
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
        public void One_commit_alone_is_checked_and_said_as_one()
        {
            Ended run = _runs["one commit, and the scan stops before its result"];

            Assert.Equal("compare-commits.ps1 -Commits 1234567", run.Calls[1]);
            Assert.Contains("=== The three checks before a push, for 1 commit that main at origin does not have", run.Lines);
        }

        [Fact]
        public void Where_the_remote_has_every_commit_no_check_is_started()
        {
            Ended run = _runs["nothing to push"];

            Assert.Equal(0, run.ExitCode);
            Assert.Equal(new[] { "Nothing to check before a push: it sends no commit that main at origin does not have." }, run.Lines);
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
            string said = Assert.Single(run.Lines);
            Assert.StartsWith("Refused: ", said);
            Assert.Contains(mend, said);
            Assert.Empty(run.Calls);
        }

        /// <summary>A switch with a slip in it stops the script, and does not become the name of the scratch folder.</summary>
        [Theory]
        [InlineData("the scratch folder lies in the repository", "Refused: the scratch folder lies inside the repository.")]
        [InlineData("a switch with a slip", "error: unrecognized arguments: --at-onse")]
        [InlineData("a round of zero", "error: argument --round: ")]
        [InlineData("no commit is of the round", "Refused: the comparison would leave out all that the push sends: no commit of it is of round 71.")]
        [InlineData("a number in letters", "error: argument --at-once: ")]
        public void What_the_script_cannot_do_as_it_is_told_stops_it_before_any_check(string name, string said)
        {
            Ended run = _runs[name];

            Assert.NotEqual(0, run.ExitCode);
            Assert.Contains(said, run.Lines.Last());
            Assert.Empty(run.Calls);
        }

        [Fact]
        public void No_start_of_the_script_pushes_anything()
        {
            Assert.Equal(_runs.RemoteHad, _runs.RemoteHas);
        }
    }
}
