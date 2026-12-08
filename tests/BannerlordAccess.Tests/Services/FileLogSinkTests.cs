using System;
using System.IO;
using System.Linq;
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
            return writer.Lines.Select(line => line.Substring("yyyy-MM-dd HH:mm:ss.fff ".Length)).ToArray();
        }
    }
}
