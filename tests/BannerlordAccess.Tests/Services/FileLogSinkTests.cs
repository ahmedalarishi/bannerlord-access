using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What the log says about its own slow lines (rounds 121 and 124): one line right behind
    /// the slow one, which is not timed itself, and a count as the session's last line. And
    /// whatever fails in there, nobody who logs hears of it.
    ///
    /// And what the file keeps to itself (round 127): a path into a folder of the user's own
    /// is written by the folder's short name, in every line. Before any other line the log
    /// says what a reader has to know of the log itself: that the session before was not
    /// kept, and that a folder of the user's own could not be learned.
    /// </summary>
    public class FileLogSinkTests
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

        private readonly FakeCostClock _clock = new FakeCostClock();

        [Fact]
        public void A_line_that_was_slow_to_write_is_followed_by_one_that_says_so()
        {
            var writer = new FakeSlowWriter(_clock);
            writer.NextLinesTake(245);
            var sink = new FileLogSink(writer, OnTheGamesThread());

            sink.Write(LogLevel.Debug, "Spoke [Interrupt]: Tavern.");
            sink.Write(LogLevel.Debug, "Spoke [Interrupt]: Smithy.");

            Assert.Equal(
                new[]
                {
                    "[Debug  ] Spoke [Interrupt]: Tavern.",
                    "[Info   ] Slow log line: 0.0 ms waiting for the log, 0.0 ms making the line, 245.0 ms writing it, on the game's thread. Garbage collections meanwhile: 0, of them full: 0.",
                    "[Debug  ] Spoke [Interrupt]: Smithy.",
                },
                WithoutStamps(writer));
        }

        /// <summary>
        /// What the first sighting of round 124 was: a thread came back from reading the clock
        /// into a running garbage collection and waited there, before the line was made. The
        /// note called those 19.3 ms "writing it", and so raised the bar for a slow write.
        /// </summary>
        [Fact]
        public void A_wait_that_falls_before_the_write_is_not_called_writing()
        {
            var writer = new FakeSlowWriter(_clock);
            int readings = 0;
            var cost = new OutputCost(() =>
            {
                ClockReading reading = _clock.Read();

                // The first reading begins the key press, the second is taken when the line
                // is asked for, the third inside the log's lock.
                if (++readings == 3)
                {
                    _clock.Milliseconds += 19.3;
                    _clock.Collections++;
                }

                return reading;
            });
            cost.BeginKeyPress();
            var sink = new FileLogSink(writer, cost);

            sink.Write(LogLevel.Info, "Sound library prepared.");

            Assert.Equal(
                new[]
                {
                    "[Info   ] Sound library prepared.",
                    "[Info   ] Slow log line: 0.0 ms waiting for the log, 19.3 ms making the line, 0.0 ms writing it, on the game's thread. Garbage collections meanwhile: 1, of them full: 0.",
                },
                WithoutStamps(writer));
        }

        [Fact]
        public void The_line_about_a_slow_line_is_not_timed_itself()
        {
            // Each line slower than the one before, the mod's own among them.
            var writer = new FakeSlowWriter(_clock);
            writer.NextLinesTake(10, 20, 30, 40, 50, 60);
            var sink = new FileLogSink(writer, OnTheGamesThread());

            sink.Write(LogLevel.Info, "first");
            sink.Write(LogLevel.Info, "second");

            string[] lines = WithoutStamps(writer);
            Assert.Equal(4, lines.Length);
            Assert.Equal("[Info   ] first", lines[0]);
            Assert.Contains(" 10.0 ms writing it,", lines[1]);
            Assert.Equal("[Info   ] second", lines[2]);
            Assert.Contains("Slow log line: 0.0 ms waiting for the log, 0.0 ms making the line, 30.0 ms writing it,", lines[3]);
        }

        [Fact]
        public void The_wait_for_another_threads_line_is_told_from_the_write()
        {
            using var holdsTheLog = new ManualResetEventSlim();
            using var stoodInLine = new ManualResetEventSlim();
            using var letGo = new ManualResetEventSlim();
            var writer = new FakeSlowWriter(_clock)
            {
                WhileWriting = line =>
                {
                    if (line.EndsWith("first", StringComparison.Ordinal))
                    {
                        holdsTheLog.Set();
                        letGo.Wait(Limit);
                    }
                },
            };
            var sink = new FileLogSink(writer, new OutputCost(() =>
            {
                ClockReading reading = _clock.Read();
                if (Thread.CurrentThread.Name == "second")
                {
                    stoodInLine.Set();
                }

                return reading;
            }));

            var first = new Thread(() => sink.Write(LogLevel.Info, "first"));
            first.Start();
            Assert.True(holdsTheLog.Wait(Limit));
            var second = new Thread(() => sink.Write(LogLevel.Info, "second")) { Name = "second" };
            second.Start();
            Assert.True(stoodInLine.Wait(Limit));
            _clock.Milliseconds = 20;
            letGo.Set();
            Assert.True(first.Join(Limit));
            Assert.True(second.Join(Limit));

            string[] lines = WithoutStamps(writer);
            Assert.Equal(4, lines.Length);
            Assert.Equal("[Info   ] first", lines[0]);
            Assert.Contains(
                "Slow log line: 0.0 ms waiting for the log, 0.0 ms making the line, 20.0 ms writing it, on thread " + first.ManagedThreadId + ".",
                lines[1]);
            Assert.Equal("[Info   ] second", lines[2]);
            Assert.Contains(
                "Slow log line: 20.0 ms waiting for the log, 0.0 ms making the line, 0.0 ms writing it, on the thread 'second'.",
                lines[3]);
        }

        /// <summary>
        /// The notes come only for a line slower than any before it. How often the game was
        /// kept is what the session's last line says (round 124).
        /// </summary>
        [Fact]
        public void The_last_line_of_a_session_counts_the_lines_that_kept_the_game()
        {
            // Four lines; the second and the fourth are slow, and each note is a line of the file too.
            var writer = new FakeSlowWriter(_clock);
            writer.NextLinesTake(0, 12, 0, 0, 214.4);
            var sink = new FileLogSink(writer, OnTheGamesThread());

            sink.Write(LogLevel.Debug, "one");
            sink.Write(LogLevel.Debug, "two");
            sink.Write(LogLevel.Debug, "three");
            sink.Write(LogLevel.Debug, "four");
            sink.Dispose();

            string[] lines = WithoutStamps(writer);
            Assert.Equal(7, lines.Length);
            Assert.Equal(
                "[Info   ] Log lines this session: 4. On the game's thread, lines over 1 ms: 2, of them over 8 ms: 2, over 50 ms: 1, over 200 ms: 1. The slowest took 214.4 ms.",
                lines[6]);
        }

        /// <summary>A file that is closed takes no line: the second close writes nothing and throws nothing.</summary>
        [Fact]
        public void A_log_that_is_closed_twice_counts_once()
        {
            var writer = new FakeSlowWriter(_clock);
            var sink = new FileLogSink(writer, OnTheGamesThread());
            sink.Write(LogLevel.Info, "one");

            sink.Dispose();
            Assert.Null(Record.Exception(() => sink.Dispose()));

            Assert.Equal(2, writer.Lines.Count);
        }

        [Fact]
        public void A_failing_file_or_clock_is_never_thrown_at_the_one_who_logs()
        {
            var closed = new FakeSlowWriter(_clock);
            closed.Dispose();
            var noFile = new FileLogSink(closed, new OutputCost(_clock.Read));
            var noClock = new FileLogSink(new FakeSlowWriter(_clock), new OutputCost(() => throw new InvalidOperationException()));

            Assert.Null(Record.Exception(() => noFile.Write(LogLevel.Info, "lost")));
            Assert.Null(Record.Exception(() => noClock.Write(LogLevel.Info, "lost")));
            Assert.Null(Record.Exception(() => noFile.Dispose()));
            Assert.Null(Record.Exception(() => noClock.Dispose()));
        }

        [Fact]
        public void A_folder_that_cannot_be_made_gives_no_log_and_says_why()
        {
            using (var folder = new ManyScriptsFolder("nolog"))
            {
                // A file stands where the folder would have to be.
                string taken = folder.File("taken");
                File.WriteAllText(taken, "");

                FileLogSink? sink = FileLogSink.TryCreate(Path.Combine(taken, "Logs"), null, out string? failure);

                Assert.Null(sink);

                // The kind of failure first, then what Windows says of it.
                Assert.Matches("^[A-Za-z]+Exception: \\S", failure ?? "");
            }
        }

        [Fact]
        public void A_folder_that_takes_the_log_gives_no_reason()
        {
            using (var folder = new ManyScriptsFolder("alog"))
            {
                using (FileLogSink? sink = FileLogSink.TryCreate(Path.Combine(folder.Path, "Logs"), null, out string? failure))
                {
                    Assert.NotNull(sink);
                    Assert.Null(failure);
                }

                Assert.True(File.Exists(Path.Combine(folder.Path, "Logs", FileLogSink.FileName)));
            }
        }

        [Fact]
        public void A_path_into_a_folder_of_the_users_own_is_written_short_in_the_file()
        {
            var writer = new FakeSlowWriter(_clock);
            var sink = new FileLogSink(
                writer,
                new OutputCost(_clock.Read),
                PrivateFolders.Of((PrivateFolders.UsersFolder, @"C:\Users\Someone"), (PrivateFolders.RoamingAppData, @"C:\Users\Someone\AppData\Roaming")));

            sink.Write(LogLevel.Info, @"Sound library settings: C:\Users\Someone\AppData\Roaming\alsoft.ini (not there, or it sets nothing)");
            sink.Write(LogLevel.Warning, @"The settings could not be saved: Access to the path 'C:\Users\Someone\settings.txt' is denied.");

            Assert.Equal(
                new[]
                {
                    @"[Info   ] Sound library settings: %APPDATA%\alsoft.ini (not there, or it sets nothing)",
                    @"[Warning] The settings could not be saved: Access to the path '%USERPROFILE%\settings.txt' is denied.",
                },
                WithoutStamps(writer));
        }

        /// <summary>
        /// The call that the mod makes when the game starts. Nothing is handed to it, so
        /// nothing can be left out: the log it opens knows the folders of this computer's
        /// user. The folder comes from the environment here, which the mod does not ask.
        /// </summary>
        [Fact]
        public void The_log_that_a_session_opens_writes_the_folders_of_this_computers_user_short()
        {
            string? user = Environment.GetEnvironmentVariable("USERPROFILE");
            Assert.False(string.IsNullOrWhiteSpace(user), "The environment has no variable USERPROFILE to hold the log against.");

            using (var folder = new ManyScriptsFolder("short"))
            {
                string logs = Path.Combine(folder.Path, "Logs");
                using (FileLogSink? sink = FileLogSink.TryCreate(logs, OnAClockThatStandsStill(), out _))
                {
                    Assert.NotNull(sink);
                    sink!.Write(LogLevel.Info, "Loading config " + user + @"\Music\alsoft.ini...");
                }

                string[] lines = WithoutStamps(File.ReadAllLines(Path.Combine(logs, FileLogSink.FileName), Encoding.UTF8));
                Assert.True(
                    lines[0] == @"[Info   ] Loading config %USERPROFILE%\Music\alsoft.ini...",
                    "The log's first line does not name the user's folder by its short name.");
                Assert.True(
                    lines.All(line => line.IndexOf(user!, StringComparison.OrdinalIgnoreCase) < 0),
                    "A line of the log holds the path of the user's folder.");
            }
        }

        /// <summary>A log folder as two sessions left it: the last session's log, and the one before it under the older name.</summary>
        /// <returns>The folder.</returns>
        private static string TheLogsThatTwoSessionsLeft(ManyScriptsFolder folder, out string log, out string older)
        {
            string logs = Path.Combine(folder.Path, "Logs");
            Directory.CreateDirectory(logs);
            log = Path.Combine(logs, FileLogSink.FileName);
            older = Path.Combine(logs, FileLogSink.PreviousFileName);
            File.WriteAllText(log, "the session before");
            File.WriteAllText(older, "an older session");
            return logs;
        }

        /// <summary>
        /// The log of the session before is moved aside when a new one opens. Where that
        /// fails, the new log is written over it. Until round 127 that happened without a
        /// word, and whoever read the two files took the older one for the session before.
        /// </summary>
        [Fact]
        public void A_session_whose_log_could_not_be_kept_is_named_in_the_new_logs_first_line()
        {
            using (var folder = new ManyScriptsFolder("notkept"))
            {
                string logs = TheLogsThatTwoSessionsLeft(folder, out string log, out string older);

                // Another program holds the older log, so it cannot make room.
                using (new FileStream(older, FileMode.Open, FileAccess.Read, FileShare.None))
                using (FileLogSink? sink = FileLogSink.TryCreate(logs, OnAClockThatStandsStill(), PrivateFolders.Of(("<scratch>", folder.Path)), out string? failure))
                {
                    Assert.NotNull(sink);
                    Assert.Null(failure);
                    sink!.Write(LogLevel.Info, "the new session");
                }

                string[] lines = WithoutStamps(File.ReadAllLines(log, Encoding.UTF8));
                Assert.StartsWith(
                    "[Warning] The log of the session before this one was not kept. " + FileLogSink.PreviousFileName
                    + " is from an older session. The reason: IOException: ",
                    lines[0]);

                // The reason names the file that was held, and its folder passes the same place as every line.
                Assert.Contains(@"<scratch>\Logs\" + FileLogSink.PreviousFileName, lines[0]);
                Assert.DoesNotContain(folder.Path, lines[0]);
                Assert.Equal("[Info   ] the new session", lines[1]);
                Assert.Equal("an older session", File.ReadAllText(older));
            }
        }

        /// <summary>The older log made room, and then the last one could not be moved: no file is left that could be taken for it.</summary>
        [Fact]
        public void A_session_whose_log_could_not_be_moved_leaves_no_older_log_to_speak_of()
        {
            using (var folder = new ManyScriptsFolder("notmoved"))
            {
                string logs = TheLogsThatTwoSessionsLeft(folder, out string log, out string older);

                // Another program reads the last log and lets others write to it, but not move it.
                using (new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (FileLogSink? sink = FileLogSink.TryCreate(logs, OnAClockThatStandsStill(), PrivateFolders.None, out string? failure))
                {
                    Assert.True(sink != null, "The log could not be opened: " + failure);
                    sink!.Write(LogLevel.Info, "the new session");
                }

                string[] lines = WithoutStamps(File.ReadAllLines(log, Encoding.UTF8));
                Assert.StartsWith("[Warning] The log of the session before this one was not kept. The reason: IOException: ", lines[0]);
                Assert.Equal("[Info   ] the new session", lines[1]);
                Assert.False(File.Exists(older));
            }
        }

        [Fact]
        public void A_session_whose_log_was_kept_begins_with_its_own_first_line()
        {
            using (var folder = new ManyScriptsFolder("kept"))
            {
                string logs = Path.Combine(folder.Path, "Logs");
                Directory.CreateDirectory(logs);
                string log = Path.Combine(logs, FileLogSink.FileName);
                File.WriteAllText(log, "the session before");

                using (FileLogSink? sink = FileLogSink.TryCreate(logs, OnAClockThatStandsStill(), PrivateFolders.None, out _))
                {
                    sink!.Write(LogLevel.Info, "the new session");
                }

                Assert.Equal("[Info   ] the new session", WithoutStamps(File.ReadAllLines(log, Encoding.UTF8))[0]);
                Assert.Equal("the session before", File.ReadAllText(Path.Combine(logs, FileLogSink.PreviousFileName)));
            }
        }

        [Fact]
        public void A_folder_of_the_users_own_that_Windows_did_not_name_is_said_before_any_other_line()
        {
            using (var folder = new ManyScriptsFolder("unknown"))
            {
                string logs = Path.Combine(folder.Path, "Logs");
                PrivateFolders folders = PrivateFolders.Of((PrivateFolders.UsersFolder, null), (PrivateFolders.Documents, ""));
                using (FileLogSink? sink = FileLogSink.TryCreate(logs, OnAClockThatStandsStill(), folders, out _))
                {
                    sink!.Write(LogLevel.Info, "the session");
                }

                Assert.Equal(
                    new[]
                    {
                        "[Warning] Windows did not say where %USERPROFILE% lies. A path into it stands in this log in full.",
                        "[Warning] Windows did not say where <Documents> lies. A path into it stands in this log in full.",
                        "[Info   ] the session",
                    },
                    WithoutStamps(File.ReadAllLines(Path.Combine(logs, FileLogSink.FileName), Encoding.UTF8)).Take(3));
            }
        }

        /// <summary>
        /// For a test that opens a real file and looks at where a line stands in it. By the
        /// real clock, a write that the machine kept waiting adds a line of its own behind
        /// it, and the lines after it stand one further down: such a test failed once in a
        /// run of the whole suite. By this clock no time passes, so no line is slow.
        /// </summary>
        private OutputCost OnAClockThatStandsStill()
        {
            return new OutputCost(_clock.Read);
        }

        /// <summary>The clock of a test, with this thread as the one the game's keys come on.</summary>
        private OutputCost OnTheGamesThread()
        {
            var cost = new OutputCost(_clock.Read);
            cost.BeginKeyPress();
            return cost;
        }

        /// <summary>The lines without the date and the time each begins with.</summary>
        private static string[] WithoutStamps(FakeSlowWriter writer)
        {
            return WithoutStamps(writer.Lines);
        }

        private static string[] WithoutStamps(System.Collections.Generic.IEnumerable<string> lines)
        {
            return lines.Select(line => line.Substring("yyyy-MM-dd HH:mm:ss.fff ".Length)).ToArray();
        }
    }
}
