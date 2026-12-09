using System;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The mod's settings reach the real library, and the mod reads back from the library's
    /// own log that they did (round 102). This runs in the test process the way it runs in
    /// the game: the C runtime the library uses was started long before, so the settings
    /// file can only be named to the library through that runtime's own call.
    ///
    /// Whatever letters the folders' names have, these tests are
    /// also the proof that such a path reaches the library whole: the files lie beside the
    /// tests.
    /// </summary>
    public class OpenAlSettingsTests
    {
        private static AudioDeviceReport Open(RenderLayout layout, FakeLogSink sink)
        {
            using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(AppContext.BaseDirectory, new LogService(sink), layout))
            {
                AudioDeviceReport? report = device.Open(out string? failure);
                Assert.True(report != null, "The library could not open a device that renders into memory: " + failure);
                return report!;
            }
        }

        /// <summary>The library keeps its log open and writes on, so it is read through a shared handle.</summary>
        private static string TheLibrarysLogText()
        {
            string path = Path.Combine(AppContext.BaseDirectory, LibrarySettings.LogFileName);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static LibraryLog TheLibrarysWholeLog() => LibraryLog.Parse(TheLibrarysLogText());

        [Fact]
        public void The_library_reads_the_mods_own_settings_last()
        {
            AudioDeviceReport report = Open(RenderLayout.Binaural, new FakeLogSink());

            Assert.Empty(report.Warnings);

            LibrarySettingsFile last = TheLibrarysWholeLog().SettingsFiles.Last();
            Assert.EndsWith(LibrarySettings.FileName, last.Path, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(
                LibrarySettings.Pinned.Select(pin => pin.Key + " = " + pin.Value),
                last.Settings.Take(LibrarySettings.Pinned.Count).Select(setting => setting.Key + " = " + setting.Value));
            Assert.Equal(LibrarySettings.EarDataFoldersKey, last.Settings.Last().Key);
        }

        [Fact]
        public void The_settings_file_lies_where_the_device_was_told_and_holds_the_composed_text()
        {
            Open(RenderLayout.Stereo, new FakeLogSink());

            byte[] bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, LibrarySettings.FileName));

            string earDataFolder = Path.Combine(AppContext.BaseDirectory, EarDataFile.FolderName);
            Assert.Equal(LibrarySettings.Compose(earDataFolder), Encoding.UTF8.GetString(bytes));
            Assert.NotEqual(0xEF, bytes[0]); // no byte-order mark: the library would read it as part of the first line
        }

        [Fact]
        public void The_library_says_itself_that_the_binaural_rendering_is_the_precise_kind()
        {
            Open(RenderLayout.Binaural, new FakeLogSink());

            Assert.Contains("Full HRTF rendering enabled, using \"" + LibrarySettings.BuiltInEarData + "\"", TheLibrarysLogText());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Opening_and_closing_a_device_draws_no_warning_from_the_library(int layout)
        {
            var sink = new FakeLogSink();

            AudioDeviceReport report = Open((RenderLayout)layout, sink);

            Assert.DoesNotContain(report.Notes, note => note.Contains("from the sound library"));
            Assert.DoesNotContain(sink.Entries, entry => entry.Level == LogLevel.Warning || entry.Level == LogLevel.Error);
        }

        /// <summary>
        /// The library names its settings files once in a process, and the mod reads the
        /// library's log anew at each opening. What an opening knows of the start, it knows
        /// from the lines that the openings before it have read, and so it is with the
        /// names of the sound devices (round 127). The second opening here is never the
        /// first of the process.
        /// </summary>
        [Fact]
        public void A_second_opening_knows_what_the_library_read_at_its_start()
        {
            Open(RenderLayout.Binaural, new FakeLogSink());
            var sink = new FakeLogSink();

            AudioDeviceReport second = Open(RenderLayout.Binaural, sink);

            Assert.Empty(second.Warnings);
            Assert.Contains(sink.Entries, entry => entry.Message.StartsWith("Sound library settings:", StringComparison.Ordinal)
                && entry.Message.Contains(LibrarySettings.FileName));
        }

        /// <summary>
        /// An opening reads on in the library's log from where the one before it stopped,
        /// and the device's adapter is what remembers the place. The library draws no
        /// warning here, so one is planted in what has been read: the first line of its
        /// log, an information, is marked as a warning where it stands. An opening that
        /// began at the file's start again would say it.
        /// </summary>
        [Fact]
        public void An_opening_does_not_read_again_what_an_earlier_one_has_read()
        {
            Open(RenderLayout.Stereo, new FakeLogSink());
            MarkTheLibrarysFirstLineAsAWarning();
            var sink = new FakeLogSink();

            AudioDeviceReport later = Open(RenderLayout.Stereo, sink);

            Assert.NotEmpty(TheLibrarysWholeLog().Problems);
            Assert.False(
                sink.Entries.Any(entry => entry.Message.StartsWith("The sound library says:", StringComparison.Ordinal)),
                "A later opening said a warning that stands in what an earlier opening had read.");
            Assert.False(
                later.Notes.Any(note => note.Contains("from the sound library")),
                "A later opening counted a warning that stands in what an earlier opening had read.");
        }

        /// <summary>
        /// Two letters of the library's log are written over where they stand, through a
        /// handle of the test's own. The library writes on at its own place in the file,
        /// behind them.
        /// </summary>
        private static void MarkTheLibrarysFirstLineAsAWarning()
        {
            string path = Path.Combine(AppContext.BaseDirectory, LibrarySettings.LogFileName);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
            {
                var first = new byte[64];
                int read = stream.Read(first, 0, first.Length);
                string begins = Encoding.ASCII.GetString(first, 0, read);
                int level = begins.IndexOf("] (", StringComparison.Ordinal) + 3;
                string marked = level >= 3 && level + 2 <= begins.Length ? begins.Substring(level, 2) : string.Empty;
                Assert.True(marked == "II" || marked == "WW", "The first line of the library's log does not begin as its lines do.");

                stream.Position = level;
                stream.Write(Encoding.ASCII.GetBytes("WW"), 0, 2);
            }
        }

        [Fact]
        public void What_the_library_read_is_written_into_the_mods_log()
        {
            var sink = new FakeLogSink();

            Open(RenderLayout.Binaural, sink);

            Assert.Contains(sink.Entries, entry => entry.Message.StartsWith("Sound library settings:", StringComparison.Ordinal)
                && entry.Message.Contains(LibrarySettings.FileName));
        }
    }
}
