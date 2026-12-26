using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// <c>tools/deploy-and-start.ps1</c> puts the build into the game and makes the one check
    /// start (round 169). Here it runs beside stand-ins for the two scripts it starts, which
    /// write down how they were called: nothing is built, and no game is started. In one case
    /// Windows starts them, as it does for a person. In all others a function stands in Windows'
    /// place, takes the same line, and ends as the case tells it. One PowerShell process runs all
    /// the cases, once for the class.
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

            /// <summary>The files in the folder named with -Out as the run ended, sorted. One in a folder below has that folder's name before its own.</summary>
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
            internal const string GamesFolder = @"X:\Example\Mount & Blade II\";

            /// <summary>Files that lie in a folder for -Out before the first run, and are not the script's. Each name is close to one that it writes.</summary>
            internal static readonly string[] OfTheCallers = { "deploy.log", "older\\start.log", "restart.txt", "start-Quiz.txt", "start.log.txt" };

            private static readonly string Root = RepositoryTree.Root;

            private readonly Dictionary<string, Run> _runs = new Dictionary<string, Run>();

            public Runs()
            {
                using var scratch = new ManyScriptsFolder("deploy-and-start");
                File.Copy(Path.Combine(Root, "tools", "deploy-and-start.ps1"), scratch.File("repository", "tools", "deploy-and-start.ps1"));
                File.WriteAllText(scratch.File("repository", "tools", "deploy.ps1"), DeployStandIn, new UTF8Encoding(false));
                File.WriteAllText(scratch.File("repository", "tools", "smoke-start.ps1"), StartStandIn, new UTF8Encoding(false));
                foreach (string name in OfTheCallers)
                {
                    File.WriteAllText(scratch.File("kept", "twice", name), "the caller's own");
                }

                // Two folders to stand in. Neither is empty: something may clear such a one out of the temp folder.
                File.WriteAllText(scratch.File("stands here", "a file"), string.Empty);
                File.WriteAllText(scratch.File("began here", "a file"), string.Empty);

                // name | the deploy's exit | the starts' exits, in order | -Out, with SCRATCH for the scratch folder | further arguments
                // | a file in that folder that another program holds open | where the caller stands, below the scratch folder
                // Windows starts the two scripts in the first case alone, and they end there as their stand-ins do.
                string[] cases =
                {
                    "as Windows starts them|0|7|SCRATCH\\kept\\by Windows|GameDir=" + GamesFolder + "||",
                    "all passes|0+loud|0|SCRATCH\\kept\\all passes|||",
                    "the deploy fails|1|0|SCRATCH\\kept\\the deploy fails|||",
                    "a check of the start fails|0|" + CheckStartScript.ACheckFailed + ",0,0|SCRATCH\\kept\\a check fails|||",
                    "the start fails, and none of its checks|0|1|SCRATCH\\kept\\the start fails|||",
                    "a folder in the repository|0|0|SCRATCH\\repository\\kept|||",
                    "every file is written|0+loud|" + CheckStartScript.ACheckFailed + "+loud,0+loud,0+loud|SCRATCH\\kept\\twice|||",
                    "the next run ends with the deploy|1|0|SCRATCH\\kept\\twice|||",
                    "an older run's file is held|0|0|SCRATCH\\kept\\held||start.log|",
                    "a folder from where the caller stands|0|0|kept\\from here|||stands here",
                    "a folder in the repository, from where the caller stands|0|0|..\\kept|||repository\\tools",
                };
                foreach (ScriptDriver.Ended one in ScriptDriver.Run(
                    scratch,
                    "run-all.ps1",
                    Driver,
                    cases,
                    Mark,
                    new Dictionary<string, string> { ["BLA_SCRATCH"] = scratch.Path },
                    240000,
                    "The script that deploys and makes the check start, beside stand-ins"))
                {
                    string[] parts = one.Marked.Split('|');
                    string name = parts[0];
                    string calls = scratch.File("calls", name + ".txt");
                    _runs.Add(name, new Run(
                        parts[1],
                        one.Said,
                        File.Exists(calls) ? File.ReadAllLines(calls) : Array.Empty<string>(),
                        Sorted(parts[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)),
                        parts[3]));
                }
            }

            internal Run this[string name] => _runs[name];

            internal static string[] Sorted(IEnumerable<string> files) => files.OrderBy(file => file, StringComparer.Ordinal).ToArray();

            private const string Mark = "== ran: ";

            /// <summary>
            /// Writes down how it was called, says a word, and leaves a program behind that goes on
            /// for two minutes and holds what the stand-in held, as a build can leave a server.
            /// </summary>
            private const string DeployStandIn = @"param([string]$GameDir)
