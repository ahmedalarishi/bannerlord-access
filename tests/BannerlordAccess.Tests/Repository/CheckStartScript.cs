using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Runs the check start's script, <c>tools/smoke-start.ps1</c>, over logs that a test hands
    /// in, with -ReadLog: no game is started, and the script says of each log what it would have
    /// said of the start that wrote it. The script runs from a copy in a folder of the test's
    /// own, beside stand-ins for the scripts that find, start, close and photograph the game:
    /// should the script ever reach for one of them while it only reads a log, the stand-in
    /// refuses, and no test touches the game on the computer it runs on. One PowerShell process
    /// reads all the logs of a call: starting one costs more than reading a log does.
    ///
    /// Two parts are half of what a reading costs: the script that looks for private things, and
    /// PowerShell's own way to the screen. So both have a stand-in as well, except in the logs that
    /// a test hands in to be read as a person's start reads its own.
    /// </summary>
    internal static class CheckStartScript
    {
        /// <summary>What a stand-in says when the script reaches for it.</summary>
        internal const string StandInRefusal = "A test reached for the game:";

        /// <summary>
        /// The code that the script ends with where a check that was asked for did not pass or did
        /// not begin. deploy-and-start.ps1 reads it, and gives each check a start of its own then.
        /// </summary>
        internal const string ACheckFailed = "2";

        /// <summary>What the mod writes as the last thing of its own, when the game lets go of it (SubModule.cs).</summary>
        internal const string LastWords = "Bannerlord Access unloaded.";

        private static readonly string Root = RepositoryTree.Root;

        /// <summary>One log and the switches the script reads it with. An argument that takes a value is written "Name=value".</summary>
        internal sealed class Case
        {
            internal Case(string name, IEnumerable<string>? lines, params string[] arguments)
            {
                Name = name;
                Lines = lines?.ToArray();
                Arguments = arguments;
            }

            internal string Name { get; }

            /// <summary>The log's lines. Null: no file lies where the script is sent.</summary>
            internal string[]? Lines { get; }

            internal string[] Arguments { get; }

            /// <summary>Whether everything is the script's own in this reading: no stand-in looks for private things, and none writes.</summary>
            internal bool IsAsAPersonRunsIt { get; private set; }

            internal Case AsAPersonRunsIt()
            {
                IsAsAPersonRunsIt = true;
                return this;
            }
        }

        /// <summary>What the script said of one log, and how it ended: its exit code, or "thrown" where it refused before it read anything.</summary>
        internal sealed class Reading
        {
            internal Reading(string exit, string[] said)
            {
                Exit = exit;
                Said = said;
            }

            internal string Exit { get; }

            internal string[] Said { get; }

            /// <summary>For a failing assert: everything the script said.</summary>
            public override string ToString() => "exit " + Exit + "; it said:\n" + string.Join("\n", Said);
        }

        /// <summary>A line as the mod's log file has it (Services\FileLogSink.cs), at a made-up time.</summary>
        internal static string Line(LogLevel level, string message) => $"{Time} [{level,-7}] {message}";

        private const string Time = "2026-01-01 10:00:00.000";

        /// <summary>How a line of the log begins that the script prints.</summary>
        internal const string Printed = "  " + Time;

        /// <summary>Reads every case in one PowerShell process. The readings come back by the cases' names.</summary>
        internal static IReadOnlyDictionary<string, Reading> Read(params Case[] cases)
        {
            using var scratch = new ManyScriptsFolder("check-start");
            foreach (string script in new[] { "smoke-start.ps1", "log-privacy.ps1" })
            {
                File.Copy(Path.Combine(Root, "tools", script), scratch.File("tools", script));
            }

            foreach (string script in new[] { "Find-Bannerlord.ps1", "run-bannerlord.ps1", "Close-Bannerlord.ps1", "game-files.ps1" })
            {
                File.WriteAllText(scratch.File("tools", script), "throw '" + StandInRefusal + " " + script + "'\n", new UTF8Encoding(false));
            }

            var list = new List<string>();
            foreach (Case one in cases)
            {
                // By its number: a case's name can hold what the name of a file cannot.
                string log = scratch.File("logs", list.Count + ".log");
                if (one.Lines != null)
                {
                    File.WriteAllLines(log, one.Lines, new UTF8Encoding(false));
                }

                list.Add(one.Name + "|" + log + "|" + string.Join(",", one.Arguments) + "|" + (one.IsAsAPersonRunsIt ? "whole" : string.Empty));
            }

            var readings = new Dictionary<string, Reading>();
            foreach (ScriptDriver.Ended one in ScriptDriver.Run(
                scratch,
                "read-all.ps1",
                Driver,
                list,
                Mark,
                new Dictionary<string, string> { ["BLA_SCRIPT"] = scratch.File("tools", "smoke-start.ps1") },
                120000,
                "The check start's script over logs written by hand"))
            {
                int at = one.Marked.LastIndexOf(Exit, StringComparison.Ordinal);
                readings.Add(one.Marked.Substring(0, at), new Reading(one.Marked.Substring(at + Exit.Length), one.Said));
            }

            return readings;
        }

        /// <summary>The line that the driver writes after each log: the case's name between the two, and how the script ended behind them.</summary>
        private const string Mark = "== read: ";
        private const string Exit = " exit ";

        /// <summary>
        /// Reads the cases' list and runs the script over each log, in this one process. The
        /// script ends with "exit", which ends only the script here, and leaves its code behind.
        ///
        /// PowerShell takes a function before a command of the same name, and an alias before a file,
        /// also by the file's whole path. The two stand-ins are there for the one run alone.
        /// </summary>
        private const string Driver = @"$ErrorActionPreference = 'Stop'
$whole = { & $env:BLA_SCRIPT -ReadLog $log @arguments }
$besideStandIns = {
    function Write-Host($Object) { ""$Object"" }
    function Find-NothingPrivate { $global:LASTEXITCODE = 0 }
    Set-Alias -Name (Join-Path (Split-Path -Parent $env:BLA_SCRIPT) 'log-privacy.ps1') -Value Find-NothingPrivate
    & $env:BLA_SCRIPT -ReadLog $log @arguments
}
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $log, $asked, $how = $line -split '\|'
    $arguments = @{}
    foreach ($argument in @(""$asked"" -split ',' | Where-Object { $_ })) {
        $key, $value = $argument -split '=', 2
        $arguments[$key] = if ($null -eq $value) { $true } else { $value }
    }
    $code = 'thrown'
    $read = if ($how) { $whole } else { $besideStandIns }
    $said = try { & $read *>&1 | ForEach-Object { ""$_"" }; $code = $LASTEXITCODE } catch { 'THROWN: ' + $_ }
    $said
    '== read: ' + $name + ' exit ' + $code
}
exit 0
";
    }
}
