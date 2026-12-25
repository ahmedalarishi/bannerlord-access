using System;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The script that breaks a rule on purpose, tools/dev/break-on-purpose.py, run the way a
    /// person runs it. Whether a test protects its rule is decided by this script, so it is held
    /// to its own lines: what it refuses, and what it says of each break. The breaks are tried on
    /// a small repository whose project is a stand-in: its build and its tests are a look at one
    /// file, the rule.
    /// </summary>
    public sealed class BreakOnPurposeScriptTests : IDisposable
    {
        private const string Script = "tools/dev/break-on-purpose.py";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("break-on-purpose");

        public void Dispose()
        {
            _scratch.Dispose();
        }

        /// <summary>A breaks file in the scratch folder, with this text.</summary>
        private string Breaks(string text)
        {
            string path = _scratch.File("breaks.py");
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        [Fact]
        public void The_break_runner_refuses_the_repository_it_lives_in_and_a_folder_that_is_no_checkout()
        {
            string breaks = Breaks("MUTATIONS = []\n");

            (int ownCode, string own) = DevToolsTests.Python(Root, Script, Root, breaks);
            (int plainCode, string plain) = DevToolsTests.Python(Root, Script, _scratch.Path, breaks);

            Assert.NotEqual(0, ownCode);
            Assert.Contains("Refused: this is the repository the script lives in", own);
            Assert.NotEqual(0, plainCode);
            Assert.Contains("is not a git checkout", plain);
        }

        [Fact]
        public void The_break_runner_does_not_end_on_a_name_that_the_consoles_code_page_cannot_write()
        {
            // A theory over infinity is shown with its sign, and a run of many breaks once
            // ended on writing that name into a file (round 144). The break here is one
            // whose text is not in the file, so nothing is built: its name is written and the run goes on.
            string clone = Path.Combine(_scratch.Path, "clone");
            Directory.CreateDirectory(Path.Combine(clone, ".git"));
            File.WriteAllText(Path.Combine(clone, "Rule.cs"), "the rule\n");
            string breaks = Breaks("MUTATIONS = [(\"a pace of \\u221e\", \"Rule.cs\", \"a text that is not there\", \"\", \"NoTests\")]\n");

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, clone, breaks);

            Assert.True(exitCode == 0, output);
            Assert.Contains("NOT APPLIED", output);
            Assert.Contains("--- 1 mutations, 0 caught", output);
        }

        private const string Rule = "the rule\na word that no test reads\nloud\n";

        private const string TwoBreaks =
            "MUTATIONS = [\n"
            + "    ('the rule is gone', 'Rule.txt', 'the rule', 'no rule', 'Probe'),\n"
            + "    ('a word that no test reads', 'Rule.txt', 'a word that', 'another word that', 'Probe'),\n"
            + "]\n";

        /// <summary>
        /// What stands in place of the project's tests. It writes down where it runs, and waits until
        /// as many runs as it expects have begun, which they only do side by side. Then it says of the
        /// rule what a test run says: the test that failed, and the closing line. A run that finds
        /// the rule broken takes a second longer, so it ends after a run that began with it. Where the
        /// rule has lost its last word, the run ends as one does whose filter names no test.
        /// </summary>
        private const string Probe =
            "import os, sys, time, uuid\n"
            + "root = os.path.abspath(os.path.join('..', '..'))\n"
            + "rule = open(os.path.join(root, 'Rule.txt'), encoding='utf-8').read()\n"
            + "seat = os.path.join(MEETING, uuid.uuid4().hex)\n"
            + "with open(seat, 'w', encoding='utf-8') as place:\n"
            + "    place.write(root)\n"
            + "until = time.time() + 40\n"
            + "while len(os.listdir(MEETING)) < RUNS and time.time() < until:\n"
            + "    time.sleep(0.05)\n"
            + "if len(os.listdir(MEETING)) < RUNS:\n"
            + "    with open(seat, 'a', encoding='utf-8') as place:\n"
            + "        place.write(' (alone)')\n"
            + "if 'loud' not in rule:\n"
            + "    print('No test matches the given testcase filter `' + sys.argv[1] + '` in the probe')\n"
            + "    sys.exit(0)\n"
            + "broken = 'the rule' not in rule\n"
            + "if broken:\n"
            + "    time.sleep(1)\n"
            + "    print('  Failed Probe.Tests.The_rule_holds [1 ms]')\n"
            + "print(('Failed!' if broken else 'Passed!') + '  - Failed: ' + ('1' if broken else '0') + ', the probe, for ' + sys.argv[1])\n";

        private string Meeting => Path.Combine(_scratch.Path, "meeting");

        /// <summary>
        /// The small repository that the breaks are tried on, for so many runs of its probe side by
        /// side. Its build fails where the rule says of itself that it does not compile, and names
        /// the rule's file as a compiler names a source file: the build then puts the project's
        /// path behind the error. It may be handed one more step. It passes over a file named
        /// prepared.txt, as a real one passes over what a build leaves behind.
        /// </summary>
        private SmallRepository Clone(int runs, string alsoInTheBuild = "")
        {
            const string RuleFile = "'$(MSBuildProjectDirectory)/../../Rule.txt'";
            Directory.CreateDirectory(Meeting);
            var clone = new SmallRepository(Path.Combine(_scratch.Path, "clone"));
            clone.Commit(
                "a rule, and a probe in place of its tests",
                ("Rule.txt", Rule),
                (".gitignore", "prepared.txt\n"),
                ("tests/BannerlordAccess.Tests/probe.proj",
                    "<Project>\n  <Target Name=\"Build\">\n"
                    + "    <Error Condition=\"$([System.IO.File]::ReadAllText(" + RuleFile + ").Contains('does not compile'))\" File=\"Rule.txt\" Text=\"The rule does not compile.\" />\n"
                    + alsoInTheBuild + "  </Target>\n  <Target Name=\"VSTest\">\n"
                    + "    <Exec Command=\"python -I probe.py &quot;$(VSTestTestCaseFilter)&quot;\" />\n  </Target>\n</Project>\n"),
                ("tests/BannerlordAccess.Tests/probe.py", $"MEETING = '{Meeting.Replace('\\', '/')}'\nRUNS = {runs}\n" + Probe));
            return clone;
        }

        /// <summary>The folder's name of each run of the probe, in the order of the names. A run that waited in vain for another says so behind its name.</summary>
        private string[] Seats()
        {
            return Directory.GetFiles(Meeting)
                .Select(seat => Path.GetFileName(File.ReadAllText(seat)))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
        }

        private static string[] Lines(string output)
        {
            return output.Replace("\r\n", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static void AssertNothingIsLeftBroken(SmallRepository clone)
        {
            Assert.Equal(Rule, File.ReadAllText(Path.Combine(clone.Folder, "Rule.txt")));
            Assert.Equal("", clone.Git.Run("status", "--porcelain").Trim());
            Assert.False(Directory.Exists(clone.Folder + ".copy2"), "A copy of the clone was left behind.");
        }

        [Fact]
        public void Each_break_gets_a_line_that_says_what_the_tests_made_of_it()
        {
            SmallRepository clone = Clone(runs: 1);
            string breaks = Breaks(
                "MUTATIONS = [\n"
                + "    ('the rule is gone', 'Rule.txt', 'the rule', 'no rule', 'Probe'),\n"
                + "    ('a word that no test reads', 'Rule.txt', 'a word that', 'another word that', 'Probe'),\n"
                + "    ('a filter that names no test', 'Rule.txt', 'loud', 'silent', 'Nothing'),\n"
                + "    ('a rule that does not compile', 'Rule.txt', 'the rule', 'a rule that does not compile', 'Probe'),\n"
                + "    ('a text that is not there', 'Rule.txt', 'no such text', '', 'Probe'),\n"
                + "    ('a file that is not there', 'Nowhere.txt', 'the rule', '', 'Probe'),\n"
                + "]\n");

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, clone.Folder, breaks);

            Assert.True(exitCode == 0, output);
            string[] lines = Lines(output);
            Assert.True(lines.Length == 7, output);
            const string Times = @" +\(build \d+\.\d s, tests \d+\.\d s\) ";
            Assert.Matches("^the rule is gone" + Times + "caught by 1: The_rule_holds$", lines[0]);
            Assert.Matches("^a word that no test reads" + Times + "NOT CAUGHT: Passed!  - Failed: 0, the probe, for FullyQualifiedName~Probe$", lines[1]);
            Assert.Matches("^a filter that names no test" + Times + "NO TEST RAN: No test matches the given testcase filter `FullyQualifiedName~Nothing`$", lines[2]);
            Assert.Matches(@"^a rule that does not compile +DID NOT BUILD: Rule\.txt : error : The rule does not compile\.$", lines[3]);
            Assert.Matches("^a text that is not there +NOT APPLIED: the text to change is there 0 times$", lines[4]);
            Assert.Matches("^a file that is not there +NOT APPLIED: there is no such file$", lines[5]);
            Assert.Equal("--- 6 mutations, 1 caught", lines[6]);
            Assert.Equal(new[] { "clone", "clone", "clone" }, Seats());
            AssertNothingIsLeftBroken(clone);
        }

        /// <summary>
        /// Two at once: one break runs in the clone and the other in a fresh copy beside it, which is
        /// gone afterwards. The lines come in the order of the breaks file, though the first run
        /// ends last.
        /// </summary>
        [Fact]
        public void With_two_at_once_the_breaks_run_side_by_side_in_the_clone_and_in_a_fresh_copy_of_it()
        {
            SmallRepository clone = Clone(runs: 2);

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, "--at-once", "2", clone.Folder, Breaks(TwoBreaks));

            Assert.True(exitCode == 0, output);
            string[] lines = Lines(output);
            Assert.True(lines.Length == 3, output);
            Assert.Matches("^the rule is gone .* caught by 1: The_rule_holds$", lines[0]);
            Assert.Matches("^a word that no test reads .* NOT CAUGHT: Passed!", lines[1]);
            Assert.Equal("--- 2 mutations, 1 caught", lines[2]);
            Assert.Equal(new[] { "clone", "clone.copy2" }, Seats());
            AssertNothingIsLeftBroken(clone);
        }

        /// <summary>
        /// A copy is made from the clone's last commit, so it cannot take along a file that no commit
        /// holds: the run is refused before anything is made. Where one break alone is run, no copy
        /// is needed, and the clone may be as it is.
        /// </summary>
        [Fact]
        public void Side_by_side_is_refused_where_the_clone_holds_what_no_commit_has()
        {
            SmallRepository clone = Clone(runs: 1);
            clone.Write("Note.txt", "written and not committed\n");
            string breaks = Breaks(TwoBreaks);

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, "--at-once", "2", clone.Folder, breaks);

            Assert.NotEqual(0, exitCode);
            Assert.Contains("Refused: a copy is made from the clone's last commit", output);
            Assert.Contains("Note.txt", output);
            Assert.Empty(Seats());
            Assert.False(Directory.Exists(clone.Folder + ".copy2"), "A copy of the clone was left behind.");

            (int oneCode, string one) = DevToolsTests.Python(Root, Script, "--at-once", "2", clone.Folder, breaks, "gone");

            Assert.True(oneCode == 0, one);
            Assert.Contains("--- 1 mutations, 1 caught", one);
            Assert.Equal(new[] { "clone" }, Seats());
        }

        /// <summary>
        /// A fresh copy has only what a commit holds. Where the build needs more, the copy does not
        /// build, and then no break is run at all: a break that ran in the clone alone would look
        /// like a whole run.
        /// </summary>
        [Fact]
        public void Nothing_is_run_where_a_fresh_copy_does_not_build()
        {
            SmallRepository clone = Clone(
                runs: 2,
                alsoInTheBuild: "    <Error Condition=\"!Exists('$(MSBuildProjectDirectory)/../../prepared.txt')\" Text=\"This folder was never prepared.\" />\n");
            clone.Write("prepared.txt", "by hand\n");

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, "--at-once", "2", clone.Folder, Breaks(TwoBreaks));

            Assert.NotEqual(0, exitCode);
            Assert.Matches(@"Nothing was run\. The copy clone\.copy2: it did not build: [^|]*error : This folder was never prepared\.\r?\n", output);
            Assert.DoesNotContain("mutations", output);
            Assert.Empty(Seats());
            Assert.False(Directory.Exists(clone.Folder + ".copy2"), "A copy of the clone was left behind.");
        }

        /// <summary>A switch with a slip in it stops the script, and does not become the name of the clone.</summary>
        [Theory]
        [InlineData("--at-onse", "2")]
        [InlineData("--at-once", "0")]
        [InlineData("--at-once", "two")]
        public void The_break_runner_refuses_a_switch_that_it_does_not_understand(string name, string number)
        {
            SmallRepository clone = Clone(runs: 1);

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, name, number, clone.Folder, Breaks(TwoBreaks));

            Assert.NotEqual(0, exitCode);
            Assert.Contains("error: ", output);
            Assert.Contains("--at-on", output);
            Assert.DoesNotContain("is not a git checkout", output);
            Assert.Empty(Seats());
        }
    }
}
