using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using BannerlordAccess.Audio;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Microsoft.Win32;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The check from outside for what the mod's log must never hold (round 127): a path
    /// into a folder of the user's own, and the name of a sound device. The script
    /// <c>tools/log-privacy.ps1</c> asks Windows for the folders and takes the devices from
    /// the sound library's own log. It shares no code with the mod, and the check start
    /// runs it over the log of the session it started.
    ///
    /// A checker has to find a planted hit before its clean result is believed. So each
    /// kind of thing is planted here, and the script has to find it without printing it.
    /// The planted folders are this computer's own; no test prints one.
    /// </summary>
    public sealed class LogPrivacyScriptTests : IDisposable
    {
        private const string Device = "Planted Headset (Somebody's Buds)";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("log-privacy");

        public void Dispose()
        {
            _scratch.Dispose();
        }

        [Fact]
        public void A_log_that_names_nothing_private_passes_and_says_what_was_looked_for()
        {
            string log = Write(
                "mod.log",
                "2026-01-01 10:00:00.000 [Info   ] Bannerlord Access loading from D:\\Games\\Bannerlord\\Modules\\BannerlordAccess\\bin\\Win64_Shipping_Client.",
                "2026-01-01 10:00:01.000 [Info   ] Sound library settings: %APPDATA%\\alsoft.ini (not there, or it sets nothing)",
                "2026-01-01 10:00:02.000 [Warning] The sound library says: Failed to open device \"<sound device>\": 0x88890008");

            (int exitCode, string output) = Run(log, TheLibrarysLog());

            Assert.True(exitCode == 0, "The script found something in a log that names nothing private. It said: " + output);
            Assert.Matches("Result: nothing private\\. Looked for [1-9][0-9]* folders of the user's own and 2 sound devices\\.", output);
        }

        /// <summary>The folder's path is planted the way it is hardest to see: in small letters, with forward slashes, each of them twice.</summary>
        [Theory]
        [InlineData("USERPROFILE")]
        [InlineData("APPDATA")]
        [InlineData("Documents")]
        public void A_path_into_a_folder_of_the_users_own_is_found_and_not_printed(string which)
        {
            string folder = FolderOfThisUser(which);
            string planted = folder.ToLowerInvariant().Replace("\\", "/").Replace("/", "//");
            string log = Write(
                "mod.log",
                "2026-01-01 10:00:00.000 [Info   ] Spoke [High]: Main menu",
                "2026-01-01 10:00:01.000 [Info   ] Sound library settings: " + planted + "/alsoft.ini (not there, or it sets nothing)");

            (int exitCode, string output) = Run(log, TheLibrarysLog());

            Assert.True(exitCode == 1, "The script's exit code was " + exitCode + " for a log with a planted folder.");
            Assert.True(
                output.Contains("Private: line 2 holds a path into a folder of the user's own."),
                "The script did not name line 2 as the one with the path.");
            Assert.True(
                output.IndexOf(folder, StringComparison.OrdinalIgnoreCase) < 0 && output.IndexOf(planted, StringComparison.OrdinalIgnoreCase) < 0,
                "The script printed the folder it found.");
            Assert.Contains("Result: 1 line holds something private.", output);
        }

        [Fact]
        public void A_sound_device_that_the_library_lists_is_found_and_not_printed()
        {
            string log = Write(
                "mod.log",
                "2026-01-01 10:00:00.000 [Info   ] Spoke [High]: Main menu",
                "2026-01-01 10:00:01.000 [Info   ] Sound library settings: %APPDATA%\\alsoft.ini (not there, or it sets nothing)",
                "2026-01-01 10:00:02.000 [Info   ] Sound output: device '" + Device + "', library '1.1 ALSOFT 1.25.2', binaural.",
                "2026-01-01 10:00:03.000 [Warning] The sound library says: Device \"Speakers (Planted Audio)\" not found");

            (int exitCode, string output) = Run(log, TheLibrarysLog());

            Assert.Equal(1, exitCode);
            Assert.Contains("Private: line 3 holds a sound device's name.", output);
            Assert.Contains("Private: line 4 holds a sound device's name.", output);
            Assert.DoesNotContain("Planted", output);
            Assert.Contains("Result: 2 lines hold something private.", output);
        }

        [Fact]
        public void Without_the_librarys_log_the_script_says_that_no_sound_device_was_looked_for()
        {
            string log = Write("mod.log", "2026-01-01 10:00:02.000 [Info   ] Sound output: device '" + Device + "', binaural.");

            (int exitCode, string output) = Run(log, Path.Combine(_scratch.Path, "no such file.log"));

            Assert.Equal(0, exitCode);
            Assert.Contains("No sound device was looked for: the sound library's log is not there.", output);
            Assert.Matches("Result: nothing private\\. Looked for [1-9][0-9]* folders of the user's own and 0 sound devices\\.", output);
        }

        [Fact]
        public void A_log_that_is_not_there_is_an_error_and_not_a_clean_result()
        {
            (int exitCode, string output) = Run(Path.Combine(_scratch.Path, "no such file.log"), TheLibrarysLog());

            Assert.NotEqual(0, exitCode);
            Assert.DoesNotContain("Result:", output);
        }

        /// <summary>
        /// The check start runs the script over the log of the session it started, hands it
        /// the sound library's own log in the game's folder, and does not pass while the
        /// script finds something. It then prints no line of the log either.
        /// </summary>
        [Fact]
        public void The_check_start_runs_the_script_and_does_not_pass_while_it_finds_something()
        {
            string script = File.ReadAllText(Path.Combine(Root, "tools", "smoke-start.ps1")).Replace("\r\n", "\n");

            Assert.Contains("\"Modules\\BannerlordAccess\\Logs\\" + LibrarySettings.LogFileName + "\"", script);
            Assert.Contains("& (Join-Path $PSScriptRoot \"log-privacy.ps1\") -Log $log -LibraryLog $libraryLog", script);
            Assert.Contains("$private = $LASTEXITCODE", script);
            Assert.Contains("if ($reachedMenu -and $warnings -eq 0 -and $private -eq 0 -and $closedCleanly ", script);

            // With a finding, no line of the log is printed: one of them holds the thing.
            Assert.Contains(
                "    if ($private -ne 0) {\n"
                + "        Write-Host \"  No line of the log is printed here: one of them holds something private.\"\n"
                + "    }\n"
                + "    else {\n"
                + "        $bad | Select-Object -First 10 | ForEach-Object { Write-Host (\"  \" + $_) }\n"
                + "        foreach ($pattern in $Show) {\n"
                + "            $lines | Where-Object { $_ -match $pattern } | Select-Object -First 10 | ForEach-Object { Write-Host (\"  \" + $_) }\n"
                + "        }\n"
                + "    }\n",
                script);
        }

        /// <summary>Two lists of devices as the library writes them, one for each of its ways of sound that has a number in braces.</summary>
        private string TheLibrarysLog()
        {
            return Write(
                "library.log",
                "[ALSOFT] (II) Initializing library v1.25.2-b2c48f771 master",
                "[ALSOFT] (II) Got device \"" + Device + "\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"",
                "[ALSOFT] (II) Got device \"Speakers (Planted Audio)\", GUID \"{66666666-2222-3333-4444-555555555555}\"",
                "[ALSOFT] (II) Created device 0x18aa21dcdf0, \"OpenAL Soft on " + Device + "\"");
        }

        /// <summary>A folder of the person who runs the tests, from a source that the mod does not ask.</summary>
        private static string FolderOfThisUser(string which)
        {
            string? folder = which == "Documents"
                ? Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "Personal", null) as string
                : Environment.GetEnvironmentVariable(which);
            Assert.False(string.IsNullOrWhiteSpace(folder), "This computer names no folder for " + which + ".");
            return Environment.ExpandEnvironmentVariables(folder!);
        }

        private string Write(string name, params string[] lines)
        {
            string path = _scratch.File(name);
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
            return path;
        }

        private static (int ExitCode, string Output) Run(string log, string libraryLog)
        {
            var info = new ProcessStartInfo(
                "powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"& $env:BLA_SCRIPT -Log $env:BLA_LOG -LibraryLog $env:BLA_LIBRARY_LOG; exit $LASTEXITCODE\"");

            // Through the environment, which is Unicode: a command line would be read in a code page on the way.
            info.EnvironmentVariables["BLA_SCRIPT"] = Path.Combine(Root, "tools", "log-privacy.ps1");
            info.EnvironmentVariables["BLA_LOG"] = log;
            info.EnvironmentVariables["BLA_LIBRARY_LOG"] = libraryLog;
            return OtherProcess.Run(info, 120000, "The script that looks through a log");
        }
    }
}