Add-Content -LiteralPath $env:BLA_CALLS -Value ('deploy -GameDir ' + $GameDir) -Encoding UTF8
Write-Host 'the deploy speaks'
$behind = Start-Process -FilePath 'ping.exe' -ArgumentList '-n 120 localhost' -NoNewWindow -PassThru
Set-Content -LiteralPath ($env:BLA_CALLS + '.behind') -Value $behind.Id -Encoding ASCII
exit 0
";

            /// <summary>
            /// Writes down how it was called, says a word on either stream, leaves a log where it is
            /// told to, and ends with a number that nothing but the script itself would give.
            /// </summary>
            private const string StartStandIn = @"param([switch]$Options, [switch]$Console, [string]$CopyLogTo, [string]$GameDir)
$asked = @($(if ($Options) { '-Options' }), $(if ($Console) { '-Console' })) | Where-Object { $_ }
Add-Content -LiteralPath $env:BLA_CALLS -Value ('start ' + ($asked -join ' ') + ' -GameDir ' + $GameDir) -Encoding UTF8
Write-Host 'the start speaks'
[Console]::Error.WriteLine('the start complains')
Set-Content -LiteralPath $CopyLogTo -Value 'a log' -Encoding UTF8
exit 7
";

            /// <summary>
            /// Runs the script once for each case, in this one process. The script ends with "exit",
            /// which ends only the script here. A program that a stand-in left behind is looked for
            /// as the script ends, and is ended then: it is the test's own. The scratch folder's path
            /// is written as "SCRATCH", so nothing goes through a code page on its way back. The
            /// process itself began in another folder than the one the caller stands in, as a
            /// PowerShell window does in which somebody went elsewhere.
            ///
            /// PowerShell takes a function before a command of the same name. So from the second case
            /// on the script asks the function here where it means Windows. It knows one line alone,
            /// the one that a script is started with, and writes what the two scripts would have
            /// written. "loud", behind a number: with a line on the error stream.
            /// </summary>
            private const string Driver = @"$ErrorActionPreference = 'Stop'
