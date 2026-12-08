using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Where the mod's log lies (round 124): in the user's local app data folder first, and
    /// in the game's folder only where that one cannot be used. A start for which a folder
    /// was named has its log there and nowhere else (round 126): the check start names one,
    /// so that it never writes where a player's sessions lie. <see cref="LogFolder"/> says
    /// why, and the check start's script is held to the mod's side of it.
    /// </summary>
    public class LogFolderTests
    {
        private static readonly string InAppData = Path.Combine("appdata", "BannerlordAccess", "Logs");
        private static readonly string InTheModule = Path.Combine("module", "Logs");

        private static string[] Folders(IReadOnlyList<LogChoice> choices)
        {
            return choices.Select(choice => choice.Folder).ToArray();
        }

        private static string[] Places(IReadOnlyList<LogChoice> choices)
        {
            return choices.Select(choice => choice.Place.ToString()).ToArray();
        }

        [Fact]
        public void The_log_lies_in_the_users_local_app_data_folder_first()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, "appdata", "module");

            Assert.Equal(new[] { InAppData, InTheModule }, Folders(choices));
            Assert.Equal(new[] { "Usual", "GameFolder" }, Places(choices));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Where_Windows_names_no_such_folder_the_games_folder_is_the_only_choice(string? localAppData)
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, localAppData, "module");

            Assert.Equal(new[] { InTheModule }, Folders(choices));
            Assert.Equal(new[] { "GameFolder" }, Places(choices));
        }

        [Fact]
        public void A_folder_that_was_named_for_this_start_is_the_only_choice()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices("named", "appdata", "module");

            Assert.Equal(new[] { "named" }, Folders(choices));
            Assert.Equal(new[] { "Named" }, Places(choices));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void A_name_that_is_empty_names_no_folder(string named)
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(named, "appdata", "module");

            Assert.Equal(new[] { InAppData, InTheModule }, Folders(choices));
            Assert.Equal(new[] { "Usual", "GameFolder" }, Places(choices));
        }

        [Fact]
        public void The_variable_that_names_a_folder_is_the_mods_own()
        {
            Assert.Equal("BANNERLORDACCESS_LOGS", LogFolder.NamedBy);
        }

        [Fact]
        public void The_log_is_opened_in_the_first_folder_that_takes_it()
        {
            var choices = new[]
            {
                new LogChoice(LogPlace.Usual, "first"),
                new LogChoice(LogPlace.GameFolder, "second"),
                new LogChoice(LogPlace.GameFolder, "third"),
            };
            var asked = new List<string>();

            string? log = LogFolder.OpenFirst(
                choices,
                folder =>
                {
                    asked.Add(folder);
                    return folder == "first" ? null : "the log in " + folder;
                },
                out LogChoice? taken);

            Assert.Equal("the log in second", log);
            Assert.Same(choices[1], taken);
            Assert.Equal(new[] { "first", "second" }, asked);
        }

        [Fact]
        public void Where_no_folder_takes_the_log_there_is_none()
        {
            var choices = new[] { new LogChoice(LogPlace.Usual, "first"), new LogChoice(LogPlace.GameFolder, "second") };
            var asked = new List<string>();

            string? log = LogFolder.OpenFirst<string>(
                choices,
                folder =>
                {
                    asked.Add(folder);
                    return null;
                },
                out LogChoice? taken);

            Assert.Null(log);
            Assert.Null(taken);
            Assert.Equal(new[] { "first", "second" }, asked);
        }

        [Fact]
        public void A_log_where_a_players_log_lies_has_nothing_to_say_of_its_place()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, "appdata", "module");

            Assert.Null(LogFolder.NoteFor(choices, choices[0]));
        }

        [Fact]
        public void A_log_that_lies_in_its_second_choice_warns_of_it()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, "appdata", "module");

            LogNote? note = LogFolder.NoteFor(choices, choices[1]);

            Assert.NotNull(note);
            Assert.True(note!.IsWarning);
            Assert.Equal(
                "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: the user's local app data folder could not be used for it.",
                note.Text);
        }

        [Fact]
        public void A_log_whose_only_choice_was_the_games_folder_warns_and_says_why()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, null, "module");

            LogNote? note = LogFolder.NoteFor(choices, choices[0]);

            Assert.NotNull(note);
            Assert.True(note!.IsWarning);
            Assert.Equal(
                "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: Windows named no local app data folder.",
                note.Text);
        }

        [Fact]
        public void A_log_in_a_folder_that_was_named_says_so_and_warns_of_nothing()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices("named", "appdata", "module");

            LogNote? note = LogFolder.NoteFor(choices, choices[0]);

            Assert.NotNull(note);
            Assert.False(note!.IsWarning);
            Assert.Equal("The log's folder was named for this start, by the variable BANNERLORDACCESS_LOGS.", note.Text);
        }

        [Fact]
        public void Where_there_is_no_log_there_is_nothing_to_say_in_it()
        {
            Assert.Null(LogFolder.NoteFor(LogFolder.Choices(null, "appdata", "module"), null));
            Assert.Null(LogFolder.NoteFor(LogFolder.Choices("named", "appdata", "module"), null));
        }

        /// <summary>
        /// The check start names a folder of its own to the mod, through the variable the mod
        /// reads, and takes the variable away again. It reads the log in that folder, and it
        /// never names the folder of a player's sessions.
        /// </summary>
        [Fact]
        public void The_check_start_names_a_folder_of_its_own_and_reads_the_log_there()
        {
            string root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");
            string script = File.ReadAllText(Path.Combine(root, "tools", "smoke-start.ps1")).Replace("\r\n", "\n");

            Assert.Contains("$env:" + LogFolder.NamedBy + " = $ownLogFolder", script);
            Assert.Contains("finally {\n    Remove-Item Env:\\" + LogFolder.NamedBy + " ", script);
            Assert.Contains("\"" + LogFolder.AppFolder + "\\CheckStart\"", script);
            Assert.Contains("\"" + FileLogSink.FileName + "\"", script);
            Assert.DoesNotContain(LogFolder.AppFolder + "\\" + LogFolder.Name, script);
        }
    }
}
