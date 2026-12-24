using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BannerlordAccess.Abstractions;
using Xunit;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The tests' two stand-ins of the screen reader write down every call they get, where a
    /// variable names a folder for it (round 169). Two such records are compared to prove that a
    /// change of the code changed nothing that is said, so a record has to be whole and exact.
    ///
    /// The variable is one for the whole process, and other tests run beside these. So no test
    /// sets it here: a stand-in is handed a record of the test's own. Only the variable itself is
    /// tested in a process of its own, whose environment alone has it.
    /// </summary>
    public sealed class SpeechRecordTests : IDisposable
    {
        private const string ThisClass = "BannerlordAccess.Tests.Fakes.SpeechRecordTests";

        internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("speech");

        public void Dispose()
        {
            _scratch.Dispose();
        }

        /// <summary>The lines of the one file in a folder. Each of them ends with a line end, the last one too.</summary>
        internal static string[] LinesIn(string folder)
        {
            string[] lines = File.ReadAllText(Assert.Single(Directory.GetFiles(folder)), Encoding.UTF8).Split('\n');
            Assert.Equal(string.Empty, lines.Last());
            return lines.Take(lines.Length - 1).ToArray();
        }

        [Fact]
        public void The_screen_readers_stand_in_writes_each_line_with_its_priority_and_each_stop_where_it_came()
        {
            using (SpeechRecord record = SpeechRecord.In(_scratch.Path)!)
            {
                var reader = new FakeScreenReader(record);
                reader.Announce("Town menu.", AnnouncementPriority.High);
                reader.Stop();

                // A test may clear the list, to look at what comes next alone.
                reader.Announced.Clear();
                reader.Announce("Row 1.");
                Assert.Equal(new[] { ("Row 1.", AnnouncementPriority.Normal) }, reader.Announced);
            }

            Assert.Equal(
                new[]
                {
                    "[1,\"made\",\"" + ThisClass + "\"]",
                    "[1,\"test\",\"" + nameof(The_screen_readers_stand_in_writes_each_line_with_its_priority_and_each_stop_where_it_came) + "\"]",
                    "[1,\"announce, High\",\"Town menu.\"]",
                    "[1,\"stop\"]",
                    "[1,\"the test looks\"]",
                    "[1,\"announce, Normal\",\"Row 1.\"]",
                    "[1,\"the test looks\"]",
                },
                LinesIn(_scratch.Path));
        }

        [Fact]
        public void The_speech_librarys_stand_in_writes_whether_a_line_cuts_in_each_silence_and_a_line_that_fails()
        {
            using (SpeechRecord record = SpeechRecord.In(_scratch.Path)!)
            {
                var provider = new FakeSpeechProvider(record);
                provider.Speak("Town menu.", interrupt: false);
                provider.Speak("Row 1.", interrupt: true);
                Assert.Equal(2, provider.Spoken.Count);
                provider.Silence();
                provider.ThrowOnSpeak = true;
                Assert.Throws<InvalidOperationException>(() => provider.Speak("Row 2.", interrupt: true));
            }

            Assert.Equal(
                new[]
                {
                    "[1,\"made\",\"" + ThisClass + "\"]",
                    "[1,\"test\",\"" + nameof(The_speech_librarys_stand_in_writes_whether_a_line_cuts_in_each_silence_and_a_line_that_fails) + "\"]",
                    "[1,\"speak\",\"Town menu.\"]",
                    "[1,\"speak, cutting in\",\"Row 1.\"]",
                    "[1,\"the test looks\"]",
                    "[1,\"silence\"]",
                    "[1,\"speak, cutting in\",\"Row 2.\"]",
                    "[1,\"the speech fails\"]",
                },
                LinesIn(_scratch.Path));
        }

        /// <summary>The line is written before anything else of the call runs, and what the call sets off comes behind it.</summary>
        [Fact]
        public void A_line_stands_in_front_of_what_happens_while_it_is_being_spoken()
        {
            using (SpeechRecord record = SpeechRecord.In(_scratch.Path)!)
            {
                var provider = new FakeSpeechProvider(record);
                provider.WhileSpeaking = provider.Silence;
                provider.Speak("Town menu.", interrupt: false);
            }

            Assert.Equal(new[] { "[1,\"speak\",\"Town menu.\"]", "[1,\"silence\"]" }, LinesIn(_scratch.Path).Skip(2));
        }

        /// <summary>
        /// The same words in the same order can come at another moment: a row that was read on a key,
        /// and now with the screen. A test looks between its steps, so its looks tell the two apart,
        /// and a step in which nothing is said counts too.
        /// </summary>
        [Fact]
        public void Each_look_of_the_test_stands_where_it_was_so_the_same_words_at_another_moment_are_seen()
        {
            string Said(string folder, bool withTheScreen)
            {
                using (SpeechRecord record = SpeechRecord.In(Path.Combine(_scratch.Path, folder))!)
                {
                    var reader = new FakeScreenReader(record);
                    reader.Announce("Town menu.");
                    if (withTheScreen)
                    {
                        reader.Announce("Row 1.");
                    }

                    reader.Announced.Clear();
                    if (!withTheScreen)
                    {
                        reader.Announce("Row 1.");
                    }

                    reader.Announced.Clear();
                    reader.Announced.Clear();
                }

                return string.Concat(LinesIn(Path.Combine(_scratch.Path, folder)).Skip(2)
                    .Select(line => line.Contains("Town") ? "T" : line.Contains("Row") ? "R" : line == "[1,\"the test looks\"]" ? "." : line));
            }

            Assert.Equal("T.R..", Said("on a key", withTheScreen: false));
            Assert.Equal("TR...", Said("with the screen", withTheScreen: true));
        }

        /// <summary>
        /// A line of the record is a JSON array in plain ASCII, so a text comes back as it was. Half
        /// of a pair of signs does too, which a text file keeps in no encoding. The texts stand
        /// here and in no attribute, since an attribute does not keep that one either.
        /// </summary>
        [Fact]
        public void Any_text_is_written_so_that_it_can_be_given_back_exactly()
        {
            var written = new Dictionary<string, string>
            {
                ["one\ntwo\r\nthree"] = "\"one\\u000atwo\\u000d\\u000athree\"",
                ["a tab\tand \"quotes\" and \\n"] = "\"a tab\\u0009and \\\"quotes\\\" and \\\\n\"",
                ["caf\u00e9 \u65e5 \u2014 ~\u007f"] = "\"caf\\u00e9 \\u65e5 \\u2014 ~\\u007f\"",
                ["a pair \ud83d\ude00 and half of one \ud83d"] = "\"a pair \\ud83d\\ude00 and half of one \\ud83d\"",
                [" "] = "\" \"",
                [string.Empty] = "\"\"",
            };
            using (SpeechRecord record = SpeechRecord.In(_scratch.Path)!)
            {
                var reader = new FakeScreenReader(record);
                foreach (string text in written.Keys)
                {
                    reader.Announce(text);
                }

                reader.Announce(null!);
            }

            Assert.Equal(
                written.Values.Append("null").Select(text => "[1,\"announce, Normal\"," + text + "]"),
                LinesIn(_scratch.Path).Skip(2));
        }

        /// <summary>
        /// Whoever makes a stand-in, it counts for the class of the test that runs: a class inside the
        /// test class, a helper that several classes share, and a thread that the test starts.
        /// </summary>
        [Fact]
        public void Each_stand_in_has_a_number_of_its_own_and_counts_for_the_test_class_that_runs()
        {
            using (SpeechRecord record = SpeechRecord.In(_scratch.Path)!)
            {
                var here = new FakeScreenReader(record);
                FakeScreenReader inside = Inside.Make(record);
                FakeSpeechProvider shared = SharedByTestClasses.Make(record);
                var thread = new Thread(() => _ = new FakeScreenReader(record));
                thread.Start();
                Assert.True(thread.Join(Limit));
                shared.Silence();
                inside.Stop();
                here.Stop();
            }

            string[] lines = LinesIn(_scratch.Path);
            Assert.Equal(
                new[]
                {
                    "[1,\"made\",\"" + ThisClass + "\"]",
                    "[2,\"made\",\"" + ThisClass + "\"]",
                    "[3,\"made\",\"" + ThisClass + "\"]",
                    "[4,\"made\",\"" + ThisClass + "\"]",
                },
                lines.Take(4));
            Assert.Equal(new[] { "[3,\"silence\"]", "[2,\"stop\"]", "[1,\"stop\"]" }, lines.Skip(4).Where(line => !line.Contains("\"test\"")));
        }

        private static class Inside
        {
            public static FakeScreenReader Make(SpeechRecord record) => new FakeScreenReader(record);
        }

        /// <summary>The suite can run as several processes side by side, all of them with one folder.</summary>
        [Fact]
        public void Each_record_has_a_file_of_its_own_in_the_folder()
        {
            string folder = Path.Combine(_scratch.Path, "made", "for it");
            using (SpeechRecord one = SpeechRecord.In(folder)!)
            using (SpeechRecord other = SpeechRecord.In(folder)!)
            {
                new FakeScreenReader(one).Announce("One.");
                new FakeScreenReader(other).Announce("Other.");
            }

            Assert.Equal(
                new[] { "[1,\"announce, Normal\",\"One.\"]", "[1,\"announce, Normal\",\"Other.\"]" },
                Directory.GetFiles(folder).Select(file => File.ReadAllLines(file).Last()).OrderBy(line => line, StringComparer.Ordinal));
        }

        [Fact]
        public void Lines_that_come_at_the_same_moment_are_whole_and_each_stand_ins_own_are_in_their_order()
        {
            const int StandIns = 64;
            const int Said = 50;
            using (SpeechRecord record = SpeechRecord.In(_scratch.Path)!)
            {
                Parallel.For(0, StandIns, _ =>
                {
                    var reader = new FakeScreenReader(record);
                    for (int line = 0; line < Said; line++)
                    {
                        reader.Announce("Line " + line + ".");
                    }
                });
            }

            ILookup<string, string> ofEach = LinesIn(_scratch.Path)
                .Where(line => line.Contains("announce"))
                .ToLookup(line => line.Substring(0, line.IndexOf(',')), line => line.Substring(line.IndexOf(',')));
            Assert.Equal(StandIns, ofEach.Count);
            string[] asSaid = Enumerable.Range(0, Said).Select(line => ",\"announce, Normal\",\"Line " + line + ".\"]").ToArray();
            Assert.All(ofEach, lines => Assert.Equal(asSaid, lines));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void There_is_no_record_where_no_folder_is_named(string? folder)
        {
            Assert.Null(SpeechRecord.In(folder));
        }

        /// <summary>A test run works in a folder of its own, so a record named from there would lie where nobody looks for it.</summary>
        [Fact]
        public void A_folder_that_is_not_named_from_its_drive_on_is_refused()
        {
            // A name that no run had before this one: what a broken run left behind says nothing here.
            string folder = "speech-" + Guid.NewGuid().ToString("N");

            var refused = Assert.Throws<ArgumentException>(() => SpeechRecord.In(folder));

            Assert.Contains(SpeechRecord.FolderVariable, refused.Message);
            Assert.False(Directory.Exists(folder));
        }

        private const string Script =
            "$ErrorActionPreference = 'Stop'; "
            + "$tests = [Reflection.Assembly]::LoadFrom($env:BLA_PROBE_ASSEMBLY); "
            + "$reader = $tests.CreateInstance('BannerlordAccess.Tests.Fakes.FakeScreenReader'); "
            + "$reader.Announce('Town menu.', 'High'); "
            + "$provider = $tests.CreateInstance('BannerlordAccess.Tests.Fakes.FakeSpeechProvider'); "
            + "$provider.Speak('Row 1.', $true); "
            + "$reader.Stop()";

        /// <summary>
        /// Both stand-ins, made as every test makes them, in a process whose environment has the
        /// variable. Nobody tells the record that the process ends, and every line is in it.
        /// </summary>
        [Fact]
        public void The_variable_turns_the_record_on_for_every_stand_in_of_a_process()
        {
            var info = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + Script + "\"");
            info.EnvironmentVariables["BLA_PROBE_ASSEMBLY"] = Path.Combine(AppContext.BaseDirectory, "BannerlordAccess.Tests.dll");
            info.EnvironmentVariables["BANNERLORDACCESS_SPEECH_RECORD"] = _scratch.Path;

            (int exitCode, string output) = OtherProcess.Run(info, 120000, "The process with the variable");

            Assert.True(exitCode == 0, output);
            Assert.Equal(
                new[] { "[1,\"announce, High\",\"Town menu.\"]", "[2,\"speak, cutting in\",\"Row 1.\"]", "[1,\"stop\"]" },
                LinesIn(_scratch.Path).Where(line => !line.Contains("\"made\"")));
        }
    }

    /// <summary>
    /// The record names the test that a stand-in speaks for, so that whoever reads a difference
    /// finds it. The first lines often come from the constructor of the test class, as here, or
    /// from a thread that a part of the mod runs, and those come from no test that has a name.
    /// </summary>
    public sealed class SpeechRecordOfASetUpTests : IDisposable
    {
        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("speech");
        private readonly SpeechRecord _record;
        private readonly FakeScreenReader _reader;

        public SpeechRecordOfASetUpTests()
        {
            _record = SpeechRecord.In(_scratch.Path)!;
            _reader = new FakeScreenReader(_record);
            _reader.Announce("Set up.");
        }

        public void Dispose()
        {
            _record.Dispose();
            _scratch.Dispose();
        }

        [Fact]
        public void The_test_is_named_once_in_front_of_the_first_line_that_comes_from_it()
        {
            var thread = new Thread(_reader.Stop);
            thread.Start();
            Assert.True(thread.Join(SpeechRecordTests.Limit));
            _reader.Announce("Row 1.");
            _reader.Announce("Row 2.");
            _record.Dispose();

            Assert.Equal(
                new[]
                {
                    "[1,\"made\",\"BannerlordAccess.Tests.Fakes.SpeechRecordOfASetUpTests\"]",
                    "[1,\"announce, Normal\",\"Set up.\"]",
                    "[1,\"stop\"]",
                    "[1,\"test\",\"" + nameof(The_test_is_named_once_in_front_of_the_first_line_that_comes_from_it) + "\"]",
                    "[1,\"announce, Normal\",\"Row 1.\"]",
                    "[1,\"announce, Normal\",\"Row 2.\"]",
                },
                SpeechRecordTests.LinesIn(_scratch.Path));
        }
    }

    /// <summary>A maker of stand-ins outside every test class, as the tests have some.</summary>
    internal static class SharedByTestClasses
    {
        public static FakeSpeechProvider Make(SpeechRecord record) => new FakeSpeechProvider(record);
    }
}
