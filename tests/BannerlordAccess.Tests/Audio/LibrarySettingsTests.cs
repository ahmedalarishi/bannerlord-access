using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The settings the mod gives the sound library, and its reading of the library's own
    /// log. Both are plain text work; the tests that go through the real library are in
    /// <see cref="OpenAlSettingsTests"/>.
    /// </summary>
    public class LibrarySettingsTests
    {
        // Lines as OpenAL Soft 1.25.2 writes them. The folders are invented and shortened: the library writes whole paths.
        private const string Start =
            "[ALSOFT] (II) Initializing library v1.25.2-b2c48f771 master\n"
            + "[ALSOFT] (II) Supported backends: wasapi, dsound, winmm, jack, null, wave\n"
            + "[ALSOFT] (II) Loading config roaming\\alsoft.ini...\n"
            + "[ALSOFT] (II)  setting 'sources' = '100000'\n"
            + "[ALSOFT] (II)  setting 'decoder/hq-mode' = 'true'\n"
            + "[ALSOFT] (II) Got binary: game\\bin, Game.exe\n"
            + "[ALSOFT] (II) Loading config game\\bin\\alsoft.ini...\n"
            + "[ALSOFT] (II) Loading config mod\\Logs\\BannerlordAccess.OpenALSoft.ini...\n"
            + "[ALSOFT] (II)  setting 'hrtf-mode' = 'full'\n"
            + "[ALSOFT] (II)  setting 'sources' = '1024'\n"
            + "[ALSOFT] (II) Vendor ID: \"Someone\"\n"
            + "[ALSOFT] (II) Loaded HRTF Built-In HRTF for sample rate 48000hz, 64-sample filter\n"
            + "[ALSOFT] (II) 1st order + Full HRTF rendering enabled, using \"Built-In HRTF\"\n"
            + "[ALSOFT] (WW) Error generated on device 0x18aa21dcdf0, code 0xa001\n"
            + "[ALSOFT] (EE) Something broke\n";

        [Fact]
        public void The_settings_text_is_one_general_block_with_every_pinned_setting()
        {
            string[] lines = LibrarySettings.Compose().Split('\n');

            Assert.Equal("[general]", lines.Single(line => line.StartsWith("[")));
            foreach (var setting in LibrarySettings.Pinned)
            {
                Assert.Contains(setting.Key + " = " + setting.Value, lines);
            }
        }

        [Fact]
        public void The_settings_pin_what_a_file_elsewhere_could_spoil()
        {
            var pinned = LibrarySettings.Pinned.ToDictionary(setting => setting.Key, setting => setting.Value);

            Assert.Equal("full", pinned["hrtf-mode"]);
            Assert.Equal("Built-In HRTF", pinned["default-hrtf"]);
            Assert.Equal("0", pinned["cf_level"]);
            Assert.True(int.Parse(pinned["sources"]) >= 256);
        }

        [Fact]
        public void A_folder_for_ear_data_is_named_as_the_last_setting_and_ends_with_the_comma_that_keeps_the_librarys_own()
        {
            string[] lines = LibrarySettings.Compose("some folder").TrimEnd('\n').Split('\n');

            Assert.Equal("hrtf-paths = some folder,", lines.Last());
            Assert.DoesNotContain(LibrarySettings.Compose().Split('\n'), line => line.StartsWith("hrtf-paths"));
        }

        [Fact]
        public void The_settings_text_is_plain_letters_so_every_encoding_reads_it_alike()
        {
            Assert.DoesNotContain(LibrarySettings.Compose(), letter => letter > 126 || letter == '\r');
        }

        [Fact]
        public void The_log_names_the_settings_files_in_the_order_they_were_read()
        {
            LibraryLog log = LibraryLog.Parse(Start);

            Assert.Equal(
                new[]
                {
                    "roaming\\alsoft.ini",
                    "game\\bin\\alsoft.ini",
                    "mod\\Logs\\BannerlordAccess.OpenALSoft.ini",
                },
                log.SettingsFiles.Select(file => file.Path));
        }

        [Fact]
        public void Each_file_has_the_settings_it_made_and_a_file_that_set_nothing_has_none()
        {
            LibraryLog log = LibraryLog.Parse(Start);

            Assert.Equal(new[] { "sources=100000", "decoder/hq-mode=true" }, log.SettingsFiles[0].Settings.Select(s => s.Key + "=" + s.Value));
            Assert.Empty(log.SettingsFiles[1].Settings);
            Assert.Equal(new[] { "hrtf-mode=full", "sources=1024" }, log.SettingsFiles[2].Settings.Select(s => s.Key + "=" + s.Value));
        }

        [Fact]
        public void The_log_says_the_version_the_rendering_and_what_went_wrong()
        {
            LibraryLog log = LibraryLog.Parse(Start);

            Assert.Equal("v1.25.2-b2c48f771 master", log.Version);
            Assert.Equal("1st order + Full HRTF rendering enabled, using \"Built-In HRTF\"", log.Rendering);
            Assert.True(log.RendersFullBinaural);
            Assert.Equal(new[] { "Error generated on device 0x18aa21dcdf0, code 0xa001", "Something broke" }, log.Problems);
        }

        [Theory]
        [InlineData("[ALSOFT] (II) Stereo rendering\n", "Stereo rendering", false)]
        [InlineData("[ALSOFT] (II) 2nd order HRTF rendering enabled, using \"Built-In HRTF\"\n", "2nd order HRTF rendering enabled, using \"Built-In HRTF\"", false)]
        [InlineData("[ALSOFT] (II) 1st order + Full HRTF rendering enabled, using \"x\"\n[ALSOFT] (II) Stereo rendering\n", "Stereo rendering", false)]
        public void The_last_rendering_counts_and_only_the_full_one_is_full(string text, string rendering, bool full)
        {
            LibraryLog log = LibraryLog.Parse(text);

            Assert.Equal(rendering, log.Rendering);
            Assert.Equal(full, log.RendersFullBinaural);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not a log line\n\n[ALSOFT] broken\n")]
        public void Text_that_is_no_log_reads_as_an_empty_one(string text)
        {
            LibraryLog log = LibraryLog.Parse(text);

            Assert.Null(log.Version);
            Assert.Null(log.Rendering);
            Assert.Empty(log.SettingsFiles);
            Assert.Empty(log.Problems);
        }

        private static string StartWith(params string[] files)
        {
            // Each entry: a file's path, then its settings as "key=value", separated by "|".
            var text = new System.Text.StringBuilder("[ALSOFT] (II) Initializing library v1.25.2 master\n");
            foreach (string file in files)
            {
                string[] parts = file.Split('|');
                text.Append("[ALSOFT] (II) Loading config ").Append(parts[0]).Append("...\n");
                foreach (string setting in parts.Skip(1))
                {
                    string[] pair = setting.Split('=');
                    text.Append("[ALSOFT] (II)  setting '").Append(pair[0]).Append("' = '").Append(pair[1]).Append("'\n");
                }
            }

            return text.ToString();
        }

        private static string TheModsFile(string folder = "mod\\Logs")
        {
            return folder + "\\" + LibrarySettings.FileName + "|" + string.Join("|", LibrarySettings.Pinned.Select(pin => pin.Key + "=" + pin.Value));
        }

        private const string FullBinaural = "[ALSOFT] (II) 1st order + Full HRTF rendering enabled, using \"Built-In HRTF\"\n";

        [Fact]
        public void The_mods_settings_read_last_and_the_precise_rendering_leave_nothing_to_warn_of()
        {
            LibraryLog start = LibraryLog.Parse(StartWith("game\\bin\\alsoft.ini", TheModsFile()) + FullBinaural);

            LibraryVerdict verdict = LibraryLog.Judge(start, start, fullBinauralAsked: true);

            Assert.Empty(verdict.Warnings);
            Assert.Empty(verdict.Notes);
        }

        [Fact]
        public void A_settings_file_elsewhere_is_named_with_what_it_sets_and_does_not_warn_while_the_mods_file_follows_it()
        {
            LibraryLog start = LibraryLog.Parse(StartWith("roaming\\alsoft.ini|sources=100000|decoder/hq-mode=true", TheModsFile()) + FullBinaural);

            LibraryVerdict verdict = LibraryLog.Judge(start, start, fullBinauralAsked: true);

            Assert.Empty(verdict.Warnings);
            Assert.Equal(
                "another OpenAL settings file on this machine sets sources = 100000, decoder/hq-mode = true; the mod's own settings are read after it",
                verdict.Notes.Single());
        }

        [Fact]
        public void The_mods_file_not_read_at_all_is_a_warning()
        {
            LibraryLog start = LibraryLog.Parse(StartWith("roaming\\alsoft.ini|hrtf-mode=ambi1") + FullBinaural);

            LibraryVerdict verdict = LibraryLog.Judge(start, start, fullBinauralAsked: true);

            Assert.Contains(verdict.Warnings, warning => warning.StartsWith("the sound library did not read the mod's own settings"));
        }

        [Fact]
        public void A_file_read_after_the_mods_is_a_warning_because_it_wins()
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile(), "later\\alsoft.ini|hrtf-mode=ambi1") + FullBinaural);

            LibraryVerdict verdict = LibraryLog.Judge(start, start, fullBinauralAsked: true);

            Assert.Contains(verdict.Warnings, warning => warning.StartsWith("the sound library did not read the mod's own settings"));
        }

        [Fact]
        public void The_mods_file_with_a_pinned_setting_missing_is_a_warning()
        {
            string short_ = "mod\\Logs\\" + LibrarySettings.FileName + "|hrtf-mode=full";
            LibraryLog start = LibraryLog.Parse(StartWith(short_) + FullBinaural);

            Assert.NotEmpty(LibraryLog.Judge(start, start, fullBinauralAsked: true).Warnings);
        }

        [Fact]
        public void A_log_that_says_nothing_about_settings_is_a_warning_not_a_guess()
        {
            LibraryLog nothing = LibraryLog.Parse(FullBinaural);

            LibraryVerdict verdict = LibraryLog.Judge(null, nothing, fullBinauralAsked: true);

            Assert.Equal("the sound library's log does not say which settings it read", verdict.Warnings.Single());
        }

        [Theory]
        [InlineData("[ALSOFT] (II) Stereo rendering\n")]
        [InlineData("[ALSOFT] (II) 2nd order HRTF rendering enabled, using \"Built-In HRTF\"\n")]
        [InlineData("")]
        public void Binaural_asked_for_and_another_rendering_given_is_a_warning(string rendering)
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile()));
            LibraryLog opening = LibraryLog.Parse(rendering);

            LibraryVerdict verdict = LibraryLog.Judge(start, opening, fullBinauralAsked: true);

            Assert.Contains(verdict.Warnings, warning => warning.StartsWith("the binaural rendering is not the precise kind"));
        }

        [Fact]
        public void A_stereo_device_is_not_warned_for_being_stereo()
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile()));
            LibraryLog opening = LibraryLog.Parse("[ALSOFT] (II) Stereo rendering\n");

            Assert.Empty(LibraryLog.Judge(start, opening, fullBinauralAsked: false).Warnings);
        }

        [Fact]
        public void The_librarys_own_warnings_are_counted_in_a_note()
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile()));
            LibraryLog opening = LibraryLog.Parse(FullBinaural + "[ALSOFT] (WW) one\n[ALSOFT] (EE) two\n");

            Assert.Equal("2 warnings from the sound library while opening", LibraryLog.Judge(start, opening, fullBinauralAsked: true).Notes.Single());
        }

        [Fact]
        public void Windows_line_ends_are_read_too()
        {
            LibraryLog log = LibraryLog.Parse(Start.Replace("\n", "\r\n"));

            Assert.Equal(3, log.SettingsFiles.Count);
            Assert.Equal("1024", log.SettingsFiles[2].Settings[1].Value);
            Assert.Equal(2, log.Problems.Count);
        }
    }
}
