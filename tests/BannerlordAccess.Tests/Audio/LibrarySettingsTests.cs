using System.Collections.Generic;
using System.Linq;
using System.Text;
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

        /// <summary>
        /// The lines in which the library lists the machine's sound devices, as its Windows
        /// way of sound writes them: the name, and two numbers of the system's own.
        /// </summary>
        private const string Devices =
            "[ALSOFT] (II) Got device \"Planted Headset (Somebody's Buds)\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"\n"
            + "[ALSOFT] (II) Got device \"Speakers (Planted Audio)\", \"{66666666-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{66666666-2222-3333-4444-555555555555}\"\n"
            + "[ALSOFT] (II) Created device 0x18aa21dcdf0, \"OpenAL Soft on Planted Headset (Somebody's Buds)\"\n";

        /// <summary>
        /// The mod writes the library's warnings into its own log word for word, and the
        /// library names a device in several of them (read from the library's own file,
        /// round 127). A headset's name can hold a person's.
        /// </summary>
        [Fact]
        public void What_the_library_says_went_wrong_names_no_sound_device()
        {
            LibraryLog log = LibraryLog.Parse(
                Devices
                + "[ALSOFT] (WW) Failed to open device \"Planted Headset (Somebody's Buds)\": 0x88890008\n"
                + "[ALSOFT] (EE) Device \"Speakers (Planted Audio)\" not found\n"
                + "[ALSOFT] (EE) Failed to reopen playback device: OpenAL Soft on Planted Headset (Somebody's Buds)\n");

            Assert.Equal(
                new[]
                {
                    "Failed to open device \"<sound device>\": 0x88890008",
                    "Device \"<sound device>\" not found",
                    "Failed to reopen playback device: <sound device>",
                },
                log.Problems);
        }

        /// <summary>Each is a line of the library's own, with its place for a device's name; the first three are its three ways of sound on Windows.</summary>
        [Theory]
        [InlineData("Got device \"Planted Headset\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"")]
        [InlineData("Got device \"Planted Headset\", GUID \"{11111111-2222-3333-4444-555555555555}\"")]
        [InlineData("Got device \"Planted Headset\", ID 0")]
        [InlineData("Removing device \"Planted Headset\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"")]
        [InlineData("Opening playback device \"Planted Headset\"")]
        [InlineData("Opening capture device \"Planted Headset\"")]
        [InlineData("Created device 0x18aa21dcdf0, \"Planted Headset\"")]
        [InlineData("Created capture device 0x18aa21dcdf0, \"Planted Headset\"")]
        [InlineData("Reopened device 0x18aa21dcdf0, \"Planted Headset\"")]
        [InlineData("Got device: Planted Headset = system:playback_")]
        [InlineData("Got custom device: Planted Headset = system:playback_")]
        [InlineData("Customized device name: Planted Headset = system:playback_")]
        public void A_sound_device_is_known_from_every_line_in_which_the_library_names_one(string line)
        {
            LibraryLog log = LibraryLog.Parse("[ALSOFT] (II) " + line + "\n[ALSOFT] (EE) Device \"Planted Headset\" not found\n");

            Assert.Equal(new[] { "Device \"<sound device>\" not found" }, log.Problems);
        }

        [Fact]
        public void A_name_with_a_quotation_mark_and_a_comma_in_it_is_taken_whole()
        {
            LibraryLog log = LibraryLog.Parse(
                "[ALSOFT] (II) Got device \"Dana \"The Ear\", Buds\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"\n"
                + "[ALSOFT] (WW) Failed to open device \"Dana \"The Ear\", Buds\": 0x88890008\n");

            Assert.Equal(new[] { "Failed to open device \"<sound device>\": 0x88890008" }, log.Problems);
        }

        /// <summary>A line that ends with the name has no part of its own after it: what looks like one belongs to the name.</summary>
        [Theory]
        [InlineData("Opening playback device \"Dana \"The Ear\", \"Buds\"\"")]
        [InlineData("Opening capture device \"Dana \"The Ear\", \"Buds\"\"")]
        [InlineData("Created device 0x18aa21dcdf0, \"Dana \"The Ear\", \"Buds\"\"")]
        public void A_name_with_marks_and_commas_in_it_is_taken_whole_where_the_line_ends_with_it(string line)
        {
            LibraryLog log = LibraryLog.Parse(
                "[ALSOFT] (II) " + line + "\n[ALSOFT] (WW) Failed to open device \"Dana \"The Ear\", \"Buds\"\": 0x88890008\n");

            Assert.Equal(new[] { "Failed to open device \"<sound device>\": 0x88890008" }, log.Problems);
        }

        /// <summary>
        /// The library lists the sound devices when the first device opens. A warning at a
        /// later opening can name one of them, and that opening's own lines do not list it.
        /// </summary>
        [Fact]
        public void A_device_that_an_earlier_opening_listed_is_taken_out_of_what_a_later_one_says()
        {
            LibraryLog.ReadAtOpening(
                Start + Devices,
                "[ALSOFT] (WW) Device \"Speakers (Planted Audio)\" not found\n",
                out _,
                out LibraryLog opening);

            Assert.Equal(new[] { "Device \"<sound device>\" not found" }, opening.Problems);
        }

        /// <summary>The library names its settings files once in a process, when it starts.</summary>
        [Fact]
        public void A_later_opening_still_knows_the_settings_files_of_the_librarys_start()
        {
            LibraryLog.ReadAtOpening(Start, FullBinaural, out LibraryLog? start, out LibraryLog opening);

            Assert.Equal(3, start!.SettingsFiles.Count);
            Assert.Empty(opening.SettingsFiles);
            Assert.True(opening.RendersFullBinaural);
        }

        [Fact]
        public void What_went_wrong_at_an_earlier_opening_is_not_said_again_at_a_later_one()
        {
            LibraryLog.ReadAtOpening(Start, "[ALSOFT] (WW) Something new\n", out _, out LibraryLog opening);

            Assert.Equal(new[] { "Something new" }, opening.Problems);
        }

        [Fact]
        public void The_first_opening_finds_the_start_in_its_own_lines()
        {
            LibraryLog.ReadAtOpening("", Start, out LibraryLog? start, out LibraryLog opening);

            Assert.Equal(3, start!.SettingsFiles.Count);
            Assert.Equal(2, opening.Problems.Count);
        }

        [Fact]
        public void A_log_that_never_named_a_settings_file_has_no_start()
        {
            LibraryLog.ReadAtOpening(FullBinaural, FullBinaural, out LibraryLog? start, out _);

            Assert.Null(start);
        }

        /// <summary>
        /// What the sound device's adapter does at each opening: it hands in the file as it
        /// stands, and how much of it the openings before have read. The answer is how much
        /// is read now.
        /// </summary>
        [Fact]
        public void Each_opening_reads_on_from_where_the_one_before_it_stopped()
        {
            byte[] atTheFirst = Encoding.UTF8.GetBytes(Start + Devices);
            byte[] atTheSecond = Encoding.UTF8.GetBytes(Start + Devices + "[ALSOFT] (WW) Device \"Speakers (Planted Audio)\" not found\n");

            long read = LibraryLog.ReadAtOpening(atTheFirst, 0, out LibraryLog? firstStart, out LibraryLog first);
            Assert.Equal(atTheFirst.Length, read);
            Assert.Equal(3, firstStart!.SettingsFiles.Count);
            Assert.Equal(2, first.Problems.Count);

            read = LibraryLog.ReadAtOpening(atTheSecond, read, out LibraryLog? secondStart, out LibraryLog second);
            Assert.Equal(atTheSecond.Length, read);
            Assert.Equal(3, secondStart!.SettingsFiles.Count);
            Assert.Equal(new[] { "Device \"<sound device>\" not found" }, second.Problems);
        }

        /// <summary>The place is counted in the file's bytes. A letter outside the plain ones takes more than one.</summary>
        [Fact]
        public void What_was_read_is_counted_in_bytes_so_letters_of_many_scripts_before_it_move_nothing()
        {
            string before = "[ALSOFT] (II) Loading config C:\\\u0416\u03bb\u65e5\u0628\u05d0\u00e9\\alsoft.ini...\n";
            string after = "[ALSOFT] (WW) Something new\n";

            LibraryLog.ReadAtOpening(Encoding.UTF8.GetBytes(before + after), Encoding.UTF8.GetByteCount(before), out LibraryLog? start, out LibraryLog opening);

            Assert.Equal(new[] { "Something new" }, opening.Problems);
            Assert.Empty(opening.SettingsFiles);
            Assert.Equal("C:\\\u0416\u03bb\u65e5\u0628\u05d0\u00e9\\alsoft.ini", Assert.Single(start!.SettingsFiles).Path);
        }

        /// <summary>The library only writes on in a process. Should the file ever be shorter than what was read, nothing in it counts as new.</summary>
        [Fact]
        public void A_file_that_is_shorter_than_what_was_read_has_nothing_new()
        {
            byte[] file = Encoding.UTF8.GetBytes(Start);

            long read = LibraryLog.ReadAtOpening(file, file.Length + 500, out LibraryLog? start, out LibraryLog opening);

            Assert.Equal(file.Length, read);
            Assert.Empty(opening.Problems);
            Assert.Equal(3, start!.SettingsFiles.Count);
        }

        [Fact]
        public void A_warning_that_stands_before_the_line_that_names_the_device_loses_the_name_too()
        {
            LibraryLog log = LibraryLog.Parse("[ALSOFT] (WW) Device \"Speakers (Planted Audio)\" not found\n" + Devices);

            Assert.Equal(new[] { "Device \"<sound device>\" not found" }, log.Problems);
        }

        /// <summary>A settings file elsewhere on the machine is the player's own, and the mod writes what it sets into its log.</summary>
        [Fact]
        public void What_a_settings_file_sets_and_the_rendering_name_no_sound_device_either()
        {
            LibraryLog log = LibraryLog.Parse(
                Devices
                + "[ALSOFT] (II) Loading config roaming\\alsoft.ini...\n"
                + "[ALSOFT] (II)  setting 'device' = 'Speakers (Planted Audio)'\n"
                + "[ALSOFT] (II) Stereo rendering on Speakers (Planted Audio)\n");

            Assert.Equal("<sound device>", Assert.Single(Assert.Single(log.SettingsFiles).Settings).Value);
            Assert.Equal("Stereo rendering on <sound device>", log.Rendering);
        }

        /// <summary>A name of blanks alone is no name: taken out, it would take every such blank out of the library's words.</summary>
        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void A_device_without_a_name_changes_nothing(string name)
        {
            LibraryLog log = LibraryLog.Parse(
                "[ALSOFT] (II) Got device \"" + name + "\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"\n"
                + "[ALSOFT] (WW) Something  broke\n");

            Assert.Equal(new[] { "Something  broke" }, log.Problems);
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

        // ---- a log that two of the library's threads wrote at once ------------------------------------
        //
        // The library writes its log from more than one thread and does not hold the file while it
        // writes. Measured in round 131, at a device's first opening: when its thread that watches
        // for devices wrote at the same moment, a line lost its start, a piece of a line stood alone,
        // or a line was written twice, and once a line was lost whole.

        [Theory]
        [InlineData("SOFT] (II) Got device \"Speakers (Planted Audio)\", \"{1}\", \"{2}\"\n")]
        [InlineData("501\n")]
        [InlineData("[ALSOFT] (II) ALC_FORMAT_TYPE_SOFT = 0x1406[ALSOFT] (II) ALC_FREQUENCY = 48000\n")]
        [InlineData("\n")]
        public void A_line_the_library_cannot_have_written_as_it_stands_is_damage(string damaged)
        {
            Assert.Equal(1, LibraryLog.Parse(FullBinaural + damaged + FullBinaural).DamagedLines);
        }

        /// <summary>A message over several lines goes on indented, or after "-> ", and one of them ends with an empty line: read from the texts in the library's own file, v1.25.2.</summary>
        [Theory]
        [InlineData("[ALSOFT] (II) Device mix format:\n    FormatTag      = 0xfffe\n    Channels       = 8\n")]
        [InlineData("[ALSOFT] (WW) Queueing buffer with mismatched format\n  Expected: 44100hz, Mono, Float32 ; Got: 48000hz, Stereo, Float32\n\n")]
        [InlineData("[ALSOFT] (WW) Debug message too long (5000 >= 4096):\n-> what was said\n")]
        public void A_message_over_several_lines_is_no_damage(string message)
        {
            Assert.Equal(0, LibraryLog.Parse(Start + message + Start).DamagedLines);
            Assert.Equal(0, LibraryLog.Parse((Start + message + Start).Replace("\n", "\r\n")).DamagedLines);
        }

        [Fact]
        public void A_line_the_library_is_still_writing_is_no_damage_and_neither_is_its_rest()
        {
            Assert.Equal(0, LibraryLog.Parse(FullBinaural + "[ALSOF").DamagedLines);

            LibraryLog.ReadAtOpening(
                Start + "[ALSOFT] (II) Post-reset: Stereo, Float32, 480",
                "00hz, 512 / 1536 buffer\n" + FullBinaural,
                out _,
                out LibraryLog opening);

            Assert.Equal(0, opening.DamagedLines);
            Assert.True(opening.RendersFullBinaural);
        }

        /// <summary>A device named in a line that another line ran into is still known, and taken out of what the library says.</summary>
        [Fact]
        public void Two_lines_run_into_one_are_both_read()
        {
            LibraryLog log = LibraryLog.Parse(
                "[ALSOFT] (II) ALC_FORMAT_TYPE_SOFT = 0x1406"
                + "[ALSOFT] (II) Got device \"Planted Headset (Somebody's Buds)\", \"{11111111-2222-3333-4444-555555555555}\", \"{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}\"\n"
                + "[ALSOFT] (WW) Failed to reopen Planted Headset (Somebody's Buds)\n");

            Assert.Equal("Failed to reopen " + LibraryLog.SoundDevice, log.Problems.Single());
            Assert.Equal(1, log.DamagedLines);
        }

        [Fact]
        public void A_damaged_opening_without_its_rendering_is_not_confirmed_rather_than_warned_of()
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile()));
            LibraryLog opening = LibraryLog.Parse("[ALSOFT] (II) Post-reset: Stereo, Float32, 48000hz, 0 / 0 buffer\n501\n");

            LibraryVerdict verdict = LibraryLog.Judge(start, opening, fullBinauralAsked: true);

            Assert.Empty(verdict.Warnings);
            Assert.Equal(
                new[]
                {
                    "the binaural rendering is not confirmed as the precise kind: the sound library's log was damaged while opening",
                    "one damaged line in the sound library's log while opening",
                },
                verdict.Notes);
        }

        /// <summary>The library said which rendering it gives: damage elsewhere in the stretch changes nothing of that.</summary>
        [Fact]
        public void A_damaged_opening_that_names_another_rendering_still_warns()
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile()));
            LibraryLog opening = LibraryLog.Parse("501\n[ALSOFT] (II) 2nd order HRTF rendering enabled, using \"Built-In HRTF\"\n");

            LibraryVerdict verdict = LibraryLog.Judge(start, opening, fullBinauralAsked: true);

            Assert.Contains(verdict.Warnings, warning => warning.StartsWith("the binaural rendering is not the precise kind"));
        }

        [Fact]
        public void Damage_beside_the_rendering_is_counted_and_nothing_more()
        {
            LibraryLog start = LibraryLog.Parse(StartWith(TheModsFile()));
            LibraryLog opening = LibraryLog.Parse("501\nSOFT] (II) Got device \"Speakers (Planted Audio)\", \"{1}\", \"{2}\"\n" + FullBinaural);

            LibraryVerdict verdict = LibraryLog.Judge(start, opening, fullBinauralAsked: true);

            Assert.Empty(verdict.Warnings);
            Assert.Equal("2 damaged lines in the sound library's log while opening", verdict.Notes.Single());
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
