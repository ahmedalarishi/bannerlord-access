using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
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
    public sealed class DevToolsTests : IDisposable
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-devtools-" + Guid.NewGuid().ToString("N"));

        public DevToolsTests()
        {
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

        private static (int ExitCode, string Output) Python(string workingDirectory, string script, params string[] arguments)
        {
            string line = "-I \"" + RepositoryTree.FullPath(Root, script) + "\""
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
            (int exitCode, string output) = Python(Root, script);

            Assert.NotEqual(0, exitCode);
            Assert.True(output.IndexOf("Usage", StringComparison.OrdinalIgnoreCase) >= 0, script + " said:" + Environment.NewLine + output);
        }

        [Fact]
        public void The_list_of_a_folder_names_each_file_with_what_it_says_it_is()
        {
            Write("code/Alpha.cs", "namespace X\n{\n    /// <summary>The first thing, for a test.</summary>\n    public class Alpha { }\n}\n");
            Write("code/Beta.cs", "namespace X\n{\n    /// <summary>The second thing.</summary>\n    internal static class Beta { }\n}\n");

            (int exitCode, string output) = Python(Root, "tools/dev/list-files.py", Path.Combine(_scratch, "code"));

            Assert.Equal(0, exitCode);
            Assert.Contains("Alpha.cs: The first thing, for a test.", output);
            Assert.Contains("Beta.cs: The second thing.", output);
        }

        [Fact]
        public void The_game_key_reads_list_each_read_of_a_game_key_or_a_hot_key_with_where_it_stands()
        {
            Write(
                "decompiled/Views/CheerView.cs",
                "class CheerView\n{\n    void Tick()\n    {\n        if (input.IsGameKeyDown(31))\n        {\n        }\n        if (input.IsHotKeyReleased(\"Copy\"))\n        {\n        }\n    }\n}\n");
            Write("decompiled/InputSystem/InputContext.cs", "class InputContext\n{\n    bool Down() => IsGameKeyDown(0);\n}\n");
            string list = Path.Combine(_scratch, "reads.tsv");

            (int exitCode, string output) = Python(Root, "tools/dev/game-key-reads.py", Path.Combine(_scratch, "decompiled"), list);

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

            (int exitCode, string output) = Python(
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
            (int ExitCode, string Output) In(string language) => Python(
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

            (int exitCode, string output) = Python(Root, "tools/dev/test-times.py", results);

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

            (int exitCode, string output) = Python(Root, "tools/dev/coverage-summary.py", coverage);

            Assert.Equal(0, exitCode);
            Assert.Contains("=== the mod's library by folder", output);
            Assert.Matches(@"Audio\s+1 files\s+2 /\s+4\s+50\.0%", output);
            Assert.Matches(@"2 not run of\s+4\s+50\.0% run\s+Audio/Cue\.cs", output);
        }

        [Fact]
        public void The_break_runner_refuses_the_repository_it_lives_in_and_a_folder_that_is_no_checkout()
        {
            string breaks = Write("breaks.py", "MUTATIONS = []\n");

            (int ownCode, string own) = Python(Root, "tools/dev/break-on-purpose.py", Root, breaks);
            (int plainCode, string plain) = Python(Root, "tools/dev/break-on-purpose.py", _scratch, breaks);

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
            string clone = Path.Combine(_scratch, "clone");
            Directory.CreateDirectory(Path.Combine(clone, ".git"));
            File.WriteAllText(Path.Combine(clone, "Rule.cs"), "the rule\n");
            string breaks = Write("breaks.py", "MUTATIONS = [(\"a pace of \\u221e\", \"Rule.cs\", \"a text that is not there\", \"\", \"NoTests\")]\n");

            (int exitCode, string output) = Python(Root, "tools/dev/break-on-purpose.py", clone, breaks);

            Assert.True(exitCode == 0, output);
            Assert.Contains("NOT APPLIED", output);
            Assert.Contains("--- 1 mutations, 0 caught", output);
        }

        [Fact]
        public void The_check_of_each_commit_says_when_a_commit_did_not_pass_and_how_long_it_took()
        {
            string repository = Path.Combine(_scratch, "repository");
            Directory.CreateDirectory(repository);
            var git = new GitRepository(repository);
            git.Run("init", "-q", "-b", "main");
            git.Run("config", "user.name", "Scratch Dev");
            git.Run("config", "user.email", "scratch@users.noreply.github.com");
            git.Run("config", "commit.gpgsign", "false");
            File.WriteAllText(Path.Combine(repository, "notes.txt"), "no project here\n");
            git.Run("add", "-A");
            git.Run("commit", "-q", "-m", "a commit without tests");
            string commit = git.Run("rev-parse", "--short", "HEAD").Trim();

            (int exitCode, string output) = Python(repository, "tools/dev/check-each-commit.py", Path.Combine(_scratch, "trees"), commit);

            Assert.Equal(1, exitCode);
            Assert.Matches(commit + @" a commit without tests \| \d+ s \| NO TEST RUN", output);
            Assert.Contains("1 of 1 commits did not pass", output);
        }
    }
}
