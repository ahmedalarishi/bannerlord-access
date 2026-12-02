using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The sound library works from a folder whose name mixes letters of several scripts
    /// (round 113): the library file is loaded from there, the settings file and the
    /// library's log are named to it there, and the folder of the mod's ear data, which the
    /// settings file names, is found there. A player's game may be installed under any name.
    ///
    /// It runs in a process of its own, because the library reads its settings once in a
    /// process (<see cref="SoundLibraryProbe"/>). The mod's library and the tests' are
    /// copied into the folder and loaded from it, so every path the library sees has the
    /// letters in it.
    ///
    /// What must make this test fail, each tried once in a scratch clone: the settings named
    /// to the library through the C runtime's call for the machine's own code page; the
    /// library loaded by the call for that code page; the settings file written in that code
    /// page.
    /// </summary>
    public class OpenAlManyScriptsFolderTests
    {
        private const string LibraryFile = "BannerlordAccess.OpenALSoft.dll";

        private static readonly string[] Carried = { "BannerlordAccess.dll", "BannerlordAccess.Tests.dll", LibraryFile };

        private const string Script =
            "$ErrorActionPreference = 'Stop'; "
            + "$assembly = [Reflection.Assembly]::LoadFrom($env:BLA_PROBE_ASSEMBLY); "
            + "$probe = $assembly.GetType('BannerlordAccess.Tests.Audio.SoundLibraryProbe'); "
            + "$probe.GetMethod('Run').Invoke($null, @($env:BLA_PROBE_FOLDER, $env:BLA_PROBE_RESULT))";

        [Fact]
        public void The_library_loads_and_reads_its_settings_and_ear_data_in_a_folder_named_in_many_scripts()
        {
            using (var folder = new ManyScriptsFolder("sound"))
            {
                foreach (string name in Carried)
                {
                    File.Copy(Path.Combine(AppContext.BaseDirectory, name), Path.Combine(folder.Path, name));
                }

                string resultFile = Path.Combine(folder.Path, "result.txt");
                string output = RunProbe(folder.Path, resultFile);

                Assert.True(File.Exists(resultFile), "The probe wrote no result. Its output: " + output);
                string[] result = File.ReadAllLines(resultFile, Encoding.UTF8);
                string all = string.Join(Environment.NewLine, result);

                Assert.True(result.Contains("opened=True"), "The device did not open. " + all);
                Assert.Contains("rendering=binaural with the mod's own head model", result);
                Assert.DoesNotContain(result, line => line.StartsWith("warning=", StringComparison.Ordinal)
                    || line.StartsWith("logged=", StringComparison.Ordinal)
                    || line.StartsWith("exception=", StringComparison.Ordinal));

                // The library's own account, written where it was told: in this folder.
                string logPath = Path.Combine(folder.Path, LibrarySettings.LogFileName);
                Assert.True(File.Exists(logPath), "The library wrote no log into the folder: its log file's name did not reach it whole.");
                string log = File.ReadAllText(logPath, Encoding.UTF8);

                LibrarySettingsFile last = LibraryLog.Parse(log).SettingsFiles.Last();
                Assert.EndsWith(LibrarySettings.FileName, last.Path, StringComparison.OrdinalIgnoreCase);
                Assert.Contains(ManyScriptsFolder.Letters, last.Path);

                // The ear data lies in a folder that the settings file names: found only if that name arrived whole.
                Assert.Contains("Loaded HRTF " + EarDataFile.Name, log);
                Assert.Contains("Full HRTF rendering enabled, using \"" + EarDataFile.Name + "\"", log);
            }
        }

        private static string RunProbe(string folder, string resultFile)
        {
            var info = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + Script + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            // Through the environment, which is Unicode: a command line would be read in a code page on the way.
            info.EnvironmentVariables["BLA_PROBE_ASSEMBLY"] = Path.Combine(folder, "BannerlordAccess.Tests.dll");
            info.EnvironmentVariables["BLA_PROBE_FOLDER"] = folder;
            info.EnvironmentVariables["BLA_PROBE_RESULT"] = resultFile;

            // The library's variables are this probe's to set. A value left over in the test run's own
            // environment must not reach the second process.
            foreach (string name in new[] { "ALSOFT_CONF", "ALSOFT_LOGFILE", "ALSOFT_LOGLEVEL" })
            {
                info.EnvironmentVariables.Remove(name);
            }

            using (Process process = Process.Start(info)!)
            {
                var output = new StringBuilder();
                process.OutputDataReceived += (_, line) => output.AppendLine(line.Data);
                process.ErrorDataReceived += (_, line) => output.AppendLine(line.Data);
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                if (!process.WaitForExit(120000))
                {
                    process.Kill();
                    Assert.Fail("The probe did not finish within two minutes. Its output: " + output);
                }

                process.WaitForExit();
                return output.ToString();
            }
        }
    }
}
