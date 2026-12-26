using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Runs a script over many cases in one PowerShell process: starting a process costs more
    /// than a case does. Where a case is what the script is started with, <see cref="StartEach"/>
    /// does it all. For anything else a test hands in a driver of its own, a script that reads the
    /// cases from the file that BLA_CASES names, runs each, and writes after each one line that
    /// begins with the test's mark. What comes back is, for each such line, what stands behind the
    /// mark and everything that was said before it.
    /// </summary>
    internal static class ScriptDriver
    {
        /// <summary>How one case ended: what the driver wrote behind the mark, and the lines that were said before it.</summary>
        internal sealed class Ended
        {
            internal Ended(string marked, string[] said)
            {
                Marked = marked;
                Said = said;
            }

            internal string Marked { get; }

            internal string[] Said { get; }
        }

        /// <summary>How one start of a script ended.</summary>
        internal sealed class Start
        {
            /// <summary>In place of an exit code: the script stopped with an error.</summary>
            internal const string Thrown = "thrown";

            internal Start(string exit, string[] said)
            {
                Exit = exit;
                Said = said;
            }

            /// <summary>The script's exit code, or "thrown". Empty where it came to its end and named none.</summary>
            internal string Exit { get; }

            /// <summary>The lines that it said, on whatever stream.</summary>
            internal string[] Said { get; }

            /// <summary>For a failing assert: everything the script said.</summary>
            public override string ToString() => "exit " + Exit + "; it said:\n" + string.Join("\n", Said);
        }

        private const string StartsMark = "== ended: ";

        /// <summary>
        /// Starts the script once for each line. A script ends with "exit", which ends only the
        /// script here, and leaves its code behind.
        /// </summary>
        private const string StartsDriver = @"$ErrorActionPreference = 'Stop'
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $words = $line -split '\|'
    $given = @{}
    foreach ($word in @($words | Where-Object { $_ })) {
        $key, $value = $word -split '=', 2
        $given[$key] = if ($null -eq $value) { $true } else { $value }
    }
    $global:LASTEXITCODE = $null
    $code = 'thrown'
    try { & $env:BLA_SCRIPT @given *>&1 | ForEach-Object { ""$_"" }; $code = $LASTEXITCODE } catch { 'THROWN: ' + $_ }
    '== ended: ' + $name + '|' + $code
}
exit 0
";

        /// <summary>
        /// Starts one script once for each case and gives back how each start ended, by the cases'
        /// names. A case is written "name|Parameter=value|Switch".
        /// </summary>
        internal static IReadOnlyDictionary<string, Start> StartEach(ManyScriptsFolder scratch, string script, IEnumerable<string> cases, string what)
        {
            return Run(scratch, "start-each.ps1", StartsDriver, cases, StartsMark, new Dictionary<string, string> { ["BLA_SCRIPT"] = script }, 120000, what)
                .ToDictionary(
                    one => one.Marked.Substring(0, one.Marked.LastIndexOf('|')),
                    one => new Start(one.Marked.Substring(one.Marked.LastIndexOf('|') + 1), one.Said));
        }

        /// <summary>
        /// Runs the driver over the cases. <paramref name="environment"/> is what the driver
        /// needs besides its own file and the list; <paramref name="what"/> names the run where
        /// it takes too long or does not get through.
        /// </summary>
        internal static IReadOnlyList<Ended> Run(
            ManyScriptsFolder scratch,
            string driverName,
            string driver,
            IEnumerable<string> cases,
            string mark,
            IReadOnlyDictionary<string, string> environment,
            int milliseconds,
            string what)
        {
            string listed = scratch.File("cases.txt");
            File.WriteAllLines(listed, cases, new UTF8Encoding(false));
            string file = scratch.File(driverName);
            File.WriteAllText(file, driver, new UTF8Encoding(false));

            var info = new ProcessStartInfo(
                "powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"& $env:BLA_DRIVER; exit $LASTEXITCODE\"");

            // Through the environment, which is Unicode: a command line would be read in a code page on the way.
            info.EnvironmentVariables["BLA_DRIVER"] = file;
            info.EnvironmentVariables["BLA_CASES"] = listed;
            foreach (KeyValuePair<string, string> one in environment)
            {
                info.EnvironmentVariables[one.Key] = one.Value;
            }

            (int exitCode, string output) = OtherProcess.Run(info, milliseconds, what);
            if (exitCode != 0)
            {
                throw new InvalidOperationException(what + ": the driver that runs the cases one after another did not get through. It said: " + output);
            }

            var ended = new List<Ended>();
            var said = new List<string>();
            foreach (string line in output.Replace("\r\n", "\n").Split('\n'))
            {
                if (!line.StartsWith(mark, StringComparison.Ordinal))
                {
                    said.Add(line);
                    continue;
                }

                ended.Add(new Ended(line.Substring(mark.Length), said.ToArray()));
                said.Clear();
            }

            return ended;
        }
    }
}
