using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The developer scripts under tools/dev work as the build guide says (round 115). They
    /// came from one round's work into the repository in round 113, taking their paths as
    /// arguments. Each is run here the way a person runs it, with Python 3, which the build
    /// guide names as a developer's tool: started bare it says how to use it, and each
    /// that reads a file or refuses a folder is tried on a small one made for the purpose.
    /// </summary>
    public sealed class DevToolsTests : IClassFixture<PythonDriver>, IDisposable
    {
        private static readonly string Root = RepositoryTree.Root;

        private readonly PythonDriver _python;

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-devtools-" + Guid.NewGuid().ToString("N"));

        public DevToolsTests(PythonDriver python)
        {
            _python = python;
            Directory.CreateDirectory(_scratch);
        }

        public void Dispose()
        {
            foreach (string file in Directory.EnumerateFiles(_scratch, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_scratch, recursive: true);
        }

        public static IEnumerable<object[]> Scripts()
        {
            return RepositoryTree.Files(Root, ".py")
                .Where(name => name.StartsWith("tools/dev/", StringComparison.Ordinal))
                .Select(name => new object[] { name });
        }

        /// <summary>
        /// Runs one of the scripts in a Python of its own: how it ended, and everything it wrote. A
        /// class with several runs asks <see cref="PythonDriver"/> for them. The script is named from
        /// the repository's root, or with its whole path where a test has put a copy of it beside
        /// stand-ins.
        /// </summary>
        internal static (int ExitCode, string Output) Python(string workingDirectory, string script, params string[] arguments)
        {
            string line = "-I \"" + (Path.IsPathRooted(script) ? script : RepositoryTree.FullPath(Root, script)) + "\""
                + string.Concat(arguments.Select(argument => " \"" + argument + "\""));
            var info = new ProcessStartInfo("python", line) { WorkingDirectory = workingDirectory };
            info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            return OtherProcess.Run(info, 120000, script);
        }

        private string Write(string name, string text)
        {
            string path = Path.Combine(_scratch, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        [Fact]
        public void The_developer_scripts_are_found()
        {
            Assert.True(Scripts().Count() >= 8, "Fewer developer scripts than the repository is known to have were found under tools/dev.");
        }

        [Theory]
        [MemberData(nameof(Scripts))]
        public void A_developer_script_started_bare_says_how_to_use_it(string script)
        {
            (int exitCode, string output) = _python.Run(Root, script);

            Assert.NotEqual(0, exitCode);
            Assert.True(output.IndexOf("Usage", StringComparison.OrdinalIgnoreCase) >= 0, script + " said:" + Environment.NewLine + output);
        }

        [Fact]
        public void The_list_of_a_folder_names_each_file_with_what_it_says_it_is()
        {
            Write("code/Alpha.cs", "namespace X\n{\n    /// <summary>The first thing, for a test.</summary>\n    public class Alpha { }\n}\n");
            Write("code/Beta.cs", "namespace X\n{\n    /// <summary>What it hands on.</summary>\n    internal struct Handed { }\n\n"
                + "    /// <summary>The second thing.</summary>\n    internal static class Beta { }\n}\n");

            (int exitCode, string output) = _python.Run(Root, "tools/dev/list-files.py", Path.Combine(_scratch, "code"));

            Assert.Equal(0, exitCode);
            Assert.Contains("Alpha.cs: The first thing, for a test.", output);
            Assert.Contains("Beta.cs: The second thing.", output);
        }

        [Fact]
        public void The_field_tests_by_round_name_each_item_under_the_last_round_that_touched_it()
        {
            Write("docs/FIELD-TESTS.md", "# What awaits\n\n- **A1.** One. [61]\n- **A2.** Two. [118, 154]\n  - A part of it. [200]\n- **A3.** Three. [154]\n- **A4.** Four. [154]\n");
            Write("docs/FIELD-TESTS-MAP.md", "- **M9.** Nine. [61]\n- **M7.** Seven. [154]\n- **M10.** Ten. [61]\n");
            Write("docs/OTHER.md", "- **Z9.** No field test. [300]\n");

            (int exitCode, string output) = _python.Run(Root, "tools/dev/field-tests-by-round.py", Path.Combine(_scratch, "docs"));

            Assert.Equal(0, exitCode);
            Assert.Equal(
                new[] { "Round 154: A2 to A4, M7.", "Round 61: A1, M9, M10.", "7 items, the oldest from round 61." },
                output.Replace("\r\n", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        [Fact]
        public void The_field_tests_by_round_list_nothing_where_an_item_has_no_round_or_the_folder_has_no_item()
        {
            Write("docs/FIELD-TESTS.md", "- **A1.** One. [61]\n- **A2.** Two.\n- **A3.** Three. [154] And a word after it.\n");
            Write("elsewhere/NOTES.md", "- **A1.** One. [61]\n");

            (int exitCode, string output) = _python.Run(Root, "tools/dev/field-tests-by-round.py", Path.Combine(_scratch, "docs"));

            Assert.NotEqual(0, exitCode);
            Assert.Contains("FIELD-TESTS.md: the line of A2 does not end with its rounds", output);
            Assert.Contains("FIELD-TESTS.md: the line of A3 does not end with its rounds", output);
            Assert.DoesNotContain("Round 61", output);
            Assert.DoesNotContain("items, the oldest", output);
            Assert.DoesNotContain("Traceback", output);

            (exitCode, output) = _python.Run(Root, "tools/dev/field-tests-by-round.py", Path.Combine(_scratch, "elsewhere"));

            Assert.NotEqual(0, exitCode);
            Assert.Contains("No item of the field tests was found", output);
        }

        [Fact]
        public void The_field_tests_by_round_count_the_repositorys_own_files_as_the_rules_for_the_status_do()
        {
            IReadOnlyList<FieldTestItem> items = StatusRules.Items(DocumentRules.Documents(Root)
                .Where(name => name.StartsWith(DocumentRules.FieldTests, StringComparison.Ordinal))
                .Select(name => new KeyValuePair<string, string>(name, RepositoryTree.Text(name))));

            (int exitCode, string output) = _python.Run(Root, "tools/dev/field-tests-by-round.py", RepositoryTree.FullPath(Root, "docs"));

            Assert.Equal(0, exitCode);
            string[] lines = output.Replace("\r\n", "\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal($"{items.Count} items, the oldest from round {items.Min(item => item.LastRound)}.", lines.Last());
            Assert.Equal(
                items.Select(item => item.LastRound).Distinct().OrderByDescending(round => round).Select(round => $"Round {round}: "),
                lines.Take(lines.Length - 1).Select(line => line.Substring(0, line.IndexOf(':') + 2)));
        }

        [Fact]
        public void The_game_key_reads_list_each_read_of_a_game_key_or_a_hot_key_with_where_it_stands()
        {
            Write(
                "decompiled/Views/CheerView.cs",
                "class CheerView\n{\n    void Tick()\n    {\n        if (input.IsGameKeyDown(31))\n        {\n        }\n        if (input.IsHotKeyReleased(\"Copy\"))\n        {\n        }\n    }\n}\n");
            Write("decompiled/InputSystem/InputContext.cs", "class InputContext\n{\n    bool Down() => IsGameKeyDown(0);\n}\n");
            string list = Path.Combine(_scratch, "reads.tsv");

            (int exitCode, string output) = _python.Run(Root, "tools/dev/game-key-reads.py", Path.Combine(_scratch, "decompiled"), list);

            Assert.Equal(0, exitCode);
            string[] lines = File.ReadAllLines(list);
            string file = Path.Combine("Views", "CheerView.cs");
            Assert.Contains(lines, line => line.StartsWith("gamekey\t31\tIsGameKeyDown\t" + file + ":5\t", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("hotkey\tCopy\tIsHotKeyReleased\t" + file + ":8\t", StringComparison.Ordinal));
            Assert.Equal(2, lines.Length);
            Assert.Contains("2 reads", output);
        }

        /// <summary>
        /// A screen is known by its view model or by one that this derives from, as the mod's
        /// registry finds it; where the game declares the base alone, each kind of it is held
        /// against the mod by itself. A comment that names a screen makes nothing speak.
        /// </summary>
        [Fact]
        public void The_unknown_screens_come_first_in_the_list_of_the_screens_that_the_game_loads()
        {
            string View(string viewModel, string movie) =>
                "class View\n{\n    object Now() { return _dataSource; }\n    private " + viewModel + " _dataSource;\n    void Open()\n    {\n"
                + "        _layer.LoadMovie(\"" + movie + "\", (ViewModel)(object)_dataSource);\n    }\n}\n";
            Write("decompiled/Views/BarView.cs", View("BarVM", "Bar"));
            Write("decompiled/Views/OfferView.cs", View("OfferPopupVM", "OfferPopup"));
            Write("decompiled/Views/PanelView.cs", View("PanelVM", "Panel"));
            Write("decompiled/Views/PartyView.cs", View("PartyVM", "PartyScreen"));
            Write("decompiled/Views/PartyOfferView.cs", View("PartyOfferVM", "PartyOffer"));
            Write("decompiled/Views/QueryView.cs", View("QueryPopupVM", "QueryPopup"));
            Write("decompiled/Views/PageView.cs", "class PageView\n{\n    void Open(string page)\n    {\n        _layer.LoadMovie(page, Next());\n    }\n}\n");
            Write("decompiled/Models/Panels.cs",
                "public abstract class PanelVM : ViewModel { }\npublic class TownPanelVM : PanelVM { }\npublic class ArmyPanelVM : PanelVM { }\n"
                + "public class QueryPopupVM : PopupBaseVM { }\npublic abstract class PopupBaseVM : ViewModel { }\n");
            Write("decompiled/Engine/GauntletLayer.cs",
                "class GauntletLayer\n{\n    public Movie LoadMovie(string movieName, ViewModel dataSource)\n    {\n        return Context.LoadMovie(movieName, dataSource);\n    }\n}\n");
            Write("mod/Screens.cs",
                "class Screens\n{\n    // It has no entry yet: \"Game.Offers.OfferPopupVM\".\n    void All()\n    {\n        Register(\"Game.Party.PartyVM\");\n"
                + "        Register(\"Game.Popups.PopupBaseVM\");\n        Register(\"Game.Panels.TownPanelVM\");\n    }\n}\n");
            Write("mod/Hooks/BarHook.cs", "class BarHook\n{\n    void See(BarVM bar) { }\n}\n");
            string list = Path.Combine(_scratch, "screens.tsv");

            (int exitCode, string output) = _python.Run(
                Root, "tools/dev/unknown-screens.py", Path.Combine(_scratch, "decompiled"), Path.Combine(_scratch, "mod"), list);

            Assert.Equal(0, exitCode);
            string At(string file, int line = 7) => Path.Combine("Views", file) + ":" + line;
            Assert.Equal(
                new[]
                {
                    "unknown\tOfferPopup\tOfferPopupVM\t" + At("OfferView.cs"),
                    "unknown\tPanel\tArmyPanelVM\t" + At("PanelView.cs"),
                    "unknown\tPartyOffer\tPartyOfferVM\t" + At("PartyOfferView.cs"),
                    "unknown\tpage\t?\t" + At("PageView.cs", 5),
                    "named\tBar\tBarVM\t" + At("BarView.cs"),
                    "screen\tPanel\tTownPanelVM\t" + At("PanelView.cs"),
                    "screen\tPartyScreen\tPartyVM\t" + At("PartyView.cs"),
                    "screen\tQueryPopup\tQueryPopupVM\t" + At("QueryView.cs"),
                },
                File.ReadAllLines(list));
            Assert.Contains("8 screens and marks, 4 of them unknown", output);
        }

        /// <summary>
        /// The game gives a text in the player's language by its id. Where it has no such id any more
        /// it gives back the English that the mod wrote beside it, and nothing tells of that.
        /// </summary>
        [Fact]
        public void The_game_texts_that_the_mod_names_are_looked_up_in_one_language_of_the_games()
        {
            Write(
                "mod/Services/Words.cs",
                "class Words\n{\n    GameText Wall = new GameText(\"wall1\", \"Wall\");\n    GameText Empty = new GameText(\n        \"empty1\", \"Empty\");\n}\n");
            Write("Modules/Native/ModuleData/Languages/DE/strings.xml", "<base><strings>\n<string id=\"wall1\" text=\"Mauer\" />\n</strings></base>");
            Write("Modules/SandBox/ModuleData/Languages/FR/strings.xml", "<base><strings>\n<string id=\"empty1\" text=\"Vide\" />\n</strings></base>");
            (int ExitCode, string Output) In(string language) => _python.Run(
                Root, "tools/dev/game-texts.py", Path.Combine(_scratch, "mod"), Path.Combine(_scratch, "Modules"), language);

            (int exitCode, string output) = In("DE");
            Assert.Equal(1, exitCode);
            Assert.Equal(
                new[] { "NOT FOUND\tempty1\tEmpty\tServices/Words.cs:4", "found\twall1\tWall\tMauer", "2 texts, 1 of them not found in DE." },
                output.Replace("\r\n", "\n").Trim().Split('\n'));

            // A sign that the console's own code page may not have stops nothing.
            Write("Modules/SandBox/ModuleData/Languages/DE/strings.xml", "<base><strings>\n<string id=\"empty1\" text=\"\u7a7a\" />\n</strings></base>");
            (exitCode, output) = In("DE");
            Assert.Equal(0, exitCode);
            Assert.Contains("2 texts, 0 of them not found in DE.", output);

            (exitCode, output) = In("PL");
            Assert.Equal(1, exitCode);
            Assert.Contains("no language file", output);
        }

        [Fact]
        public void The_test_times_name_the_slowest_class_first()
        {
            string results = Write("run.trx",
                "<TestRun><Results>"
                + "<UnitTestResult testName=\"A.Quick.One\" duration=\"00:00:00.0100000\" outcome=\"Passed\" />"
                + "<UnitTestResult testName=\"A.Slow.One\" duration=\"00:00:02.5000000\" outcome=\"Passed\" />"
                + "<UnitTestResult testName=\"A.Slow.Two\" duration=\"00:00:01.0000000\" outcome=\"Failed\" />"
                + "</Results></TestRun>");

            (int exitCode, string output) = _python.Run(Root, "tools/dev/test-times.py", results);

            Assert.Equal(0, exitCode);
            string[] lines = output.Replace("\r\n", "\n").Split('\n');
            Assert.Contains("3 results, 3.5 s summed", lines[0]);
            Assert.EndsWith("A.Slow", lines[2].TrimEnd());
            Assert.Contains("3.5 s", lines[2]);
        }

        [Fact]
        public void The_coverage_summary_counts_the_lines_the_tests_ran_by_folder()
        {
            string coverage = Write("run.cobertura.xml",
                "<coverage><packages><package name=\"BannerlordAccess\"><classes>"
                + "<class filename=\"/build/src/BannerlordAccess/Audio/Cue.cs\"><lines>"
                + "<line number=\"1\" hits=\"3\" /><line number=\"2\" hits=\"0\" /><line number=\"3\" hits=\"1\" /><line number=\"4\" hits=\"0\" />"
                + "</lines></class></classes></package></packages></coverage>");

            (int exitCode, string output) = _python.Run(Root, "tools/dev/coverage-summary.py", coverage);

            Assert.Equal(0, exitCode);
            Assert.Contains("=== the mod's library by folder", output);
            Assert.Matches(@"Audio\s+1 files\s+2 /\s+4\s+50\.0%", output);
            Assert.Matches(@"2 not run of\s+4\s+50\.0% run\s+Audio/Cue\.cs", output);
        }

        private const string CheckEachCommit = "tools/dev/check-each-commit.py";

        /// <summary>
        /// What stands in dotnet's place: a run of the tests of one commit, whose notes say how it
        /// goes. It waits until as many runs as it expects have begun, which they only do side by side.
        /// One that passes names the commit and the folder that it ran in.
        ///
        /// Before that it clears the empty folders out of its repository, as a program on a developer's
        /// machine does with the temp folder now and then (round 160), and asks git which commit it
        /// is on. One whose notes say that it ends last waits until the others' clones are gone, and
        /// one whose notes say so leaves a file behind that Windows does not remove as it is.
        /// </summary>
        private const string Dotnet = @"
begun = []


def dotnet(words, folder):
    if words != ['test', '-c', 'Debug', '--nologo']:
        raise ValueError('Nothing is known here of dotnet ' + ' '.join(words))
    begun.append(folder)
    if not until(lambda: len(begun) >= RUNS):
        return 'Failed!  - alone\n'
    with open(os.path.join(folder, 'notes.txt')) as notes:
        how = notes.read()
    if 'fails and ends well' in how:
        return '  Failed A.Test [1 ms]\nFailed!  - one\n', 0
    if 'fails' in how:
        return '  Failed A.Test [1 ms]\nFailed!  - one\nPassed!  - another project\n'
    if 'breaks off' in how:
        return 'Test Run Aborted.\nPassed!  - until then\n'
    if 'nothing to test' in how:
        return ''
    if 'no project' in how:
        return 'MSBUILD : error MSB1003: Specify a project or solution file.\n'
    for place, _, _ in os.walk(os.path.join(folder, '.git'), topdown=False):
        if not os.listdir(place):
            os.rmdir(place)
    commit = start(['git', 'log', '-1', '--format=%h'], folder).stdout.strip()
    if 'leaves a file' in how:
        os.chmod(os.path.join(folder, 'notes.txt'), 0o400)
    if 'ends last' in how:
        until(lambda: not any(os.path.exists(other) for other in begun if other != folder))
    return 'Passed!  - %s in %s\n' % (commit, os.path.basename(folder))
";

        /// <summary>
        /// Two at once where nothing else is asked for (round 164), each in a repository of its own: no
        /// run then takes anything away that another one uses. The repository here is as bare as one
        /// can be of files under refs, with its branches packed and on a commit that no branch ends
        /// at: git makes the branch in a clone where one does. So the clone has no such file either,
        /// until the tool gives it a branch. A commit may go by any name that it has in the
        /// repository, also by one that its clone does not know, such as the branch here. The lines
        /// come in the order of the names, though the first run ends last.
        /// </summary>
        [Fact]
        public void The_check_of_each_commit_runs_two_side_by_side_each_in_a_repository_of_its_own()
        {
            var repository = new SmallRepository(Path.Combine(_scratch, "repository"));
            string first = repository.Commit("the first", ("notes.txt", "it passes, and ends last\n"));
            string second = repository.Commit("the second", ("notes.txt", "it passes\n"));
            repository.Git.Run("checkout", "-q", "--detach", first);
            repository.Git.Run("pack-refs", "--all");
            string trees = Path.Combine(_scratch, "trees");

            (int exitCode, string output) = _python.Run(
                repository.Folder, StandInForDotnet.Copy(_scratch, CheckEachCommit, "RUNS = 2\n" + Dotnet), trees, "HEAD", "main");

            Assert.True(exitCode == 0, output);
            Assert.Matches(
                "^" + first + @" the first \| \d+ s \| Passed!  - " + first + @" in c1\r\n"
                    + second + @" the second \| \d+ s \| Passed!  - " + second + @" in c2\r\n"
                    + @"2 commits passed, in \d+ s\r\n$",
                output);
            Assert.False(Directory.Exists(Path.Combine(repository.Folder, ".git", "worktrees")), "The repository has a list of other checkouts.");
            Assert.Empty(Directory.GetFileSystemEntries(trees));
        }

        [Fact]
        public void The_check_of_each_commit_runs_as_many_at_once_as_it_is_told_and_says_which_did_not_pass_and_why()
        {
            // Of two projects the first one fails, and the last line of all says "Passed!". So it does where the tests broke off.
            // A result that says "Failed!" counts also where dotnet ends well behind it.
            var repository = new SmallRepository(Path.Combine(_scratch, "repository"));
            string failing = repository.Commit("a failure", ("notes.txt", "it fails\n"));
            string without = repository.Commit("a commit without tests", ("notes.txt", "no project here\n"));
            string broken = repository.Commit("a run that ends too soon", ("notes.txt", "it breaks off\n"));
            string silent = repository.Commit("a commit that says nothing", ("notes.txt", "nothing to test\n"));
            string passing = repository.Commit("the third", ("notes.txt", "it passes and leaves a file\n"));
            string unsaid = repository.Commit("a failure that the end keeps quiet about", ("notes.txt", "it fails and ends well\n"));
            string trees = Path.Combine(_scratch, "trees");

            (int exitCode, string output) = _python.Run(
                repository.Folder,
                StandInForDotnet.Copy(_scratch, CheckEachCommit, "RUNS = 3\n" + Dotnet),
                "--at-once", "3", trees, failing, without, "no-such-commit", passing, broken, silent, unsaid);

            Assert.True(exitCode == 1, output);
            string Log(string commit) => Path.Combine(trees, commit + ".log");
            string stays = Path.Combine(trees, "c4");
            Assert.Equal(
                new[]
                {
                    failing + " a failure | N s | Failed!  - one",
                    "        Failed A.Test [1 ms]",
                    "        the whole output: " + Log(failing),
                    without + " a commit without tests | N s | NO TEST RUN: MSBUILD : error MSB1003: Specify a project or solution file.",
                    "        the whole output: " + Log(without),
                    "no-such-commit | NO SUCH COMMIT",
                    passing + " the third | N s | Passed!  - " + passing + " in c4",
                    "        " + stays + " could not be removed whole. Remove it by hand.",
                    broken + " a run that ends too soon | N s | NOT PASSED: no test failed, and dotnet ended with 1",
                    "        the whole output: " + Log(broken),
                    silent + " a commit that says nothing | N s | NO TEST RUN: ",
                    "        the whole output: " + Log(silent),
                    unsaid + " a failure that the end keeps quiet about | N s | Failed!  - one",
                    "        Failed A.Test [1 ms]",
                    "        the whole output: " + Log(unsaid),
                    "6 of 7 commits did not pass, in N s",
                },
                Regex.Replace(output, @"\b\d+ s\b", "N s").Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries));
            Assert.Equal("  Failed A.Test [1 ms]\nFailed!  - one\nPassed!  - another project\n", File.ReadAllText(Log(failing)));
            Assert.Equal(new[] { Log(failing), Log(without), Log(broken), Log(silent), Log(unsaid), stays }.OrderBy(log => log, StringComparer.Ordinal), Directory.GetFileSystemEntries(trees).OrderBy(log => log, StringComparer.Ordinal));
        }

        /// <summary>A run takes away the clones that it made itself. What has such a name before it is somebody's own.</summary>
        [Fact]
        public void The_check_of_each_commit_checks_nothing_where_something_has_a_clones_name_already_and_it_stays()
        {
            var repository = new SmallRepository(Path.Combine(_scratch, "repository"));
            string commit = repository.Commit("the first", ("notes.txt", "it passes\n"));
            string kept = Write("trees/c1/kept.txt", "somebody's own\n");

            (int exitCode, string output) = _python.Run(
                repository.Folder, StandInForDotnet.Copy(_scratch, CheckEachCommit, "RUNS = 1\n" + Dotnet), Path.Combine(_scratch, "trees"), commit);

            Assert.NotEqual(0, exitCode);
            Assert.StartsWith("Refused: the names of the clones", output);
            Assert.Contains(Path.GetDirectoryName(kept)! + ".", output);
            Assert.True(File.Exists(kept), "The script took away what it did not make.");
        }

        /// <summary>
        /// Two runs in one scratch folder can both find a name free at the same moment. The one that
        /// comes second with its clone does not check its commit, and takes nothing of the other's away.
        /// </summary>
        [Fact]
        public void The_check_of_each_commit_leaves_a_clone_alone_that_another_run_made_a_moment_before()
        {
            var repository = new SmallRepository(Path.Combine(_scratch, "repository"));
            string commit = repository.Commit("the first", ("notes.txt", "it passes\n"));
            string trees = Path.Combine(_scratch, "trees");

            (int exitCode, string output) = _python.Run(
                repository.Folder, StandInForDotnet.Copy(_scratch, CheckEachCommit, "RUNS = 1\n" + Dotnet + StandInForDotnet.AnotherRunIsFaster), trees, commit);

            Assert.True(exitCode == 1, output);
            Assert.StartsWith(commit + " the first | NO CHECKOUT: ", output);
            Assert.True(File.Exists(Path.Combine(trees, "c1", "kept.txt")), "The script took away what it did not make.");
        }

        /// <summary>A switch with a slip in it stops the script, and does not become the name of the scratch folder.</summary>
        [Theory]
        [InlineData("--at-onse", "2")]
        [InlineData("--at-once", "0")]
        [InlineData("--at-once", "two")]
        public void The_check_of_each_commit_refuses_a_switch_that_it_does_not_understand(string name, string number)
        {
            string trees = Path.Combine(_scratch, "trees");

            (int exitCode, string output) = _python.Run(_scratch, CheckEachCommit, name, number, trees, "HEAD");

            Assert.NotEqual(0, exitCode);
            Assert.Contains("--at-on", output);
            Assert.Empty(Directory.GetFileSystemEntries(_scratch));
        }
    }
}
