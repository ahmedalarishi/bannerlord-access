using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Runs the check start's script, <c>tools/smoke-start.ps1</c>, over logs that a test hands
    /// in, with -ReadLog: no game is started, and the script says of each log what it would have
    /// said of the start that wrote it. The script runs from a copy in a folder of the test's
    /// own, beside stand-ins for the scripts that find, start and photograph the game: should
    /// the script ever reach for one of them while it only reads a log, the stand-in refuses,
    /// and no test starts the game on the computer it runs on. One PowerShell process reads all
    /// the logs of a call: starting one costs more than reading a log does.
    /// </summary>
    internal static class CheckStartScript
    {
        /// <summary>What a stand-in says when the script reaches for it.</summary>
        internal const string StandInRefusal = "A test reached for the game:";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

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
        }

        /// <summary>What the script said of one log, and how it ended: "0", "1", or "thrown" where it refused before it read anything.</summary>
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
        internal static string Line(LogLevel level, string message) => $"2026-01-01 10:00:00.000 [{level,-7}] {message}";

        /// <summary>Reads every case in one PowerShell process. The readings come back by the cases' names.</summary>
        internal static IReadOnlyDictionary<string, Reading> Read(params Case[] cases)
        {
            using var scratch = new ManyScriptsFolder("check-start");
            foreach (string script in new[] { "smoke-start.ps1", "log-privacy.ps1" })
            {
                File.Copy(Path.Combine(Root, "tools", script), scratch.File("tools", script));
            }

            foreach (string script in new[] { "Find-Bannerlord.ps1", "run-bannerlord.ps1", "game-files.ps1" })
            {
                File.WriteAllText(scratch.File("tools", script), "throw '" + StandInRefusal + " " + script + "'\n", new UTF8Encoding(false));
            }

            var list = new List<string>();
            foreach (Case one in cases)
            {
                string log = scratch.File("logs", one.Name + ".log");
                if (one.Lines != null)
                {
                    File.WriteAllLines(log, one.Lines, new UTF8Encoding(false));
                }

                list.Add(one.Name + "|" + log + "|" + string.Join(",", one.Arguments));
            }

            string listed = scratch.File("cases.txt");
            File.WriteAllLines(listed, list, new UTF8Encoding(false));
            string driver = scratch.File("read-all.ps1");
            File.WriteAllText(driver, Driver, new UTF8Encoding(false));

            var info = new ProcessStartInfo(
                "powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"& $env:BLA_DRIVER; exit $LASTEXITCODE\"");

            // Through the environment, which is Unicode: a command line would be read in a code page on the way.
            info.EnvironmentVariables["BLA_DRIVER"] = driver;
            info.EnvironmentVariables["BLA_SCRIPT"] = scratch.File("tools", "smoke-start.ps1");
            info.EnvironmentVariables["BLA_CASES"] = listed;
            (int exitCode, string output) = OtherProcess.Run(info, 120000, "The check start's script over logs written by hand");
            if (exitCode != 0)
            {
                throw new InvalidOperationException("The script that reads the logs one after another did not get through. It said: " + output);
            }

            var readings = new Dictionary<string, Reading>();
            var said = new List<string>();
            foreach (string line in output.Replace("\r\n", "\n").Split('\n'))
            {
                if (!line.StartsWith(Mark, StringComparison.Ordinal))
                {
                    said.Add(line);
                    continue;
                }

                int at = line.LastIndexOf(Exit, StringComparison.Ordinal);
                readings.Add(line.Substring(Mark.Length, at - Mark.Length), new Reading(line.Substring(at + Exit.Length), said.ToArray()));
                said.Clear();
            }

            return readings;
        }

        /// <summary>The line that the driver writes after each log: the case's name between the two, and how the script ended behind them.</summary>
        private const string Mark = "== read: ";
        private const string Exit = " exit ";

        /// <summary>
        /// Reads the cases' list and runs the script over each log, in this one process. The
        /// script ends with "exit", which ends only the script here, and leaves its code behind.
        /// </summary>
        private const string Driver = @"$ErrorActionPreference = 'Stop'
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $log, $asked = $line -split '\|'
    $arguments = @{}
    foreach ($argument in @(""$asked"" -split ',' | Where-Object { $_ })) {
        $key, $value = $argument -split '=', 2
        $arguments[$key] = if ($null -eq $value) { $true } else { $value }
    }
    $code = 'thrown'
    $said = try { & $env:BLA_SCRIPT -ReadLog $log @arguments *>&1 | ForEach-Object { ""$_"" }; $code = $LASTEXITCODE } catch { 'THROWN: ' + $_ }
    $said
    '== read: ' + $name + ' exit ' + $code
}
exit 0
";
    }
}