$script = Join-Path $env:BLA_SCRATCH 'repository\tools\deploy-and-start.ps1'
New-Item -ItemType Directory -Force -Path (Join-Path $env:BLA_SCRATCH 'calls') | Out-Null
[System.Environment]::CurrentDirectory = Join-Path $env:BLA_SCRATCH 'began here'
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $deploy, $starts, $out, $more, $holds, $stands = $line -split '\|'
    Set-Location -LiteralPath (Join-Path $env:BLA_SCRATCH $stands)
    $env:BLA_CALLS = Join-Path $env:BLA_SCRATCH ('calls\' + $name + '.txt')
    $env:BLA_DEPLOY = $deploy
    $env:BLA_STARTS = $starts
    $arguments = @{ Out = $out.Replace('SCRATCH', $env:BLA_SCRATCH) }
    $kept = [System.IO.Path]::GetFullPath([System.IO.Path]::Combine((Get-Location).ProviderPath, $arguments.Out))
    foreach ($argument in @(""$more"" -split ',' | Where-Object { $_ })) {
        $key, $value = $argument -split '=', 2
        $arguments[$key] = $value
    }
    $held = $null
    if ($holds) {
        New-Item -ItemType Directory -Force -Path $kept | Out-Null
        $held = [System.IO.File]::Open((Join-Path $kept $holds), 'Create', 'ReadWrite', 'ReadWrite')
    }
    $code = 'thrown'
    $said = try { & $script @arguments *>&1 | ForEach-Object { ""$_"" }; $code = $LASTEXITCODE } catch { 'THROWN: ' + $_ } finally { if ($held) { $held.Dispose() } }
    $said | ForEach-Object { $_.Replace($env:BLA_SCRATCH, 'SCRATCH') }
    $files = if (Test-Path -LiteralPath $kept) { @(Get-ChildItem -LiteralPath $kept -Recurse -File | ForEach-Object { $_.FullName.Substring($kept.Length + 1) }) -join ',' }
    $behind = $env:BLA_CALLS + '.behind'
    $there = ''
    if (Test-Path -LiteralPath $behind) {
        $own = Get-Process -Id ([int](Get-Content -LiteralPath $behind)) -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -eq 'ping' }
        $there = [string][bool]$own
        if ($own) { $own | Stop-Process -Force; $own.WaitForExit() }
    }
    '== ran: ' + $name + '|' + $code + '|' + $files + '|' + $there

    function Start-Process([string]$FilePath, [string[]]$ArgumentList, [switch]$NoNewWindow, [switch]$PassThru, [string]$RedirectStandardOutput, [string]$RedirectStandardError) {
        $line = $FilePath + ' ' + ($ArgumentList -join ' ')
        if (-not ($NoNewWindow -and $PassThru) -or $line -cnotmatch '^powershell\.exe -NoProfile -ExecutionPolicy Bypass -File ""[^""]+\\repository\\tools\\(deploy|smoke-start)\.ps1""((?: -\w+)*?)(?: -CopyLogTo ""([^""]+)"")?$') {
            throw ""Nothing is known here that is started so: $line""
        }
        $step, $asked, $log = $Matches[1], $Matches[2], $Matches[3]
        $before = @(Get-Content -LiteralPath $env:BLA_CALLS -ErrorAction SilentlyContinue | Where-Object { $_ -like 'start*' }).Count
        Add-Content -LiteralPath $env:BLA_CALLS -Value (($step -replace '^smoke-', '') + $asked) -Encoding UTF8
        $exit, $loud = $(if ($step -eq 'deploy') { $env:BLA_DEPLOY } else { ($env:BLA_STARTS -split ',')[$before] }) -split '\+'
        [System.IO.File]::WriteAllText($RedirectStandardOutput, 'it speaks')
        [System.IO.File]::WriteAllText($RedirectStandardError, $(if ($loud) { 'it complains' }))
        if ($log) { [System.IO.File]::WriteAllText($log, 'a log') }
        return [pscustomobject]@{ Handle = 1; ExitCode = [int]$exit } | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { } -PassThru
    }
}
exit 0
";
        }

        private Run Of(string name) => _runs[name];

        /// <summary>
        /// Windows starts the two scripts here, and what comes back is theirs: the numbers they end
        /// with, and what they said. The start's stand-in also writes a line on its error stream. A
        /// script that stops at errors is ended by such a line of a program that PowerShell itself
        /// redirects, so the files are written by Windows, and the line is kept beside what was said.
        /// </summary>
        [Fact]
        public void Each_script_is_started_as_a_person_starts_it_and_what_it_says_and_ends_with_is_its_own()
        {
            Run run = Of("as Windows starts them");

            Assert.True(run.Exit == "1", run.ToString());
            Assert.Equal(
                new[]
                {
                    "deploy: exit 0; what it said is in deploy.txt.",
                    "start: exit 7; what it said is in start.txt, and its errors in start.errors.txt.",
                    "The start failed for something else than its two checks. What it said names the cause, and no further start is made.",
                    "Result: the check start did NOT pass. The files are in SCRATCH\\kept\\by Windows",
                },
                run.Said.Skip(1));
        }

        /// <summary>A path with spaces, an ampersand and a backslash at its end reaches both scripts as it was given.</summary>
        [Fact]
        public void The_games_folder_is_handed_on_to_both_scripts_as_it_was_given()
        {
            Assert.Equal(new[] { "deploy -GameDir " + Runs.GamesFolder, "start -Options -Console -GameDir " + Runs.GamesFolder }, Of("as Windows starts them").Calls);
        }

        /// <summary>
        /// A build leaves the compiler's server behind, and that stays for ten minutes where
        /// nothing asks it again. The script goes on when the deploy itself has ended: here the
        /// program that the deploy left behind still runs as the script ends (round 169). It holds
        /// the deploy's file of errors, which is empty: that one stays, and the script says so.
        /// </summary>
        [Fact]
        public void The_start_follows_when_the_deploy_has_ended_though_a_program_it_started_stays_behind()
        {
            Run run = Of("as Windows starts them");

            Assert.Equal(2, run.Calls.Length);
            Assert.True(run.LeftBehind == "True", run.ToString());
            Assert.Equal(new[] { "deploy.errors.txt", "deploy.txt", "start.errors.txt", "start.log", "start.txt" }, run.Files);
            Assert.StartsWith("deploy.errors.txt is empty and could not be taken away: ", run.Said.First());
        }

        [Fact]
        public void One_start_with_both_checks_follows_the_deploy_and_what_each_said_is_kept_with_the_log()
        {
            Run run = Of("all passes");

            Assert.True(run.Exit == "0", run.ToString());
            Assert.Equal(new[] { "deploy", "start -Options -Console" }, run.Calls);
            Assert.Equal(new[] { "deploy.errors.txt", "deploy.txt", "start.log", "start.txt" }, run.Files);
            Assert.Equal(
                new[]
                {
                    "deploy: exit 0; what it said is in deploy.txt, and its errors in deploy.errors.txt.",
                    "start: exit 0; what it said is in start.txt.",
                    "Result: the build is in the game, and the check start passed. The files are in SCRATCH\\kept\\all passes",
                },
                run.Said);
        }

        [Fact]
        public void Where_the_deploy_fails_no_start_is_made()
        {
            Run run = Of("the deploy fails");

            Assert.True(run.Exit == "1", run.ToString());
            Assert.Equal(new[] { "deploy" }, run.Calls);
            Assert.Equal(
                new[]
                {
                    "deploy: exit 1; what it said is in deploy.txt.",
                    "Result: the build was NOT put into the game, and no start was made. The files are in SCRATCH\\kept\\the deploy fails",
                },
                run.Said);
        }

        /// <summary>The two starts afterwards are a diagnosis. Both pass here, and the result stays as it was.</summary>
        [Fact]
        public void Where_a_check_of_the_start_fails_each_check_gets_a_start_of_its_own_and_the_result_stays_not_passed()
        {
            Run run = Of("a check of the start fails");

            Assert.True(run.Exit == "1", run.ToString());
            Assert.Equal(new[] { "deploy", "start -Options -Console", "start -Options", "start -Console" }, run.Calls);
            Assert.Equal(
                new[] { "deploy.txt", "start-Console.log", "start-Console.txt", "start-Options.log", "start-Options.txt", "start.log", "start.txt" },
                run.Files);
            Assert.Equal(
                new[]
                {
                    "deploy: exit 0; what it said is in deploy.txt.",
                    "start: exit 2; what it said is in start.txt.",
                    "A check of the start did not pass. Each check now gets a start of its own, to show which one fails by itself. The result stays as it is.",
                    "start-Options: exit 0; what it said is in start-Options.txt.",
                    "start-Console: exit 0; what it said is in start-Console.txt.",
                    "Result: the check start did NOT pass. The files are in SCRATCH\\kept\\a check fails",
                },
                run.Said);
        }

        /// <summary>
        /// A start for one check alone can say nothing of a warning in the log, or of a game that
        /// did not close. The start's exit code says whether a check is the cause.
        /// </summary>
        [Fact]
        public void Where_the_start_fails_for_something_else_than_its_checks_no_further_start_is_made()
        {
            Run run = Of("the start fails, and none of its checks");

            Assert.True(run.Exit == "1", run.ToString());
            Assert.Equal(new[] { "deploy", "start -Options -Console" }, run.Calls);
            Assert.Equal(
                new[]
                {
                    "deploy: exit 0; what it said is in deploy.txt.",
                    "start: exit 1; what it said is in start.txt.",
                    "The start failed for something else than its two checks. What it said names the cause, and no further start is made.",
                    "Result: the check start did NOT pass. The files are in SCRATCH\\kept\\the start fails",
                },
                run.Said);
        }

        /// <summary>
        /// A file of an older run beside this run's would be read as one of them: the log of an
        /// older start where this one left none, or a diagnosis beside a start that passed. So
        /// what the script can write there goes first, by its names. The first run here writes
        /// every one of them, and the next gets no further than the deploy. A file with any other
        /// name is not the script's, and stays through both.
        /// </summary>
        [Fact]
        public void What_an_older_run_left_is_taken_away_before_the_deploy_and_a_file_of_any_other_name_stays()
        {
            string[] everyFile =
            {
                "deploy.txt", "deploy.errors.txt",
                "start.txt", "start.errors.txt", "start.log",
                "start-Options.txt", "start-Options.errors.txt", "start-Options.log",
                "start-Console.txt", "start-Console.errors.txt", "start-Console.log",
            };
            Assert.Equal(Runs.Sorted(everyFile.Concat(Runs.OfTheCallers)), Of("every file is written").Files);
            Assert.Equal(Runs.Sorted(new[] { "deploy.txt" }.Concat(Runs.OfTheCallers)), Of("the next run ends with the deploy").Files);
        }

        /// <summary>A program can hold a file so that Windows does not let it be taken away. The script stops then, names the file, and has done nothing to the game.</summary>
        [Fact]
        public void Where_an_older_runs_file_cannot_be_taken_away_the_script_names_it_and_deploys_nothing()
        {
            Run run = Of("an older run's file is held");

            Assert.True(run.Exit == "thrown", run.ToString());
            string said = Assert.Single(run.Said);
            Assert.StartsWith("THROWN: start.log, which an older run left in SCRATCH\\kept\\held, could not be taken away: ", said);
            Assert.EndsWith(" Nothing was put into the game. Name another folder with -Out.", said);
            Assert.Empty(run.Calls);
        }

        /// <summary>A folder's name counts from where the caller stands, and not from the folder that the PowerShell process began in. The result names it whole.</summary>
        [Fact]
        public void A_folder_that_is_named_from_where_the_caller_stands_lies_there()
        {
            Run run = Of("a folder from where the caller stands");

            Assert.True(run.Exit == "0", run.ToString());
            Assert.Equal(new[] { "deploy.txt", "start.log", "start.txt" }, run.Files);
            Assert.Equal("Result: the build is in the game, and the check start passed. The files are in SCRATCH\\stands here\\kept\\from here", run.Said.Last());
        }

        [Theory]
        [InlineData("a folder in the repository")]
        [InlineData("a folder in the repository, from where the caller stands")]
        public void A_folder_inside_the_repository_is_refused_before_anything_is_done(string name)
        {
            Run run = Of(name);

            Assert.True(run.Exit == "thrown", run.ToString());
            Assert.Equal(new[] { "THROWN: Name a folder outside the repository with -Out: a log is never committed." }, run.Said);
            Assert.Empty(run.Calls);
            Assert.Empty(run.Files);
        }
    }
}
