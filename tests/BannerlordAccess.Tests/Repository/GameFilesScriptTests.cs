using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The braces of an unattended tour (round 131, rule 4 of docs/UNATTENDED-TOUR.md): the
    /// script <c>tools/game-files.ps1</c> takes every save and every settings file of the game
    /// before a run, and holds them against the same after it. A checker has to find a planted
    /// change before its clean result is believed, so each kind of change is planted here, each in
    /// a game's folder of its own, whose name no code page holds whole. A save's name is planted
    /// too, and is never printed, nor written into the snapshot.
    /// </summary>
    public sealed class GameFilesScriptTests : IClassFixture<GameFilesScriptTests.Looks>
    {
        private const string SaveName = "Planted Hero of Pravend.sav";

        private readonly Looks _looks;

        public GameFilesScriptTests(Looks looks) => _looks = looks;

        /// <summary>
        /// The script takes a snapshot of one game's folder. For each kind of change there is a copy
        /// of that folder, with the same times and with that one change, and the script holds each
        /// copy against the snapshot. One PowerShell process does it all, once for the class:
        /// starting a process costs more than a look does.
        /// </summary>
        public sealed class Looks
        {
            private static readonly string Root = RepositoryTree.Root;

            /// <summary>What can happen to a game's folder between the snapshot and the comparison.</summary>
            private static readonly (string Name, Action<string> Change)[] Changes =
            {
                ("a settings file is written anew", game =>
                {
                    string settings = Write(game, "Configs", "BannerlordConfig.txt", "Language=English");
                    File.SetLastWriteTimeUtc(settings, File.GetLastWriteTimeUtc(settings).AddHours(1));
                }),
                ("a save's content", game =>
                {
                    // The same size and the same time: only the checksum tells.
                    string save = Path.Combine(game, "Game Saves", SaveName);
                    DateTime time = File.GetLastWriteTimeUtc(save);
                    long size = new FileInfo(save).Length;
                    Write(game, "Game Saves", SaveName, "the third campaign");
                    File.SetLastWriteTimeUtc(save, time);
                    Assert.Equal(size, new FileInfo(save).Length);
                }),
                ("a save's time", game =>
                {
                    string save = Path.Combine(game, "Game Saves", SaveName);
                    File.SetLastWriteTimeUtc(save, File.GetLastWriteTimeUtc(save).AddMinutes(1));
                }),
                ("a new save", game => Write(game, "Game Saves", "Planted Autosave.sav", "a new campaign")),
                ("a save is gone", game => File.Delete(Path.Combine(game, "Game Saves", SaveName))),
                ("a settings file's content", game => Write(game, "Configs", "BannerlordConfig.txt", "Language=Deutsch")),
                ("a new settings file", game => Write(game, "Configs", "NewsFeedConfig.xml", "<news/>")),
                ("a settings file is gone", game => File.Delete(Path.Combine(game, "Configs", "engine_config.txt"))),
                ("the game's folder is gone", game => Directory.Delete(game, recursive: true)),
            };

            private readonly IReadOnlyDictionary<string, ScriptDriver.Start> _starts;

            public Looks()
            {
                using var scratch = new ManyScriptsFolder("game-files");
                const string GamesFolder = "Mount and Blade II Bannerlord";
                string game = Path.Combine(scratch.Path, "as it was", GamesFolder);
                Write(game, "Game Saves", SaveName, "the first campaign");
                Write(game, "Game Saves", Path.Combine("a folder below", "Second.sav"), "the second campaign");
                Write(game, "Configs", "BannerlordConfig.txt", "Language=English");
                Write(game, "Configs", "engine_config.txt", "fullscreen 1");

                string snapshot = scratch.File("before.txt");
                var starts = new List<string>
                {
                    "a snapshot|Root=" + game + "|Snapshot=" + snapshot,
                    "nothing|Root=" + game + "|Compare=" + snapshot,
                    "neither|Root=" + game,
                    "no snapshot was taken|Root=" + game + "|Compare=" + scratch.File("not there.txt"),
                };
                foreach ((string name, Action<string> change) in Changes)
                {
                    // Its number, so that no path grows longer than Windows takes it.
                    string changed = Path.Combine(scratch.Path, starts.Count.ToString(), GamesFolder);
                    Copy(game, changed);
                    change(changed);
                    starts.Add(name + "|Root=" + changed + "|Compare=" + snapshot);
                }

                _starts = ScriptDriver.StartEach(scratch, Path.Combine(Root, "tools", "game-files.ps1"), starts, "The script that compares the game's files");
                Snapshot = File.ReadAllText(snapshot);
            }

            /// <summary>What the script wrote into the snapshot.</summary>
            internal string Snapshot { get; }

            /// <summary>All that the script said, at every start.</summary>
            internal IEnumerable<string> AllSaid => _starts.Values.SelectMany(start => start.Said);

            /// <summary>How the script ended: with a changed folder by the change's name, and with "nothing" for the folder that the snapshot was taken of.</summary>
            internal ScriptDriver.Start this[string name] => _starts[name];

            /// <summary>A copy of a file has the file's own time.</summary>
            private static void Copy(string game, string to)
            {
                foreach (string file in Directory.GetFiles(game, "*", SearchOption.AllDirectories))
                {
                    string copy = Path.Combine(to, file.Substring(game.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                    File.Copy(file, copy);
                }
            }

            private static string Write(string game, string folder, string name, string content)
            {
                string path = Path.Combine(game, folder, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, content, new UTF8Encoding(false));
                return path;
            }
        }

        [Fact]
        public void A_snapshot_is_taken_of_every_file_and_names_no_save()
        {
            ScriptDriver.Start taken = _looks["a snapshot"];

            Assert.Equal("0", taken.Exit);
            Assert.Equal(new[] { "Snapshot of the game's files: 2 saves, 2 settings files." }, taken.Said);
            Assert.Contains("settings|BannerlordConfig.txt|", _looks.Snapshot);
            AssertNamesNoSave(_looks.Snapshot);
        }

        [Fact]
        public void Nothing_changed_passes_and_says_so()
        {
            AssertPassed("nothing");
        }

        /// <summary>The game writes its settings at every end, with the same content: that is no change.</summary>
        [Fact]
        public void A_settings_file_written_anew_with_the_same_content_passes()
        {
            AssertPassed("a settings file is written anew");
        }

        [Fact]
        public void A_save_whose_content_changed_fails_and_is_not_named()
        {
            AssertFailed("a save's content", "2 before, 2 after; changed 1, new 0, gone 0.", SettingsAsBefore);
        }

        [Fact]
        public void A_save_whose_time_alone_changed_fails()
        {
            AssertFailed("a save's time", "2 before, 2 after; changed 1, new 0, gone 0.", SettingsAsBefore);
        }

        [Fact]
        public void A_new_save_fails()
        {
            AssertFailed("a new save", "2 before, 3 after; changed 0, new 1, gone 0.", SettingsAsBefore);
        }

        [Fact]
        public void A_save_that_is_gone_fails()
        {
            AssertFailed("a save is gone", "2 before, 1 after; changed 0, new 0, gone 1.", SettingsAsBefore);
        }

        [Fact]
        public void A_settings_file_whose_content_changed_fails_and_is_named()
        {
            AssertFailed("a settings file's content", SavesAsBefore, "2 before, 2 after; content changed: BannerlordConfig.txt; new: none; gone: none.");
        }

        [Fact]
        public void A_new_settings_file_fails_and_is_named()
        {
            AssertFailed("a new settings file", SavesAsBefore, "2 before, 3 after; content changed: none; new: NewsFeedConfig.xml; gone: none.");
        }

        [Fact]
        public void A_settings_file_that_is_gone_fails_and_is_named()
        {
            AssertFailed("a settings file is gone", SavesAsBefore, "2 before, 1 after; content changed: none; new: none; gone: engine_config.txt.");
        }

        [Fact]
        public void Without_a_snapshot_or_a_comparison_it_prints_its_use_and_fails()
        {
            ScriptDriver.Start start = _looks["neither"];

            Assert.Equal("1", start.Exit);
            Assert.StartsWith("Usage:", start.Said.First());
        }

        [Fact]
        public void Without_the_games_folder_nothing_is_compared_and_it_fails()
        {
            ScriptDriver.Start start = _looks["the game's folder is gone"];

            Assert.Equal("1", start.Exit);
            Assert.Equal(new[] { "The game's folder under Documents was not found. Nothing was compared." }, start.Said);
        }

        [Fact]
        public void Without_the_snapshot_that_is_named_nothing_is_compared_and_it_fails()
        {
            ScriptDriver.Start start = _looks["no snapshot was taken"];

            Assert.Equal("1", start.Exit);
            Assert.Equal(new[] { "The snapshot to compare with was not found. Nothing was compared." }, start.Said);
        }

        [Fact]
        public void No_start_of_the_script_prints_the_name_of_a_save()
        {
            Assert.All(_looks.AllSaid, AssertNamesNoSave);
        }

        private const string SavesAsBefore = "2 before, 2 after; changed 0, new 0, gone 0.";
        private const string SettingsAsBefore = "2 before, 2 after; content changed: none; new: none; gone: none.";

        private void AssertPassed(string name) => AssertCompared(name, "0", SavesAsBefore, SettingsAsBefore, "nothing changed.");

        private void AssertFailed(string name, string saves, string settings) => AssertCompared(name, "1", saves, settings, "the game's files changed; see above.");

        /// <summary>Holds everything that the script said of a folder, and how it ended.</summary>
        private void AssertCompared(string name, string exit, string saves, string settings, string result)
        {
            ScriptDriver.Start start = _looks[name];

            Assert.Equal(new[] { "Saves: " + saves, "Settings files: " + settings, "Result: " + result }, start.Said);
            Assert.Equal(exit, start.Exit);
        }

        private static void AssertNamesNoSave(string text)
        {
            Assert.DoesNotContain("Planted", text);
            Assert.DoesNotContain("Pravend", text);
            Assert.DoesNotContain("Second", text);
            Assert.DoesNotContain("a folder below", text);
        }
    }
}
