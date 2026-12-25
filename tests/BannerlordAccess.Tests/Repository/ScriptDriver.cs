using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Runs a script over many cases in one PowerShell process: starting a process costs more
    /// than a case does. A test hands in its driver, a script that reads the cases from the file
    /// that BLA_CASES names, runs each, and writes after each one line that begins with the
    /// test's mark. What comes back is, for each such line, what stands behind the mark and
    /// everything that was said before it.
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
