using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
    /// runs it over the log of the session it started (SmokeStartTests).
    ///
    /// A checker has to find a planted hit before its clean result is believed. So each
    /// kind of thing is planted here, and the script has to find it without printing it.
    /// The planted folders are this computer's own; no test prints one.
    /// </summary>
    public sealed class LogPrivacyScriptTests : IClassFixture<LogPrivacyScriptTests.Logs>
    {
        private readonly Logs _logs;

        public LogPrivacyScriptTests(Logs logs) => _logs = logs;

        /// <summary>The logs, each looked through once. One PowerShell process looks through all of them, once for the class.</summary>
        public sealed class Logs
        {
            private const string Device = "Planted Headset (Somebody's Buds)";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly IReadOnlyDictionary<string, ScriptDriver.Start> _starts;

            public Logs()
            {
                using var scratch = new ManyScriptsFolder("log-privacy");
                string nowhere = scratch.File("no such file.log");

                // Two lists of devices as the library writes them, one for each of its ways of sound that has a number in braces.
                string library = Write(
                    scratch,
                    "library.log",
                    "[ALSOFT] (II) Initializing library v1.25.2-b2c48f771 master",
                    "[ALSOFT] (II) Got device \"" + Device + "\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"",
                    "[ALSOFT] (II) Got device \"Speakers (Planted Audio)\", GUID \"{66666666-2222-3333-4444-555555555555}\"",
                    "[ALSOFT] (II) Created device 0x18aa21dcdf0, \"OpenAL Soft on " + Device + "\"");

                string clean = Write(
                    scratch,
                    "clean.log",
                    "2026-01-01 10:00:00.000 [Info   ] Bannerlord Access loading from D:\\Games\\Bannerlord\\Modules\\BannerlordAccess\\bin\\Win64_Shipping_Client.",
                    "2026-01-01 10:00:01.000 [Info   ] Sound library settings: %APPDATA%\\alsoft.ini (not there, or it sets nothing)",
                    "2026-01-01 10:00:02.000 [Warning] The sound library says: Failed to open device \"<sound device>\": 0x88890008");
                string devices = Write(
                    scratch,
                    "devices.log",
                    "2026-01-01 10:00:00.000 [Info   ] Spoke [High]: Main menu",
                    "2026-01-01 10:00:01.000 [Info   ] Sound library settings: %APPDATA%\\alsoft.ini (not there, or it sets nothing)",
                    "2026-01-01 10:00:02.000 [Info   ] Sound output: device '" + Device + "', library '1.1 ALSOFT 1.25.2', binaural.",
                    "2026-01-01 10:00:03.000 [Warning] The sound library says: Device \"Speakers (Planted Audio)\" not found");
                string oneDevice = Write(scratch, "one device.log", "2026-01-01 10:00:02.000 [Info   ] Sound output: device '" + Device + "', binaural.");

                string Look(string name, string log, string libraryLog) => name + "|Log=" + log + "|LibraryLog=" + libraryLog;
                var looks = new List<string>
                {
                    Look("nothing private", clean, library),
                    Look("two devices", devices, library),
                    Look("a device, and no log of the library's", oneDevice, nowhere),
                    Look("no log", nowhere, library),
                };
                foreach (string which in Folders)
                {
                    looks.Add(Look(which, Write(
                        scratch,
                        which + ".log",
                        "2026-01-01 10:00:00.000 [Info   ] Spoke [High]: Main menu",
                        "2026-01-01 10:00:01.000 [Info   ] Sound library settings: " + HardToSee(FolderOfThisUser(which)) + "/alsoft.ini (not there, or it sets nothing)"), library));
                }

                _starts = ScriptDriver.StartEach(scratch, Path.Combine(Root, "tools", "log-privacy.ps1"), looks, "The script that looks through a log");
            }

            /// <summary>The folders of the user's own that are planted, each in a log of its own.</summary>
            internal static readonly string[] Folders = { "USERPROFILE", "APPDATA", "Documents" };

            /// <summary>How the script ended over one log.</summary>
            internal ScriptDriver.Start this[string name] => _starts[name];

            /// <summary>A folder of the person who runs the tests, from a source that the mod does not ask.</summary>
            internal static string FolderOfThisUser(string which)
            {
                string? folder = which == "Documents"
                    ? Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "Personal", null) as string
                    : Environment.GetEnvironmentVariable(which);
                Assert.False(string.IsNullOrWhiteSpace(folder), "This computer names no folder for " + which + ".");
                return Environment.ExpandEnvironmentVariables(folder!);
            }

            /// <summary>The folder's path the way it is hardest to see: in small letters, with forward slashes, each of them twice.</summary>
            internal static string HardToSee(string folder) => folder.ToLowerInvariant().Replace("\\", "/").Replace("/", "//");

            private static string Write(ManyScriptsFolder scratch, string name, params string[] lines)
            {
                string path = scratch.File(name);
                File.WriteAllLines(path, lines, new UTF8Encoding(false));
                return path;
            }
        }

        public static TheoryData<string> Folders
        {
            get
            {
                var folders = new TheoryData<string>();
                Array.ForEach(Logs.Folders, folders.Add);
                return folders;
            }
        }

        [Fact]
        public void A_log_that_names_nothing_private_passes_and_says_what_was_looked_for()
        {
            ScriptDriver.Start look = _logs["nothing private"];

            Assert.True(look.Exit == "0", "The script found something in a log that names nothing private: " + look);
            Assert.Matches("^Result: nothing private\\. Looked for [1-9][0-9]* folders of the user's own and 2 sound devices\\.$", Assert.Single(look.Said));
        }

        [Theory]
        [MemberData(nameof(Folders))]
        public void A_path_into_a_folder_of_the_users_own_is_found_and_not_printed(string which)
        {
            string folder = Logs.FolderOfThisUser(which);
            ScriptDriver.Start look = _logs[which];

            Assert.True(look.Exit == "1", "The script's exit code was " + look.Exit + " for a log with a planted folder.");
            Assert.True(
                look.Said.Contains("Private: line 2 holds a path into a folder of the user's own."),
                "The script did not name line 2 as the one with the path.");
            Assert.True(
                look.Said.All(line => line.IndexOf(folder, StringComparison.OrdinalIgnoreCase) < 0 && line.IndexOf(Logs.HardToSee(folder), StringComparison.OrdinalIgnoreCase) < 0),
                "The script printed the folder it found.");
            Assert.StartsWith("Result: 1 line holds something private.", look.Said.Last());
        }

        [Fact]
        public void A_sound_device_that_the_library_lists_is_found_and_not_printed()
        {
            ScriptDriver.Start look = _logs["two devices"];

            Assert.Equal("1", look.Exit);
            Assert.Contains("Private: line 3 holds a sound device's name.", look.Said);
            Assert.Contains("Private: line 4 holds a sound device's name.", look.Said);
            Assert.DoesNotContain(look.Said, line => line.Contains("Planted"));
            Assert.StartsWith("Result: 2 lines hold something private.", look.Said.Last());
        }

        [Fact]
        public void Without_the_librarys_log_the_script_says_that_no_sound_device_was_looked_for()
        {
            ScriptDriver.Start look = _logs["a device, and no log of the library's"];

            Assert.Equal("0", look.Exit);
            Assert.Contains("No sound device was looked for: the sound library's log is not there.", look.Said);
            Assert.Matches("^Result: nothing private\\. Looked for [1-9][0-9]* folders of the user's own and 0 sound devices\\.$", look.Said.Last());
        }

        [Fact]
        public void A_log_that_is_not_there_is_an_error_and_not_a_clean_result()
        {
            ScriptDriver.Start look = _logs["no log"];

            Assert.Equal(ScriptDriver.Start.Thrown, look.Exit);
            Assert.DoesNotContain(look.Said, line => line.Contains("Result:"));
        }
    }
}
