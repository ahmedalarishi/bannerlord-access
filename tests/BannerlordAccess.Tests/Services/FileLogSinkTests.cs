using System;
using System.Linq;
using System.Threading;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What the log says about its own slow lines (round 121): one line right behind the slow
    /// one, which is not timed itself. And whatever fails in there, nobody who logs hears of it.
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
            var sink = new FileLogSink(writer, new OutputCost(_clock.Read));

            sink.Write(LogLevel.Debug, "Spoke [Interrupt]: Tavern.");
            sink.Write(LogLevel.Debug, "Spoke [Interrupt]: Smithy.");

            Assert.Equal(
                new[]
                {
                    "[Debug  ] Spoke [Interrupt]: Tavern.",
                    "[Info   ] Slow log write: 0.0 ms waiting for the log, 245.0 ms writing it. Garbage collections meanwhile: 0, of them full: 0.",
                    "[Debug  ] Spoke [Interrupt]: Smithy.",
                },
                WithoutStamps(writer));
        }

        [Fact]
        public void The_line_about_a_slow_write_is_not_timed_itself()
        {
            // Each line slower than the one before, the mod's own among them.
            var writer = new FakeSlowWriter(_clock);
            writer.NextLinesTake(10, 20, 30, 40, 50, 60);
            var sink = new FileLogSink(writer, new OutputCost(_clock.Read));

            sink.Write(LogLevel.Info, "first");
            sink.Write(LogLevel.Info, "second");

            string[] lines = WithoutStamps(writer);
            Assert.Equal(4, lines.Length);
            Assert.Equal("[Info   ] first", lines[0]);
            Assert.Contains(" 10.0 ms writing it.", lines[1]);
            Assert.Equal("[Info   ] second", lines[2]);
            Assert.Contains("Slow log write: 0.0 ms waiting for the log, 30.0 ms writing it.", lines[3]);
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
            Assert.Contains("Slow log write: 0.0 ms waiting for the log, 20.0 ms writing it.", lines[1]);
            Assert.Equal("[Info   ] second", lines[2]);
            Assert.Contains("Slow log write: 20.0 ms waiting for the log, 0.0 ms writing it.", lines[3]);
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
        }

        /// <summary>The lines without the date and the time each begins with.</summary>
        private static string[] WithoutStamps(FakeSlowWriter writer)
        {
            return writer.Lines.Select(line => line.Substring("yyyy-MM-dd HH:mm:ss.fff ".Length)).ToArray();
        }
    }
}
