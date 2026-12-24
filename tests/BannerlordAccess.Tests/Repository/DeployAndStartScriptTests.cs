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
    /// <c>tools/deploy-and-start.ps1</c> puts the build into the game and makes the one check
    /// start (round 169). Here it runs beside stand-ins for the two scripts it starts, which
    /// write down how they were called and end as the test tells them: nothing is built, and
    /// no game is started. One PowerShell process runs all the cases, once for the class.
    /// </summary>
    public sealed class DeployAndStartScriptTests : IClassFixture<DeployAndStartScriptTests.Runs>
    {
        private readonly Runs _runs;

        public DeployAndStartScriptTests(Runs runs) => _runs = runs;

        /// <summary>What one run of the script left behind.</summary>
        public sealed class Run
        {
            internal Run(string exit, string[] said, string[] calls, string[] files, string leftBehind)
            {
                Exit = exit;
                Said = said;
                Calls = calls;
                Files = files;
                LeftBehind = leftBehind;
            }

            /// <summary>"0", "1", or "thrown" where the script refused before it did anything.</summary>
            internal string Exit { get; }

            internal string[] Said { get; }

            /// <summary>How the stand-ins were called, in order: the script's name and its arguments.</summary>
            internal string[] Calls { get; }

            /// <summary>The names of the files in the folder named with -Out, sorted.</summary>
            internal string[] Files { get; }

            /// <summary>
            /// "True" where the program that the deploy's stand-in left behind still ran as the
            /// script ended, "False" where it was gone by then, and empty where none was left.
            /// </summary>
            internal string LeftBehind { get; }

            public override string ToString() =>
                "exit " + Exit + "; calls: " + string.Join(" / ", Calls) + "; files: " + string.Join(", ", Files)
                + "; left behind and still there: " + LeftBehind + "; it said:\n" + string.Join("\n", Said);
        }

        /// <summary>The cases, each run once.</summary>
        public sealed class Runs
        {
            /// <summary>A game's folder with what a path can hold: spaces, an ampersand, and a backslash at its end.</summary>
            internal const string GamesFolder = @"X:\Steam Library\Mount & Blade II\";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly Dictionary<string, Run> _runs = new Dictionary<string, Run>();

            public Runs()
            {
                using var scratch = new ManyScriptsFolder("deploy-and-start");
                File.Copy(Path.Combine(Root, "tools", "deploy-and-start.ps1"), scratch.File("repository", "tools", "deploy-and-start.ps1"));
                File.WriteAllText(scratch.File("repository", "tools", "deploy.ps1"), DeployStandIn, new UTF8Encoding(false));
                File.WriteAllText(scratch.File("repository", "tools", "smoke-start.ps1"), StartStandIn, new UTF8Encoding(false));

                // name | the deploy's exit | the starts' exits, in order | the folder for -Out, below the scratch folder | further arguments
                string[] cases =
                {
                    "all passes|0,loud|0|kept\\all passes|GameDir=" + GamesFolder,
                    "the deploy fails|1|0|kept\\the deploy fails|",
                    "the start fails|0|1,0,0|kept\\the start fails|",
                    "the deploy leaves a program behind|0,stays|0|kept\\a program behind|",
                    "a folder in the repository|0|0|repository\\kept|",
                };
                string listed = scratch.File("cases.txt");
                File.WriteAllLines(listed, cases, new UTF8Encoding(false));
                string driver = scratch.File("run-all.ps1");
                File.WriteAllText(driver, Driver, new UTF8Encoding(false));

                var info = new ProcessStartInfo(
                    "powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"& $env:BLA_DRIVER; exit $LASTEXITCODE\"");

                // Through the environment, which is Unicode: a command line would be read in a code page on the way.
                info.EnvironmentVariables["BLA_DRIVER"] = driver;
                info.EnvironmentVariables["BLA_SCRATCH"] = scratch.Path;
                info.EnvironmentVariables["BLA_CASES"] = listed;
                (int exitCode, string output) = OtherProcess.Run(info, 240000, "The script that deploys and makes the check start, beside stand-ins");
                if (exitCode != 0)
                {
                    throw new InvalidOperationException("The script that runs the cases one after another did not get through. It said: " + output);
                }

                var said = new List<string>();
                foreach (string line in output.Replace("\r\n", "\n").Split('\n'))
                {
                    if (!line.StartsWith(Mark, StringComparison.Ordinal))
                    {
                        said.Add(line);
                        continue;
                    }

                    string[] parts = line.Substring(Mark.Length).Split('|');
                    string name = parts[0];
                    string calls = scratch.File("calls", name + ".txt");
                    string kept = Path.Combine(scratch.Path, parts[2]);
                    _runs.Add(name, new Run(
                        parts[1],
                        said.ToArray(),
                        File.Exists(calls) ? File.ReadAllLines(calls) : Array.Empty<string>(),
                        Directory.Exists(kept) ? Directory.GetFiles(kept).Select(Path.GetFileName).OrderBy(file => file, StringComparer.Ordinal).ToArray()! : Array.Empty<string>(),
                        parts[3]));
                    said.Clear();
                }
            }

            internal Run this[string name] => _runs[name];

            private const string Mark = "== ran: ";

            /// <summary>
            /// Writes down how it was called, says a word, and ends as the case tells it. "loud":
            /// with a line on the error stream. "stays": it leaves a program behind that goes on
            /// for two minutes and holds what the stand-in held, as a build can leave a server.
            /// </summary>
            private const string DeployStandIn = @"param([string]$GameDir, [string]$Configuration)
Add-Content -LiteralPath $env:BLA_CALLS -Value ('deploy' + $(if ($GameDir) { ' -GameDir ' + $GameDir } else { '' })) -Encoding UTF8
Write-Host 'the deploy speaks'
$how = $env:BLA_DEPLOY -split ','
if ($how -contains 'loud') { [Console]::Error.WriteLine('the deploy complains') }
if ($how -contains 'stays') {
    $behind = Start-Process -FilePath 'powershell.exe' -ArgumentList '-NoProfile -Command Start-Sleep -Seconds 120' -NoNewWindow -PassThru
    Set-Content -LiteralPath ($env:BLA_CALLS + '.behind') -Value $behind.Id -Encoding ASCII
}
exit [int]$how[0]
";

            /// <summary>Writes down how it was called, leaves a log where it is told to, and ends as the case tells it: the first start with the first number, and so on.</summary>
            private const string StartStandIn = @"param([switch]$Options, [switch]$Console, [string]$CopyLogTo, [string]$GameDir)
$asked = @($(if ($Options) { '-Options' }), $(if ($Console) { '-Console' }), $(if ($GameDir) { '-GameDir ' + $GameDir })) | Where-Object { $_ }
$before = @(Get-Content -LiteralPath $env:BLA_CALLS | Where-Object { $_ -like 'start*' }).Count
Add-Content -LiteralPath $env:BLA_CALLS -Value ('start ' + ($asked -join ' ')) -Encoding UTF8
Write-Host ('the start speaks of ' + ($asked -join ' '))
if ($CopyLogTo) { Set-Content -LiteralPath $CopyLogTo -Value 'a log' -Encoding UTF8 }
exit [int](($env:BLA_STARTS -split ',')[$before])
";

            /// <summary>
            /// Runs the script once for each case, in this one process. The script ends with "exit",
            /// which ends only the script here. A program that a stand-in left behind is looked for
            /// as the script ends, and is ended then: it is the test's own.
            /// </summary>
            private const string Driver = @"$ErrorActionPreference = 'Stop'
$script = Join-Path $env:BLA_SCRATCH 'repository\tools\deploy-and-start.ps1'
New-Item -ItemType Directory -Force -Path (Join-Path $env:BLA_SCRATCH 'calls') | Out-Null
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $deploy, $starts, $out, $more = $line -split '\|'
    $env:BLA_CALLS = Join-Path $env:BLA_SCRATCH ('calls\' + $name + '.txt')
    $env:BLA_DEPLOY = $deploy
    $env:BLA_STARTS = $starts
    $arguments = @{ Out = (Join-Path $env:BLA_SCRATCH $out) }
    foreach ($argument in @(""$more"" -split ',' | Where-Object { $_ })) {
        $key, $value = $argument -split '=', 2
        $arguments[$key] = $value
    }
    $code = 'thrown'
    $said = try { & $script @arguments *>&1 | ForEach-Object { ""$_"" }; $code = $LASTEXITCODE } catch { 'THROWN: ' + $_ }
    $said
    $behind = $env:BLA_CALLS + '.behind'
    $there = ''
    if (Test-Path -LiteralPath $behind) {
        $own = Get-Process -Id ([int](Get-Content -LiteralPath $behind)) -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -eq 'powershell' }
        $there = [string][bool]$own
        if ($own) { $own | Stop-Process -Force }
    }
    '== ran: ' + $name + '|' + $code + '|' + $out + '|' + $there
}
exit 0
";
        }

        private Run Of(string name) => _runs[name];

        /// <summary>
        /// The deploy's stand-in also writes a line on its error stream here. A script that stops
        /// at errors is ended by such a line of a program that PowerShell itself redirects, so
        /// the files are written by Windows, and the line is kept beside what was said.
        /// </summary>
        [Fact]
        public void One_start_with_both_checks_follows_the_deploy_and_what_each_said_is_kept_with_the_log()
        {
            Run run = Of("all passes");

            Assert.True(run.Exit == "0", run.ToString());
            Assert.Equal(new[] { "deploy.errors.txt", "deploy.txt", "start.log", "start.txt" }, run.Files);
            Assert.Equal(
                new[]
                {
                    "deploy: exit 0; what it said is in deploy.txt, and its errors in deploy.errors.txt.",
                    "start: exit 0; what it said is in start.txt.",
                    "Result: the build is in the game, and the check start passed.",
                },
                run.Said);
        }

        /// <summary>A path with spaces, an ampersand and a backslash at its end reaches both scripts as it was given.</summary>
        [Fact]
        public void The_games_folder_is_handed_on_to_both_scripts_as_it_was_given()
        {
            Assert.Equal(new[] { "deploy -GameDir " + Runs.GamesFolder, "start -Options -Console -GameDir " + Runs.GamesFolder }, Of("all passes").Calls);
        }

        [Fact]
        public void Where_the_deploy_fails_no_start_is_made()
        {
            Run run = Of("the deploy fails");

            Assert.True(run.Exit == "1", run.ToString());
            Assert.Equal(new[] { "deploy" }, run.Calls);
            Assert.Equal(
                new[] { "deploy: exit 1; what it said is in deploy.txt.", "Result: the build was NOT put into the game, and no start was made." },
                run.Said);
        }

        /// <summary>
        /// A build leaves the compiler's server behind, and that stays for ten minutes where
        /// nothing asks it again. The script goes on when the deploy itself has ended: here the
        /// program that the deploy left behind still runs as the script ends (round 169).
        /// </summary>
        [Fact]
        public void The_start_follows_when_the_deploy_has_ended_though_a_program_it_started_stays_behind()
        {
            Run run = Of("the deploy leaves a program behind");

            Assert.True(run.Exit == "0", run.ToString());
            Assert.Equal(new[] { "deploy", "start -Options -Console" }, run.Calls);
            Assert.True(run.LeftBehind == "True", run.ToString());
            Assert.Equal("Result: the build is in the game, and the check start passed.", run.Said.Last());
        }

        /// <summary>The two starts afterwards are a diagnosis. Both pass here, and the result stays as it was.</summary>
        [Fact]
        public void Where_the_start_fails_each_check_gets_a_start_of_its_own_and_the_result_stays_not_passed()
        {
            Run run = Of("the start fails");

            Assert.True(run.Exit == "1", run.ToString());
            Assert.Equal(new[] { "deploy", "start -Options -Console", "start -Options", "start -Console" }, run.Calls);
            Assert.Equal(
                new[] { "deploy.txt", "start-Console.log", "start-Console.txt", "start-Options.log", "start-Options.txt", "start.log", "start.txt" },
                run.Files);
            Assert.Equal(
                new[]
                {
                    "deploy: exit 0; what it said is in deploy.txt.",
                    "start: exit 1; what it said is in start.txt.",
                    "The check start did not pass. Each check now gets a start of its own, to show which one fails by itself. The result stays as it is.",
                    "start-Options: exit 0; what it said is in start-Options.txt.",
                    "start-Console: exit 0; what it said is in start-Console.txt.",
                    "Result: the check start did NOT pass.",
                },
                run.Said);
        }

        [Fact]
        public void A_folder_inside_the_repository_is_refused_before_anything_is_done()
        {
            Run run = Of("a folder in the repository");

            Assert.True(run.Exit == "thrown", run.ToString());
            Assert.Equal(new[] { "THROWN: Name a folder outside the repository with -Out: a log is never committed." }, run.Said);
            Assert.Empty(run.Calls);
            Assert.Empty(run.Files);
        }
    }
}
