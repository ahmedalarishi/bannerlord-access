using System;
using System.IO;
using BannerlordAccess.Setup.Core;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// The setup program's own log, one file beside the program. It names the game's
    /// program at every start through Steam's Play button, and that path can lie inside a
    /// folder of the user's own. So its lines follow the rule of the mod's log (round 127):
    /// such a folder is written by a short name. The folder planted here is this
    /// computer's own; no test prints it.
    /// </summary>
    public sealed class SetupLogTests : IDisposable
    {
        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("setup-log");

        public void Dispose()
        {
            _scratch.Dispose();
        }

        private string TheLog() => File.ReadAllText(Path.Combine(_scratch.Path, SetupLog.FileName));

        [Fact]
        public void A_line_lands_in_the_file_beside_the_program_after_its_time()
        {
            SetupLog.Append(_scratch.Path, "Starting: D:\\Games\\Bannerlord\\bin\\Bannerlord.exe /singleplayer");

            string line = Assert.Single(TheLog().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries));
            Assert.EndsWith(" Starting: D:\\Games\\Bannerlord\\bin\\Bannerlord.exe /singleplayer", line);
            Assert.True(line.Length > " Starting: D:\\Games\\Bannerlord\\bin\\Bannerlord.exe /singleplayer".Length, "The line has no time before its text.");
        }

        [Fact]
        public void A_second_line_stands_below_the_first()
        {
            SetupLog.Append(_scratch.Path, "first");
            SetupLog.Append(_scratch.Path, "second");

            string[] lines = TheLog().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(2, lines.Length);
            Assert.EndsWith(" first", lines[0]);
            Assert.EndsWith(" second", lines[1]);
        }

        [Fact]
        public void A_path_into_the_users_own_folder_is_written_by_its_short_name()
        {
            string? profile = Environment.GetEnvironmentVariable("USERPROFILE");
            Assert.False(string.IsNullOrWhiteSpace(profile), "This computer names no folder for the user's profile.");

            SetupLog.Append(_scratch.Path, "Starting: " + profile + "\\Steam\\Bannerlord.exe /singleplayer");

            string log = TheLog();
            Assert.True(log.IndexOf(profile!, StringComparison.OrdinalIgnoreCase) < 0, "The setup program's log holds the profile's folder in full.");
            Assert.EndsWith(" Starting: %USERPROFILE%\\Steam\\Bannerlord.exe /singleplayer" + Environment.NewLine, log);
        }

        /// <summary>The program starts the game whether or not it could write the line.</summary>
        [Fact]
        public void A_folder_that_cannot_be_written_to_stops_nothing()
        {
            SetupLog.Append(Path.Combine(_scratch.Path, "not there"), "Starting");

            Assert.False(Directory.Exists(Path.Combine(_scratch.Path, "not there")));
        }
    }
}
