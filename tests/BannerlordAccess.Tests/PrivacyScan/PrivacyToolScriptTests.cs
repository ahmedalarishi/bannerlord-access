using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The scripts that start the privacy tool know whether it ran (round 166). A scan once ended
    /// after a second with the exit code 0 and without a word, and its program ran on unheard:
    /// Windows PowerShell had not waited for it, and the exit code that was read was the build's.
    /// Whoever goes by that exit code takes a repository for clean that nobody looked at.
    ///
    /// The shell does the same at every start with a program that has windows, so that is what
    /// stands in here for the rare moment in which it takes the tool for one.
    ///
    /// The scan's own script takes no word it was not asked for (round 113). One PowerShell process
    /// runs all the cases, once for the class.
    /// </summary>
    public sealed class PrivacyToolScriptTests : IClassFixture<PrivacyToolScriptTests.Runs>
    {
        private static readonly string Tools = Path.Combine(RepositoryTree.Root, "tools");

        private readonly Runs _runs;

        public PrivacyToolScriptTests(Runs runs) => _runs = runs;

        /// <summary>The cases, each run once.</summary>
        public sealed class Runs
        {
            internal const string WithWindows = "a program that has windows";
            internal const string EndsWith = "a program that ends with ";
            internal const string SecondFile = "a second file after Built";
            internal const string LeftBehind = "a turn that was left behind";
            internal const string TurnOfAnother = "a turn that somebody else has";

            private const string Mark = "== ended: ";

            /// <summary>
            /// Loads the functions, as the tool's own scripts do, and runs the words of each case as
            /// such a script would. An earlier program has always ended with 0. What a case says is
            /// not taken in here: a program's words go where the script's own go. An error is named
            /// as well, by the name that the shell gives it in every language.
            /// </summary>
            private const string Driver = @"$ErrorActionPreference = 'Stop'
. $env:BLA_FUNCTIONS
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $words = $line -split '\|', 2
    $global:LASTEXITCODE = 0
    $ended = 'thrown'
    try { & ([scriptblock]::Create($words)); $ended = $LASTEXITCODE } catch { 'THROWN: ' + $_; 'ERROR: ' + $_.FullyQualifiedErrorId }
    '== ended: ' + $name + '|' + $ended
}
exit 0
";

            private readonly Dictionary<string, ScriptDriver.Start> _ended;

            public Runs()
            {
                using var scratch = new ManyScriptsFolder("privacy-tool-scripts");
                string system = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string first = scratch.File("one.exe");
                string second = scratch.File("two.zip");
                File.WriteAllText(first, "the first built file");
                File.WriteAllText(second, TheSecondFile);
                string asks = scratch.File("asks");
                string done = scratch.File("done");
                string left = "BannerlordAccess.Test." + Guid.NewGuid().ToString("N");
                string held = "BannerlordAccess.Test." + Guid.NewGuid().ToString("N");

                var cases = new List<string>
                {
                    WithWindows + "|Invoke-ToItsEnd -Program " + Quoted(Path.Combine(system, "rundll32.exe")),
                    SecondFile + "|& " + Quoted(Path.Combine(Tools, "privacy-scan.ps1")) + " -NoHistory -Built " + Quoted(first + ",") + " " + Quoted(second),
                    LeftBehind + "|Invoke-InTurn -Name " + Quoted(left) + " -Do { 'its turn' }",
                };
                cases.AddRange(new[] { 0, 1, 2 }.Select(own =>
                    EndsWith + own + "|Invoke-ToItsEnd -Program " + Quoted(Path.Combine(system, "cmd.exe")) + " -Arguments @('/c', 'echo Result: as it is & exit " + own + "')"));

                // The last of them: it waits until the turn is given back below.
                cases.Add(TurnOfAnother + "|Set-Content " + Quoted(asks) + " x; Invoke-InTurn -Name " + Quoted(held) + " -Do { Set-Content " + Quoted(done) + " x; 'its turn' }");

                using var turnLeft = new Mutex(false, left);
                var whoLeaves = new Thread(() => turnLeft.WaitOne());
                whoLeaves.Start();
                whoLeaves.Join();

                IReadOnlyList<ScriptDriver.Ended> ended = Array.Empty<ScriptDriver.Ended>();
                Exception? trouble = null;
                using (var turn = new Mutex(true, held))
                {
                    var other = new Thread(() =>
                    {
                        try
                        {
                            ended = ScriptDriver.Run(
                                scratch,
                                "run-all.ps1",
                                Driver,
                                cases,
                                Mark,
                                new Dictionary<string, string> { ["BLA_FUNCTIONS"] = Path.Combine(Tools, "Invoke-PrivacyTool.ps1") },
                                120000,
                                "The functions that start the privacy tool");
                        }
                        catch (Exception exception)
                        {
                            trouble = exception;
                        }
                    });
                    other.Start();
                    SpinWait.SpinUntil(() => File.Exists(asks) || !other.IsAlive, 120000);
                    Waited = !SpinWait.SpinUntil(() => File.Exists(done) || !other.IsAlive, 1500);

                    turn.ReleaseMutex();
                    other.Join();
                }

                if (trouble != null)
                {
                    throw new InvalidOperationException(trouble.Message, trouble);
                }

                _ended = ended.ToDictionary(
                    one => one.Marked.Substring(0, one.Marked.LastIndexOf('|')),
                    one => new ScriptDriver.Start(one.Marked.Substring(one.Marked.LastIndexOf('|') + 1), one.Said));
                SecondFileAfterwards = File.ReadAllText(second);
            }

            internal const string TheSecondFile = "the second built file";

            /// <summary>How the case with this name ended.</summary>
            internal ScriptDriver.Start this[string name] => _ended[name];

            /// <summary>Whether the last case did nothing while the turn was somebody else's.</summary>
            internal bool Waited { get; }

            /// <summary>What the second of the two files after -Built holds when all is over.</summary>
            internal string SecondFileAfterwards { get; }

            /// <summary>A text between single quotes, as PowerShell reads it.</summary>
            private static string Quoted(string text) => "'" + text.Replace("'", "''") + "'";
        }

        [Fact]
        public void A_program_that_was_not_waited_for_is_a_failure_and_says_so()
        {
            ScriptDriver.Start ended = _runs[Runs.WithWindows];

            Assert.True(ended.Exit == ScriptDriver.Start.Thrown, ended.ToString());
            Assert.Contains(ended.Said, line => line.StartsWith("THROWN: rundll32.exe did not run to its end", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void What_a_program_says_and_its_exit_code_are_handed_on(int own)
        {
            ScriptDriver.Start ended = _runs[Runs.EndsWith + own];

            Assert.True(ended.Exit == own.ToString(), ended.ToString());
            Assert.Equal("Result: as it is", Assert.Single(ended.Said).TrimEnd());
        }

        /// <summary>Two scans that are started together each build the tool, into one folder: the second one waits.</summary>
        [Fact]
        public void One_build_waits_for_another()
        {
            ScriptDriver.Start ended = _runs[Runs.TurnOfAnother];

            Assert.True(ended.Exit == "0", ended.ToString());
            Assert.Equal(new[] { "its turn" }, ended.Said);
            Assert.True(_runs.Waited, "It did not wait for its turn.");
        }

        /// <summary>A build that was ended in the middle leaves its turn behind, and nobody waits for it for good.</summary>
        [Fact]
        public void A_turn_that_was_left_behind_is_taken()
        {
            ScriptDriver.Start ended = _runs[Runs.LeftBehind];

            Assert.True(ended.Exit == "0", ended.ToString());
            Assert.Equal(new[] { "its turn" }, ended.Said);
        }

        /// <summary>
        /// The build guide once started the scan with two built files after -Built, a comma and a
        /// space between them. Started from a file, the shell does not read that as a list: it handed
        /// the second file's name to the next parameter in line, and that is the file the report is
        /// written to. The scan would have written its report over the release's package. A word that
        /// belongs to no parameter now stops the script before it does anything. The words are handed
        /// on here as the shell does it there: the comma belongs to the first name.
        /// </summary>
        [Fact]
        public void A_second_file_after_Built_stops_the_scan_and_is_not_written_over()
        {
            ScriptDriver.Start ended = _runs[Runs.SecondFile];

            Assert.True(_runs.SecondFileAfterwards == Runs.TheSecondFile, "The second file was written over. " + ended);
            Assert.True(ended.Exit == ScriptDriver.Start.Thrown, ended.ToString());

            // It was the second file's name that stopped it. The shell gives this error another name
            // where there is no script or none it can read.
            Assert.True(ended.Said.Contains("ERROR: PositionalParameterNotFound,privacy-scan.ps1"), "Something else stopped the script: " + ended);

            // The scan itself never ran: its last line is its result.
            Assert.DoesNotContain(ended.Said, line => line.Contains("Result:"));
        }

        /// <summary>Whoever starts the tool does it through the one function: a script with a start of its own would be back at what round 166 found.</summary>
        [Fact]
        public void No_script_starts_the_tool_by_itself()
        {
            List<string> who = Directory.GetFiles(Tools, "*.ps1")
                .Where(path => File.ReadAllText(path).IndexOf("BannerlordAccess.PrivacyScan.exe", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(path => Path.GetFileName(path))
                .ToList();

            Assert.Equal(new[] { "Invoke-PrivacyTool.ps1" }, who);
            foreach (string script in new[] { "privacy-scan.ps1", "privacy-scrub.ps1" })
            {
                string text = File.ReadAllText(Path.Combine(Tools, script)).Replace("\r\n", "\n");
                Assert.EndsWith("\nInvoke-PrivacyTool -Arguments $arguments\nexit $LASTEXITCODE\n", text);
            }
        }
    }
}
