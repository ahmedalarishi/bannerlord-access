using System;
using System.Collections.Generic;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Where the mod's log lies (round 124): in the user's local app data folder first, and
    /// in the game's folder only where that one cannot be used. <see cref="LogFolder"/> says
    /// why. The check start reads the log too, so its script is held to the same places.
    /// </summary>
    public class LogFolderTests
    {
        private static readonly string InAppData = Path.Combine("appdata", "BannerlordAccess", "Logs");
        private static readonly string InTheModule = Path.Combine("module", "Logs");

        [Fact]
        public void The_log_lies_in_the_users_local_app_data_folder_first()
        {
            Assert.Equal(new[] { InAppData, InTheModule }, LogFolder.Choices("appdata", "module"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Where_Windows_names_no_such_folder_the_games_folder_is_the_only_choice(string? localAppData)
        {
            Assert.Equal(new[] { InTheModule }, LogFolder.Choices(localAppData, "module"));
        }

        [Fact]
        public void The_log_is_opened_in_the_first_folder_that_takes_it()
        {
            var asked = new List<string>();

            string? log = LogFolder.OpenFirst(
                new[] { "first", "second", "third" },
                folder =>
                {
                    asked.Add(folder);
                    return folder == "first" ? null : "the log in " + folder;
                },
                out string? taken);

            Assert.Equal("the log in second", log);
            Assert.Equal("second", taken);
            Assert.Equal(new[] { "first", "second" }, asked);
        }

        [Fact]
        public void Where_no_folder_takes_the_log_there_is_none()
        {
            string? log = LogFolder.OpenFirst<string>(new[] { "first", "second" }, folder => null, out string? taken);

            Assert.Null(log);
            Assert.Null(taken);
        }

        [Fact]
        public void A_log_that_lies_in_its_second_choice_says_so()
        {
            IReadOnlyList<string> choices = LogFolder.Choices("appdata", "module");

            Assert.Null(LogFolder.NoteFor(choices, InAppData));
            Assert.Equal(
                "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: the user's local app data folder could not be used for it.",
                LogFolder.NoteFor(choices, InTheModule));
        }

        [Fact]
        public void A_log_whose_only_choice_was_the_games_folder_says_why()
        {
            Assert.Equal(
                "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: Windows named no local app data folder.",
                LogFolder.NoteFor(LogFolder.Choices(null, "module"), InTheModule));
        }

        [Fact]
        public void Where_there_is_no_log_there_is_nothing_to_say_in_it()
        {
            Assert.Null(LogFolder.NoteFor(LogFolder.Choices("appdata", "module"), null));
        }

        /// <summary>The check start reads the log where the mod writes it: the same two places, in the same order.</summary>
        [Fact]
        public void The_check_start_looks_for_the_log_where_the_mod_writes_it()
        {
            string root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");
            string script = File.ReadAllText(Path.Combine(root, "tools", "smoke-start.ps1"));

            string first = "'LocalApplicationData'";
            string inAppData = "\"" + LogFolder.AppFolder + "\\" + LogFolder.Name + "\\" + FileLogSink.FileName + "\"";
            string inTheModule = "\"Modules\\BannerlordAccess\\" + LogFolder.Name + "\\" + FileLogSink.FileName + "\"";

            Assert.Contains(first, script);
            Assert.Contains(inAppData, script);
            Assert.Contains(inTheModule, script);
            Assert.True(
                script.IndexOf(inAppData, StringComparison.Ordinal) < script.IndexOf(inTheModule, StringComparison.Ordinal),
                "The script names the game's folder before the local app data folder.");
        }
    }
}
