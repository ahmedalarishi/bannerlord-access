using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The script that breaks a rule on purpose, tools/dev/break-on-purpose.py, run the way a
    /// person runs it. Whether a test protects its rule is decided by this script, so it is held
    /// to its own lines: what it refuses, and what it says of each break. The breaks are tried on
    /// a small repository that holds one file, the rule. In one run dotnet itself builds and tests a
    /// project that only looks at that file. In all others a stand-in for dotnet looks at it.
    /// </summary>
    public sealed class BreakOnPurposeScriptTests : IClassFixture<PythonDriver>, IDisposable
    {
        private const string Script = "tools/dev/break-on-purpose.py";

        private static readonly string Root = RepositoryTree.Root;

        private readonly PythonDriver _python;

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("break-on-purpose");

        private readonly List<string> _links = new List<string>();

        public BreakOnPurposeScriptTests(PythonDriver python)
        {
            _python = python;
        }

        public void Dispose()
        {
            // Each link by itself: where .NET removes a folder with all that is in it, it takes a link for a drive and fails at it.
            _links.ForEach(Directory.Delete);
            _scratch.Dispose();
        }

        /// <summary>A breaks file in the scratch folder, with this text.</summary>
        private string Breaks(string text)
        {
            string path = _scratch.File("breaks.py");
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        /// <summary>
        /// A folder that the script takes for a clone, with one file. Git has made nothing in it. No
        /// folder in it is empty: something may clear those out of the temp folder.
        /// </summary>
        private string LooksLikeAClone()
        {
            File.WriteAllText(_scratch.File("clone", ".git", "HEAD"), "ref: refs/heads/main\n");
            string rule = _scratch.File("clone", "Rule.txt");
            File.WriteAllText(rule, Rule);
            return Path.GetDirectoryName(rule)!;
        }

        [Fact]
        public void The_break_runner_refuses_the_repository_it_lives_in_and_a_folder_that_is_no_checkout()
        {
            string breaks = Breaks("MUTATIONS = []\n");

            (int ownCode, string own) = _python.Run(Root, Script, Root, breaks);
            (int plainCode, string plain) = _python.Run(Root, Script, _scratch.Path, breaks);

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
            // whose text is not in the file: its name is written and the run goes on.
            string breaks = Breaks("MUTATIONS = [(\"a pace of \\u221e\", \"Rule.txt\", \"a text that is not there\", \"\", \"NoTests\")]\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), Clone().Folder, breaks);

            Assert.True(exitCode == 0, output);
            Assert.Contains("NOT APPLIED", output);
            Assert.Contains("--- 1 mutations, 0 caught", output);
        }

        /// <summary>Gives a folder a second name, by a link of Windows' own. Python makes it, in the process that runs the scripts.</summary>
        private void Link(string name, string folder)
        {
            string script = _scratch.File("link.py");
            File.WriteAllText(script, "import _winapi, sys\n_winapi.CreateJunction(*sys.argv[1:])\n");

            Assert.Equal((0, string.Empty), _python.Run(_scratch.Path, script, folder, name));
            _links.Add(name);
        }

        [Fact]
        public void The_repository_that_the_script_lives_in_is_refused_by_any_name()
        {
            string home = Path.Combine(_scratch.Path, "home");
            string script = StandInForDotnet.Copy(home, Script, string.Empty);
            File.WriteAllText(_scratch.File("home", ".git", "HEAD"), "ref: refs/heads/main\n");
            string another = Path.Combine(_scratch.Path, "another name");
            Link(another, home);

            (int exitCode, string output) = _python.Run(Root, script, another, Breaks("MUTATIONS = []\n"));

            Assert.NotEqual(0, exitCode);
            Assert.StartsWith("Refused: this is the repository the script lives in", output);
        }

        /// <summary>
        /// A break is written into a real file, so the script goes by where that file really lies. Two
        /// dots, a whole path and a link lead out of the clone, and a folder whose name only begins like
        /// the clone's is another one. The last break is no such one: its path
        /// goes out and in again, in other letters, and it ends in the clone.
        /// </summary>
        [Fact]
        public void Where_a_break_leads_out_of_the_clone_nothing_is_written_and_each_such_break_is_named()
        {
            string clone = LooksLikeAClone();
            string outside = _scratch.File("outside", "Rule.txt");
            File.WriteAllText(outside, Rule);
            DateTime written = File.GetLastWriteTimeUtc(outside);
            Link(Path.Combine(clone, "link"), Path.GetDirectoryName(outside)!);
            string breaks = Breaks(
                "MUTATIONS = [(name, path, 'the rule', 'no rule', 'Probe') for name, path in (\n"
                + "    ('two dots', '../outside/Rule.txt'),\n"
                + "    ('a whole path', r'" + outside + "'),\n"
                + "    ('a link', 'link/Rule.txt'),\n"
                + "    ('a neighbour', '../clone.copy2/Rule.txt'),\n"
                + "    ('a long way', '../CLONE/rule.TXT'))]\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), clone, breaks);

            Assert.NotEqual(0, exitCode);
            Assert.StartsWith("Refused: a break is planted in the clone alone.", output);
            Assert.Equal(new[] { "  two dots", "  a whole path", "  a link", "  a neighbour" }, Lines(output).Skip(1).Select(line => line.Split(':')[0]));
            Assert.Equal(written, File.GetLastWriteTimeUtc(outside));
        }

        /// <summary>A whole path leads every copy to the clone's own file, where another break may stand at that time.</summary>
        [Fact]
        public void Side_by_side_a_whole_path_into_the_clone_is_refused_as_well()
        {
            string clone = LooksLikeAClone();
            string breaks = Breaks("MUTATIONS = [(name, r'" + Path.Combine(clone, "Rule.txt") + "', 'the rule', 'no rule', 'Probe') for name in ('one', 'another')]\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), "--at-once", "2", clone, breaks);

            Assert.NotEqual(0, exitCode);
            Assert.Equal(new[] { "  one", "  another" }, Lines(output).Skip(1).Select(line => line.Split(':')[0]));
        }

        private const string Rule = "the rule\na word that no test reads\nloud\n";

        /// <summary>What git is told to pass over: what a build leaves behind, and what somebody prepared by hand.</summary>
        private const string PassedOver = "built.txt\nprepared.txt\n";

        private const string NotAsCommitted = "Refused: the clone's files have to be as its last commit has them.";

        private const string TwoBreaks =
            "MUTATIONS = [\n"
            + "    ('the rule is gone', 'Rule.txt', 'the rule', 'no rule', 'Probe'),\n"
            + "    ('a word that no test reads', 'Rule.txt', 'a word that', 'another word that', 'Probe'),\n"
            + "]\n";

        /// <summary>
        /// What stands in dotnet's place, with dotnet's own words. It knows three lines. One builds a
        /// folder where nothing was built before, one builds a folder that was built before, and one
        /// runs the tests. A build fails where the rule says of itself that it does not compile, and
        /// where it says that its folder has to be prepared by hand and that was not done. The error
        /// is said twice, each time with the project's path behind it. One that succeeds leaves a
        /// file that Windows does not remove as it is, where the rule says that it does.
        ///
        /// With nothing broken the tests pass, and where they want a file that somebody prepared by
        /// hand, they fail in a folder without it, whatever is broken. Any other run of them waits
        /// until as many runs as expected have begun, which they only do side by
        /// side. Their name and their closing line name the folder that they ran in. A run that
        /// finds the rule broken ends after every other folder has its own rule again, so after a
        /// run that began with it. Where the rule has lost its last word, the run ends as one does
        /// whose filter names no test. Three more words make it break off, end well after a test that
        /// failed, and pass with a line that only begins as that of a failed test does.
        ///
        /// Where the rule is cut off, an interrupt comes in the middle of its tests, as Ctrl+C sends
        /// one: to the script's first thread, whatever that one waits for. The tests end once the
        /// script has said something to it. Whatever is started after that is told.
        /// </summary>
        private const string Dotnet = @"import _thread

PROJECT = ['tests/BannerlordAccess.Tests', '-c', 'Debug']
begun = []
interrupted = []


def rule_of(folder):
    with open(os.path.join(folder, 'Rule.txt'), encoding='utf-8') as rule:
        return rule.read()


def dotnet(words, folder):
    if interrupted:
        print('dotnet was started after the interrupt:', words[0])
    rule, name = rule_of(folder), os.path.basename(folder)
    if words in (['build', *PROJECT, '-v', 'q'], ['build', *PROJECT, '--no-restore', '-v', 'q']):
        error = ''
        if '--no-restore' in words and not os.path.isfile(os.path.join(folder, 'built.txt')):
            error = 'Assets file not found.'
        elif 'does not compile' in rule:
            error = 'The rule does not compile.'
        elif 'prepared by hand' in rule and not os.path.isfile(os.path.join(folder, 'prepared.txt')):
            error = 'This folder was never prepared.'
        if error:
            line = 'Rule.txt(1,1): error : %s [%s]\n' % (error, os.path.join(folder, 'Tests.csproj'))
            return line + '\nBuild FAILED.\n\n' + line + '    0 Warning(s)\n    1 Error(s)\n'
        open(os.path.join(folder, 'built.txt'), 'w').close()
        if 'the build leaves a file' in rule:
            os.chmod(os.path.join(folder, 'built.txt'), 0o400)
        return '\nBuild succeeded.\n    0 Warning(s)\n    0 Error(s)\n'
    if words[:-1] != ['test', *PROJECT, '--no-build', '--filter']:
        raise ValueError('Nothing is known here of dotnet ' + ' '.join(words))
    if 'Wants_a_file' in words[-1] and not os.path.isfile(os.path.join(folder, 'prepared.txt')):
        return '  Failed Tests.The_file_is_there [1 ms]\nFailed!  - Failed: 1\n'
    if rule == RULE:
        return 'Passed!  - Failed: 0\n'
    begun.append(folder)
    if not until(lambda: len(begun) >= RUNS):
        return 'Failed!  - alone in ' + name
    if 'is cut off' in rule:
        said = os.fstat(1).st_size
        _thread.interrupt_main()
        interrupted.append(until(lambda: os.fstat(1).st_size > said))
    if 'loud' not in rule:
        return 'No test matches the given testcase filter `%s` in Tests.dll\n' % words[-1]
    if 'breaks off' in rule:
        return 'Test Run Aborted.\nPassed!  - until then\n'
    if 'ends well' in rule:
        return '  Failed Tests.The_rule_holds [1 ms]\nFailed!  - Failed: 1\n', 0
    if 'says much' in rule:
        return '  Failed to find a file, and made it.\nPassed!  - Failed: 0\n'
    if 'the rule' in rule:
        return 'Passed!  - Failed: 0, in %s, for %s\n' % (name, words[-1])
    until(lambda: all(rule_of(other) == RULE for other in begun if other != folder))
    return '  Failed Tests.The_rule_holds_in_%s [1 ms]\nFailed!  - Failed: 1\n' % name
";

        /// <summary>The script, beside a stand-in that expects so many runs of the tests side by side.</summary>
        private string ScriptFor(int runs, string more = "") =>
            StandInForDotnet.Copy(_scratch.Path, Script, "RUNS = " + runs + "\nRULE = '''" + Rule + "'''\n" + Dotnet + more);

        /// <summary>
        /// The small repository that the breaks are tried on, built once. It passes over what a
        /// build leaves behind, and over what somebody prepared by hand.
        /// </summary>
        private SmallRepository Clone(string rule = Rule)
        {
            var clone = new SmallRepository(Path.Combine(_scratch.Path, "clone"));
            clone.Commit("a rule", ("Rule.txt", rule), (".gitignore", PassedOver));
            clone.Write("built.txt", string.Empty);
            return clone;
        }

        private static string[] Lines(string output)
        {
            return output.Replace("\r\n", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static void AssertNoCopyIsLeft(SmallRepository clone)
        {
            Assert.False(Directory.Exists(clone.Folder + ".copy2"), "A copy of the clone was left behind.");
        }

        private static void AssertNothingIsLeftBroken(SmallRepository clone)
        {
            Assert.Equal(Rule, File.ReadAllText(Path.Combine(clone.Folder, "Rule.txt")));
            Assert.Equal(PassedOver, File.ReadAllText(Path.Combine(clone.Folder, ".gitignore")));
            Assert.Equal(
                new[] { ".git", ".gitignore", "Rule.txt", "built.txt" },
                Directory.GetFileSystemEntries(clone.Folder).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
            AssertNoCopyIsLeft(clone);
        }

        [Fact]
        public void Each_break_gets_a_line_that_says_what_the_tests_made_of_it()
        {
            SmallRepository clone = Clone();
            string breaks = Breaks(
                "MUTATIONS = [\n"
                + "    ('the rule is gone', 'Rule.txt', 'the rule', 'no rule', 'Probe'),\n"
                + "    ('a word that no test reads', 'Rule.txt', 'a word that', 'another word that', 'Probe'),\n"
                + "    ('a filter that names no test', 'Rule.txt', 'loud', 'silent', 'Nothing'),\n"
                + "    ('a rule that does not compile', 'Rule.txt', 'the rule', 'a rule that does not compile', 'Probe'),\n"
                + "    ('a text that is not there', 'Rule.txt', 'no such text', '', 'Probe'),\n"
                + "    ('a file that is not there', 'Nowhere.txt', 'the rule', '', 'Probe'),\n"
                + "    ('a run that is not whole', 'Rule.txt', 'the rule', 'a rule that breaks off', 'Probe'),\n"
                + "    ('an end that is not the tests own', 'Rule.txt', 'the rule', 'a rule that ends well', 'Probe'),\n"
                + "    ('a line like that of a failed test', 'Rule.txt', 'the rule', 'a rule that says much', 'Probe'),\n"
                + "]\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), clone.Folder, breaks);

            Assert.True(exitCode == 0, output);
            string[] lines = Lines(output);
            Assert.True(lines.Length == 10, output);
            const string Times = @" +\(build \d+\.\d s, tests \d+\.\d s\) ";
            Assert.Matches("^the rule is gone" + Times + "caught by 1: The_rule_holds_in_clone$", lines[0]);
            Assert.Matches("^a word that no test reads" + Times + "NOT CAUGHT: Passed!  - Failed: 0, in clone, for FullyQualifiedName~Probe$", lines[1]);
            Assert.Matches("^a filter that names no test" + Times + "NO TEST RAN: No test matches the given testcase filter `FullyQualifiedName~Nothing`$", lines[2]);
            Assert.Matches(@"^a rule that does not compile +DID NOT BUILD: Rule\.txt\(1,1\): error : The rule does not compile\.$", lines[3]);
            Assert.Matches("^a text that is not there +NOT APPLIED: the text to change is there 0 times$", lines[4]);
            Assert.Matches("^a file that is not there +NOT APPLIED: there is no such file$", lines[5]);
            Assert.Matches("^a run that is not whole" + Times + "NOT CLEAR: dotnet ended with 1, and the tests' result is: Passed!  - until then$", lines[6]);
            Assert.Matches("^an end that is not the tests own" + Times + "NOT CLEAR: dotnet ended with 0, and the tests' result is: Failed!  - Failed: 1$", lines[7]);
            Assert.Matches("^a line like that of a failed test" + Times + "NOT CAUGHT: Passed!  - Failed: 0$", lines[8]);
            Assert.Equal("--- 9 mutations, 1 caught", lines[9]);
            AssertNothingIsLeftBroken(clone);
        }

        /// <summary>
        /// Tests that fail with nothing broken fail at every break as well, and each would look
        /// caught, also the one here that no test reads. They want a file that somebody made by hand.
        /// In the second case the clone has it, and a fresh copy has only what a commit holds.
        /// </summary>
        [Theory]
        [InlineData("1", "clone")]
        [InlineData("2", "clone.copy2")]
        public void Where_the_tests_do_not_pass_with_nothing_broken_no_break_is_run(string atOnce, string folder)
        {
            SmallRepository clone = Clone();
            if (folder != "clone")
            {
                clone.Write("prepared.txt", "by hand\n");
            }

            string breaks = Breaks(TwoBreaks.Replace("'another word that', 'Probe'", "'another word that', 'Wants_a_file'"));

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), "--at-once", atOnce, clone.Folder, breaks);

            Assert.True(exitCode != 0, output);
            Assert.Matches(
                @"^Nothing was run\. The tests of the breaks have to pass with nothing broken, and in " + Regex.Escape(folder)
                    + @" they do not: \(build \d+\.\d s, tests \d+\.\d s\) caught by 1: The_file_is_there$",
                Assert.Single(Lines(output)));
            AssertNoCopyIsLeft(clone);
        }

        /// <summary>
        /// What the script asks of dotnet is what dotnet takes, and it finds its words in what dotnet
        /// says. The project names no tools of the SDK: nothing is restored or compiled for it.
        /// </summary>
        [Fact]
        public void A_break_is_built_and_its_tests_are_run_by_dotnet_itself()
        {
            SmallRepository clone = Clone();
            clone.Commit(
                "a project",
                ("tests/BannerlordAccess.Tests/Tests.proj",
                    "<Project>\n  <Target Name=\"Build\" />\n  <Target Name=\"VSTest\">\n"
                    + "    <PropertyGroup><Said>$([System.IO.File]::ReadAllText('$(MSBuildProjectDirectory)/../../Rule.txt').Split(';')[0])</Said></PropertyGroup>\n"
                    + "    <Message Importance=\"high\" Text=\"$(Said) in $(VSTestTestCaseFilter) [1 ms]\" />\n"
                    + "    <Error Condition=\"$(Said.StartsWith('Failed'))\" Text=\"Failed!  - Failed: 1\" />\n"
                    + "    <Message Importance=\"high\" Text=\"Passed!  - Failed: 0\" />\n"
                    + "  </Target>\n</Project>\n"));
            string breaks = Breaks("MUTATIONS = [('the rule is gone', 'Rule.txt', 'the rule', 'Failed Tests.The_rule_holds;', 'Probe')]\n");

            (int exitCode, string output) = _python.Run(Root, Script, clone.Folder, breaks);

            Assert.True(exitCode == 0, output);
            Assert.Matches(@"^the rule is gone +\(build \d+\.\d s, tests \d+\.\d s\) caught by 1: The_rule_holds in FullyQualifiedName~Probe\r\n--- 1 mutations, 1 caught\r\n$", output);
        }

        /// <summary>
        /// Two at once: one break runs in the clone and the other in a fresh copy beside it, which is
        /// gone afterwards. The lines come in the order of the breaks file, though the first run
        /// ends last.
        /// </summary>
        [Fact]
        public void With_two_at_once_the_breaks_run_side_by_side_in_the_clone_and_in_a_fresh_copy_of_it()
        {
            SmallRepository clone = Clone();

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 2), "--at-once", "2", clone.Folder, Breaks(TwoBreaks));

            Assert.True(exitCode == 0, output);
            string[] lines = Lines(output);
            Assert.True(lines.Length == 3, output);
            Match caught = Regex.Match(lines[0], "^the rule is gone .* caught by 1: The_rule_holds_in_(.+)$");
            Match passed = Regex.Match(lines[1], "^a word that no test reads .* NOT CAUGHT: Passed!  - Failed: 0, in (.+), for ");
            Assert.Equal(new[] { "clone", "clone.copy2" }, new[] { caught.Groups[1].Value, passed.Groups[1].Value }.OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal("--- 2 mutations, 1 caught", lines[2]);
            AssertNothingIsLeftBroken(clone);
        }

        /// <summary>
        /// A run that was cut off leaves its break in the source. The tests fail at that one from then
        /// on, so every break after it would look caught, also this one, which no test reads.
        /// </summary>
        [Fact]
        public void Where_a_run_that_was_cut_off_left_its_break_in_the_clone_no_other_is_run()
        {
            SmallRepository clone = Clone();
            clone.Write("Rule.txt", Rule.Replace("the rule", "no rule"));

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), clone.Folder, Breaks(TwoBreaks), "no test reads");

            Assert.NotEqual(0, exitCode);
            Assert.StartsWith(NotAsCommitted, output);
            Assert.Equal(" M Rule.txt", Lines(output).Last());
        }

        /// <summary>
        /// Git says nothing of what is left in a file that it does not know, that it is told to pass
        /// over, or that is its own. So no break is planted there. The first break here is no such
        /// one: git knows its file, though by other letters.
        /// </summary>
        [Fact]
        public void Where_git_does_not_know_the_file_of_a_break_nothing_is_written_and_each_such_break_is_named()
        {
            SmallRepository clone = Clone();
            clone.Write("Notes/Note.txt", Rule);
            clone.Write("prepared.txt", Rule);
            string breaks = Breaks(
                "MUTATIONS = [(name, path, 'the rule', 'no rule', 'Probe') for name, path in (\n"
                + "    ('other letters', 'rule.TXT'),\n"
                + "    ('a file that is not committed', 'Notes/Note.txt'),\n"
                + "    ('a file that git passes over', 'prepared.txt'),\n"
                + "    ('a file of its own', '.git/HEAD'))]\n");
            IEnumerable<DateTime> Written() =>
                new[] { "Rule.txt", "Notes/Note.txt", "prepared.txt", ".git/HEAD" }.Select(file => File.GetLastWriteTimeUtc(Path.Combine(clone.Folder, file)));
            List<DateTime> before = Written().ToList();

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), clone.Folder, breaks);

            Assert.NotEqual(0, exitCode);
            Assert.Equal(before, Written());
            Assert.StartsWith("Refused: git does not know the file of a break", output);
            Assert.Equal(
                new[] { "  a file that is not committed: Notes/Note.txt", "  a file that git passes over: prepared.txt", "  a file of its own: .git/HEAD" },
                Lines(output).Skip(1));
        }

        /// <summary>
        /// A copy is made from the clone's last commit, so it cannot take along a file that no commit
        /// holds: the run is refused before anything is made. Where one break alone is run, no copy
        /// is needed, and a file that git does not know yet hinders nothing.
        /// </summary>
        [Fact]
        public void Side_by_side_is_refused_where_the_clone_holds_what_no_commit_has()
        {
            SmallRepository clone = Clone();
            clone.Write("Note.txt", "written and not committed\n");
            string script = ScriptFor(runs: 1);
            string breaks = Breaks(TwoBreaks);

            (int exitCode, string output) = _python.Run(Root, script, "--at-once", "2", clone.Folder, breaks);

            Assert.NotEqual(0, exitCode);
            Assert.StartsWith(NotAsCommitted, output);
            Assert.Contains("Note.txt", output);
            Assert.DoesNotContain("mutations", output);
            AssertNoCopyIsLeft(clone);

            (int oneCode, string one) = _python.Run(Root, script, "--at-once", "2", clone.Folder, breaks, "gone");

            Assert.True(oneCode == 0, one);
            Assert.Contains("caught by 1: The_rule_holds_in_clone", one);
            Assert.Contains("--- 1 mutations, 1 caught", one);
        }

        /// <summary>
        /// A fresh copy has only what a commit holds. Where the build needs more, the copy does not
        /// build, and then no break is run at all: a break that ran in the clone alone would look
        /// like a whole run.
        /// </summary>
        [Fact]
        public void Nothing_is_run_where_a_fresh_copy_does_not_build()
        {
            SmallRepository clone = Clone(Rule + "prepared by hand\n");
            clone.Write("prepared.txt", "by hand\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 2), "--at-once", "2", clone.Folder, Breaks(TwoBreaks));

            Assert.NotEqual(0, exitCode);
            Assert.Equal(
                "Nothing was run. The copy clone.copy2: it did not build: Rule.txt(1,1): error : This folder was never prepared.", Assert.Single(Lines(output)));
            AssertNoCopyIsLeft(clone);
        }

        /// <summary>
        /// An interrupt ends the run, and says at once that it does: a window that is closed while a
        /// break is planted leaves it in the clone. The break that runs gets no line. The interrupt
        /// reaches dotnet as well, and what dotnet says then is no answer of the tests.
        /// </summary>
        [Fact]
        public void At_an_interrupt_no_further_break_is_begun_and_the_one_that_runs_puts_its_file_back()
        {
            SmallRepository clone = Clone();
            string breaks = Breaks(
                "MUTATIONS = [\n"
                + "    ('a word that no test reads', 'Rule.txt', 'a word that', 'another word that', 'Probe'),\n"
                + "    ('one that is cut off', 'Rule.txt', 'the rule', 'the rule is cut off', 'Probe'),\n"
                + "    ('one that waits', 'Rule.txt', 'the rule', 'no rule', 'Probe'),\n"
                + "]\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), clone.Folder, breaks);

            Assert.Equal(1, exitCode);
            string[] lines = Lines(output);
            Assert.True(lines.Length == 2, output);
            Assert.StartsWith("a word that no test reads ", lines[0]);
            Assert.Equal("--- interrupted: 1 of 3 mutations have a line, 0 caught. No other is begun. Wait until each file is put back.", lines[1]);
            AssertNothingIsLeftBroken(clone);
        }

        /// <summary>A run takes away the copies that it made itself. What has such a name before it is somebody's own, whatever else the run is refused for.</summary>
        [Fact]
        public void What_has_a_copys_name_already_stays_and_no_break_is_run()
        {
            string clone = LooksLikeAClone();
            string kept = _scratch.File("clone.copy2", "kept.txt");
            File.WriteAllText(kept, "somebody's own\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1), "--at-once", "2", clone, Breaks(TwoBreaks));

            Assert.NotEqual(0, exitCode);
            Assert.StartsWith("Refused: the names of the clones", output);
            Assert.Contains("clone.copy2. ", output); // the letters of the folders above it leave on the error stream as escapes
            Assert.True(File.Exists(kept), "The script took away what it did not make.");
        }

        /// <summary>
        /// Two runs over one clone can both find a name free at the same moment. What the other one
        /// made stays. What this one made is removed again, and named where that does not work.
        /// </summary>
        [Fact]
        public void A_copy_that_another_run_made_a_moment_before_is_left_alone_and_one_that_cannot_be_removed_is_named()
        {
            SmallRepository clone = Clone(Rule + "the build leaves a file\n");
            string breaks = Breaks("MUTATIONS = [(name, 'Rule.txt', 'the rule', 'no rule', 'Probe') for name in ('one', 'another', 'a third')]\n");

            (int exitCode, string output) = _python.Run(Root, ScriptFor(runs: 1, StandInForDotnet.AnotherRunIsFaster), "--at-once", "3", clone.Folder, breaks);

            Assert.NotEqual(0, exitCode);
            string[] lines = Lines(output);
            Assert.True(lines.Length == 2, output);
            Assert.EndsWith("clone.copy2 could not be removed whole. Remove it by hand.", lines[0]);
            Assert.StartsWith("Nothing was run. The copy clone.copy3: it could not be made: ", lines[1]);
            Assert.True(File.Exists(Path.Combine(clone.Folder + ".copy3", "kept.txt")), "The script took away what it did not make.");
        }

        /// <summary>A switch with a slip in it stops the script, and does not become the name of the clone.</summary>
        [Theory]
        [InlineData("--at-onse", "2")]
        [InlineData("--at-once", "0")]
        [InlineData("--at-once", "two")]
        public void The_break_runner_refuses_a_switch_that_it_does_not_understand(string name, string number)
        {
            (int exitCode, string output) = _python.Run(Root, Script, name, number, LooksLikeAClone(), Breaks("MUTATIONS = []\n"));

            Assert.NotEqual(0, exitCode);
            Assert.Contains("error: ", output);
            Assert.Contains("--at-on", output);
            Assert.DoesNotContain("is not a git checkout", output);
            Assert.DoesNotContain("mutations", output);
        }
    }
}
