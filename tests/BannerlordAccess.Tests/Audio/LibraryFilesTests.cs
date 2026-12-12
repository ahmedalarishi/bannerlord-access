using System;
using System.IO;
using System.Text;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The files the mod lays out for the sound library (round 144): the settings and the
    /// mod's own ear data. Both are the same at every start, so a file that is already
    /// there as it should be is not written again; one that is missing, or says something
    /// else, is.
    ///
    /// The tests work in a folder whose name mixes letters of several scripts: a player's
    /// game may lie under any name. That the library reads the files there is
    /// <see cref="OpenAlManyScriptsFolderTests"/>'s business.
    /// </summary>
    public class LibraryFilesTests
    {
        private static readonly DateTime LongAgo = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);

        private static string EarDataPath(LaidOutFiles files) => Path.Combine(files.EarDataFolder, EarDataFile.FileName);

        [Fact]
        public void The_first_laying_out_writes_the_settings_and_the_ear_data()
        {
            using (var folder = new ManyScriptsFolder("library-files"))
            {
                LaidOutFiles files = LibraryFiles.LayOut(folder.Path);

                Assert.True(files.SettingsWritten);
                Assert.True(files.EarDataWritten);
                Assert.Equal(Path.Combine(folder.Path, LibrarySettings.FileName), files.SettingsPath);
                Assert.Equal(Path.Combine(folder.Path, EarDataFile.FolderName), files.EarDataFolder);

                byte[] settings = File.ReadAllBytes(files.SettingsPath);
                Assert.Equal(LibrarySettings.Compose(files.EarDataFolder), Encoding.UTF8.GetString(settings));
                Assert.NotEqual(0xEF, settings[0]); // no byte-order mark: the library would read it as part of the first line
                Assert.Equal(EarDataFile.Compose(new HeadModel()), File.ReadAllBytes(EarDataPath(files)));
            }
        }

        [Fact]
        public void The_folder_is_made_where_it_is_missing()
        {
            using (var folder = new ManyScriptsFolder("library-files"))
            {
                string missing = Path.Combine(folder.Path, "Logs");

                LaidOutFiles files = LibraryFiles.LayOut(missing);

                Assert.True(File.Exists(files.SettingsPath));
                Assert.True(File.Exists(EarDataPath(files)));
            }
        }

        /// <summary>
        /// The proof that nothing is written: both files are made read-only and given an old
        /// date. A write would be refused with an exception, and would bring the date to now.
        /// </summary>
        [Fact]
        public void A_second_laying_out_leaves_both_files_alone()
        {
            using (var folder = new ManyScriptsFolder("library-files"))
            {
                LaidOutFiles first = LibraryFiles.LayOut(folder.Path);
                foreach (string path in new[] { first.SettingsPath, EarDataPath(first) })
                {
                    File.SetLastWriteTimeUtc(path, LongAgo);
                    File.SetAttributes(path, FileAttributes.ReadOnly);
                }

                LaidOutFiles second = LibraryFiles.LayOut(folder.Path);

                Assert.False(second.SettingsWritten);
                Assert.False(second.EarDataWritten);
                Assert.Equal(first.SettingsPath, second.SettingsPath);
                Assert.Equal(first.EarDataFolder, second.EarDataFolder);
                Assert.Equal(LongAgo, File.GetLastWriteTimeUtc(second.SettingsPath));
                Assert.Equal(LongAgo, File.GetLastWriteTimeUtc(EarDataPath(second)));
            }
        }

        [Fact]
        public void Settings_that_say_something_else_are_written_anew_and_the_ear_data_is_left()
        {
            using (var folder = new ManyScriptsFolder("library-files"))
            {
                LaidOutFiles first = LibraryFiles.LayOut(folder.Path);
                File.WriteAllText(first.SettingsPath, "[general]\nsources = 1\n", new UTF8Encoding(false));
                File.SetAttributes(EarDataPath(first), FileAttributes.ReadOnly);

                LaidOutFiles second = LibraryFiles.LayOut(folder.Path);

                Assert.True(second.SettingsWritten);
                Assert.False(second.EarDataWritten);
                Assert.Equal(LibrarySettings.Compose(second.EarDataFolder), File.ReadAllText(second.SettingsPath, Encoding.UTF8));
            }
        }

        /// <summary>A file of the right length is not thereby the right file: one byte differs.</summary>
        [Fact]
        public void Ear_data_of_the_same_length_with_one_other_byte_is_written_anew()
        {
            using (var folder = new ManyScriptsFolder("library-files"))
            {
                LaidOutFiles first = LibraryFiles.LayOut(folder.Path);
                byte[] right = File.ReadAllBytes(EarDataPath(first));
                byte[] damaged = (byte[])right.Clone();
                damaged[damaged.Length - 1] ^= 0x01;
                File.WriteAllBytes(EarDataPath(first), damaged);

                LaidOutFiles second = LibraryFiles.LayOut(folder.Path);

                Assert.True(second.EarDataWritten);
                Assert.False(second.SettingsWritten);
                Assert.Equal(right, File.ReadAllBytes(EarDataPath(second)));
            }
        }

        [Theory]
        [InlineData(true, true, "Its settings and its ear data were written.")]
        [InlineData(true, false, "Its settings were written; its ear data was there already.")]
        [InlineData(false, true, "Its ear data was written; its settings were there already.")]
        [InlineData(false, false, "Its settings and its ear data were there already, and were left as they are.")]
        public void The_sentence_for_the_log_says_which_file_was_written(bool settings, bool earData, string expected)
        {
            var files = new LaidOutFiles("settings", "ear data", settings, earData);

            Assert.Equal(expected, files.WhatWasWritten);
        }
    }
}
