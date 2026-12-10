using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The braces of an unattended tour (round 131, rule 4 of docs/UNATTENDED-TOUR.md): the
    /// script <c>tools/game-files.ps1</c> takes every save and every settings file of the game
    /// before a run, and holds them against the same after it. A checker has to find a planted
    /// change before its clean result is believed, so each kind of change is planted here, in a
    /// folder whose name no code page holds whole. A save's name is planted too, and is never
    /// printed, nor written into the snapshot.
    /// </summary>
    public sealed class GameFilesScriptTests : IDisposable
    {
        private const string SaveName = "Planted Hero of Pravend.sav";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("game-files");
        private readonly string _game;
        private readonly string _snapshot;

        public GameFilesScriptTests()
        {
            _game = Path.Combine(_scratch.Path, "Mount and Blade II Bannerlord");
            Write("Game Saves", SaveName, "the first campaign");
            Write("Game Saves", "Second.sav", "the second campaign");
            Write("Configs", "BannerlordConfig.txt", "Language=English");
            Write("Configs", "engine_config.txt", "fullscreen 1");
            _snapshot = Path.Combine(_scratch.Path, "before.txt");
        }

        public void Dispose()
        {
            _scratch.Dispose();
        }

        [Fact]
        public void Nothing_changed_passes_and_says_so()
        {
            Snapshot();

            (int exitCode, string output) = Run("Compare");

            Assert.True(exitCode == 0, "The script found a change where there was none. It said: " + output);
            Assert.Contains("Saves: 2 before, 2 after; changed 0, new 0, gone 0.", output);
            Assert.Contains("Settings files: 2 before, 2 after; content changed: none; new: none; gone: none.", output);
            Assert.Contains("Result: nothing changed.", output);
        }

        /// <summary>The game writes its settings at every end, with the same content: that is no change.</summary>
        [Fact]
        public void A_settings_file_written_anew_with_the_same_content_passes()
        {
            Snapshot();
            string settings = Write("Configs", "BannerlordConfig.txt", "Language=English");
            File.SetLastWriteTimeUtc(settings, File.GetLastWriteTimeUtc(settings).AddHours(1));

            (int exitCode, string output) = Run("Compare");

            Assert.True(exitCode == 0, "A settings file whose time alone changed failed the comparison. It said: " + output);
        }

        /// <summary>The same size and the same time: only the checksum tells.</summary>
        [Fact]
        public void A_save_whose_content_changed_fails_and_is_not_named()
        {
            Snapshot();
            string save = Path.Combine(_game, "Game Saves", SaveName);
            DateTime time = File.GetLastWriteTimeUtc(save);
            long size = new FileInfo(save).Length;
            Write("Game Saves", SaveName, "the third campaign");
            File.SetLastWriteTimeUtc(save, time);
            Assert.Equal(size, new FileInfo(save).Length);

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("Saves: 2 before, 2 after; changed 1, new 0, gone 0.", output);
        }

        [Fact]
        public void A_save_whose_time_alone_changed_fails()
        {
            Snapshot();
            string save = Path.Combine(_game, "Game Saves", SaveName);
            File.SetLastWriteTimeUtc(save, File.GetLastWriteTimeUtc(save).AddMinutes(1));

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("changed 1, new 0, gone 0.", output);
        }

        [Fact]
        public void A_new_save_fails()
        {
            Snapshot();
            Write("Game Saves", "Planted Autosave.sav", "a new campaign");

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("Saves: 2 before, 3 after; changed 0, new 1, gone 0.", output);
        }

        [Fact]
        public void A_save_that_is_gone_fails()
        {
            Snapshot();
            File.Delete(Path.Combine(_game, "Game Saves", SaveName));

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("Saves: 2 before, 1 after; changed 0, new 0, gone 1.", output);
        }

        [Fact]
        public void A_settings_file_whose_content_changed_fails_and_is_named()
        {
            Snapshot();
            Write("Configs", "BannerlordConfig.txt", "Language=Deutsch");

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("content changed: BannerlordConfig.txt; new: none; gone: none.", output);
            Assert.Contains("Result: the game's files changed; see above.", output);
        }

        [Fact]
        public void A_new_settings_file_fails_and_is_named()
        {
            Snapshot();
            Write("Configs", "NewsFeedConfig.xml", "<news/>");

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("content changed: none; new: NewsFeedConfig.xml; gone: none.", output);
        }

        [Fact]
        public void A_settings_file_that_is_gone_fails_and_is_named()
        {
            Snapshot();
            File.Delete(Path.Combine(_game, "Configs", "engine_config.txt"));

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("content changed: none; new: none; gone: engine_config.txt.", output);
        }

        [Fact]
        public void The_snapshot_names_no_save()
        {
            Snapshot();

            string written = File.ReadAllText(_snapshot);
            Assert.DoesNotContain("Planted", written);
            Assert.DoesNotContain("Second", written);
            Assert.Contains("settings|BannerlordConfig.txt|", written);
        }

        [Fact]
        public void Without_a_snapshot_or_a_comparison_it_prints_its_use_and_fails()
        {
            (int exitCode, string output) = Run(null);

            Assert.Equal(1, exitCode);
            Assert.Contains("Usage:", output);
        }

        [Fact]
        public void Without_the_games_folder_nothing_is_compared_and_it_fails()
        {
            Snapshot();
            Directory.Delete(_game, recursive: true);

            (int exitCode, string output) = Run("Compare");

            Assert.Equal(1, exitCode);
            Assert.Contains("Nothing was compared.", output);
        }

        private void Snapshot()
        {
            (int exitCode, string output) = Run("Snapshot");
            Assert.True(exitCode == 0, "The snapshot was not taken. The script said: " + output);
            Assert.Contains("Snapshot of the game's files: 2 saves, 2 settings files.", output);
        }

        private string Write(string folder, string name, string content)
        {
            string path = Path.Combine(_game, folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return path;
        }

        /// <summary>Runs the script with -Snapshot or -Compare and the snapshot's file, or with neither; no save's name may be printed.</summary>
        private (int ExitCode, string Output) Run(string? mode)
        {
            string arguments = mode == null ? string.Empty : $" -{mode} $env:BLA_SNAPSHOT";
            var info = new ProcessStartInfo(
                "powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"& $env:BLA_SCRIPT -Root $env:BLA_ROOT" + arguments + "; exit $LASTEXITCODE\"");

            // Through the environment, which is Unicode: a command line would be read in a code page on the way.
            info.EnvironmentVariables["BLA_SCRIPT"] = Path.Combine(Root, "tools", "game-files.ps1");
            info.EnvironmentVariables["BLA_ROOT"] = _game;
            info.EnvironmentVariables["BLA_SNAPSHOT"] = _snapshot;
            (int exitCode, string output) = OtherProcess.Run(info, 120000, "The script that compares the game's files");

            Assert.DoesNotContain("Planted", output);
            Assert.DoesNotContain("Pravend", output);
            return (exitCode, output);
        }
    }
}
