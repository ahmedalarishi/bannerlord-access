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
    /// Where the mod's log lies (round 126): where the game keeps the player's own files,
    /// a place the game is asked for, and in the game's folder only where that place cannot
    /// be used. A start for which a folder was named has its log there and nowhere else:
    /// the check start names one, so that it never writes where a player's sessions lie.
    /// <see cref="LogFolder"/> says why, and the check start's script is held to the mod's
    /// side of it.
    /// </summary>
    public class LogFolderTests
    {
        private const string AmongThePlayersFiles = "the folder the game named";
        private static readonly string InTheModule = Path.Combine("module", "Logs");

        /// <summary>
        /// What the game's answer can be when it names no place for the player's files:
        /// nothing, an empty text, or blanks. Each counts as no place.
        /// </summary>
        public static TheoryData<string?> NoPlaceNamed => new TheoryData<string?> { null, "", "  " };

        private static string[] Folders(IReadOnlyList<LogChoice> choices)
        {
            return choices.Select(choice => choice.Folder).ToArray();
        }

        private static string[] Places(IReadOnlyList<LogChoice> choices)
        {
            return choices.Select(choice => choice.Place.ToString()).ToArray();
        }

        [Fact]
        public void The_log_lies_where_the_game_keeps_the_players_files_first()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, AmongThePlayersFiles, "module");

            Assert.Equal(new[] { AmongThePlayersFiles, InTheModule }, Folders(choices));
            Assert.Equal(new[] { "Usual", "GameFolder" }, Places(choices));
        }

        [Fact]
        public void Among_the_players_files_the_log_has_a_folder_of_the_mods_own()
        {
            Assert.Equal(Path.Combine("BannerlordAccess", "Logs"), LogFolder.InPlayersFiles);
        }

        [Theory]
        [MemberData(nameof(NoPlaceNamed))]
        public void Where_the_game_names_no_such_place_the_games_folder_is_the_only_choice(string? playersFolder)
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, playersFolder, "module");

            Assert.Equal(new[] { InTheModule }, Folders(choices));
            Assert.Equal(new[] { "GameFolder" }, Places(choices));
        }

        [Fact]
        public void A_folder_that_was_named_for_this_start_is_the_only_choice()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices("named", AmongThePlayersFiles, "module");

            Assert.Equal(new[] { "named" }, Folders(choices));
            Assert.Equal(new[] { "Named" }, Places(choices));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void A_name_that_is_empty_names_no_folder(string named)
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(named, AmongThePlayersFiles, "module");

            Assert.Equal(new[] { AmongThePlayersFiles, InTheModule }, Folders(choices));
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
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, AmongThePlayersFiles, "module");

            Assert.Null(LogFolder.NoteFor(choices[0], AmongThePlayersFiles));
        }

        [Fact]
        public void A_log_that_lies_in_its_second_choice_warns_of_it()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, AmongThePlayersFiles, "module");

            LogNote? note = LogFolder.NoteFor(choices[1], AmongThePlayersFiles);

            Assert.NotNull(note);
            Assert.True(note!.IsWarning);
            Assert.Equal(
                "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: its place under Documents could not be used.",
                note.Text);
        }

        [Theory]
        [MemberData(nameof(NoPlaceNamed))]
        public void A_log_whose_only_choice_was_the_games_folder_warns_and_says_why(string? playersFolder)
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices(null, playersFolder, "module");

            LogNote? note = LogFolder.NoteFor(choices[0], playersFolder);

            Assert.NotNull(note);
            Assert.True(note!.IsWarning);
            Assert.Equal(
                "The log lies in the game's folder, under Modules, BannerlordAccess, Logs: the game named no place for it under Documents.",
                note.Text);
        }

        [Fact]
        public void A_log_in_a_folder_that_was_named_says_so_and_where_a_players_log_lies()
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices("named", AmongThePlayersFiles, "module");

            LogNote? note = LogFolder.NoteFor(choices[0], AmongThePlayersFiles);

            Assert.NotNull(note);
            Assert.False(note!.IsWarning);
            Assert.Equal(
                "The log's folder was named for this start, by the variable BANNERLORDACCESS_LOGS. A player's log lies in the game's folder under Documents.",
                note.Text);
        }

        /// <summary>
        /// A check start writes into its own folder, and still says whether a player's log
        /// has a place: the read of the game that names it runs in no offline test.
        /// </summary>
        [Theory]
        [MemberData(nameof(NoPlaceNamed))]
        public void A_log_in_a_named_folder_warns_when_the_game_named_no_place_for_a_players_log(string? playersFolder)
        {
            IReadOnlyList<LogChoice> choices = LogFolder.Choices("named", playersFolder, "module");

            LogNote? note = LogFolder.NoteFor(choices[0], playersFolder);

            Assert.NotNull(note);
            Assert.True(note!.IsWarning);
            Assert.Equal(
                "The log's folder was named for this start, by the variable BANNERLORDACCESS_LOGS. The game named no place under Documents for a player's log.",
                note.Text);
        }

        [Fact]
        public void Where_there_is_no_log_there_is_nothing_to_say_in_it()
        {
            Assert.Null(LogFolder.NoteFor(null, AmongThePlayersFiles));
            Assert.Null(LogFolder.NoteFor(null, null));
        }

        /// <summary>
        /// The check start names a folder of its own to the mod, through the variable the mod
        /// reads, and takes the variable away again. It reads the log in that folder, and it
        /// never names the folder of a player's sessions for a log of the mod's. It names the
        /// mod's folder in the game's folder once (round 127): the sound library's own log
        /// lies there, and the check start reads the names of the sound devices from it.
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
            string line = Assert.Single(script.Split('\n'), one => one.Contains(LogFolder.AppFolder + "\\" + LogFolder.Name));
            Assert.Contains(LogFolder.AppFolder + "\\" + LogFolder.Name + "\\" + BannerlordAccess.Audio.LibrarySettings.LogFileName + "\"", line);
        }
    }
}
