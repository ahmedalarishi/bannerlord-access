using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The one way to write a line once (round 132): a failure that would come on every frame,
    /// or a diagnostic on every read, is written the first time its text comes. The log keeps
    /// one memory for the whole session; a class whose lines are once for a shorter time, a
    /// scene or one sweep, keeps a memory of its own and forgets it when that time is over.
    /// </summary>
    public class LogOnceTests
    {
        [Fact]
        public void A_text_is_written_the_first_time_it_comes_and_a_different_text_again()
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));

            once.Debug("first");
            once.Debug("first");
            once.Debug("second");

            Assert.Equal(new[] { (LogLevel.Debug, "first"), (LogLevel.Debug, "second") }, sink.Entries.ToArray());
        }

        [Fact]
        public void Each_line_is_written_at_its_own_level()
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));

            once.Debug("a detail");
            once.Info("a note");
            once.Warn("a warning");
            once.Error("an error");

            Assert.Equal(
                new[]
                {
                    (LogLevel.Debug, "a detail"), (LogLevel.Info, "a note"), (LogLevel.Warning, "a warning"),
                    (LogLevel.Error, "an error"),
                },
                sink.Entries.ToArray());
        }

        [Fact]
        public void The_same_text_at_another_level_is_written_too()
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));

            once.Warn("The sound output is busy.");
            once.Error("The sound output is busy.");

            Assert.Equal(2, sink.Entries.Count);
        }

        [Fact]
        public void An_error_is_written_with_its_exception_the_first_time_and_a_later_one_is_left_out_whatever_its_exception()
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));

            once.Error("The tick failed.", new InvalidOperationException("the first cause"));
            once.Error("The tick failed.", new ArgumentException("another cause"));

            (LogLevel level, string message) = Assert.Single(sink.Entries);
            Assert.Equal(LogLevel.Error, level);
            Assert.StartsWith("The tick failed.", message);
            Assert.Contains("the first cause", message);
        }

        [Fact]
        public void After_it_forgets_each_text_is_written_once_more()
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));

            once.Warn("The keyboard was lost.");
            once.Warn("The keyboard was lost.");
            once.Forget();
            once.Warn("The keyboard was lost.");
            once.Warn("The keyboard was lost.");

            Assert.Equal(2, sink.Entries.Count);
        }

        [Fact]
        public void Two_memories_are_two_scopes_on_one_log()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);
            var oneScene = new LogOnce(log);
            var theNext = new LogOnce(log);

            oneScene.Error("Mission tick failed.");
            oneScene.Error("Mission tick failed.");
            theNext.Error("Mission tick failed.");

            Assert.Equal(2, sink.Entries.Count);
        }

        [Theory]
        [InlineData(LogLevel.Debug, "More than 1000 different debug lines were written once each; the rest are left out.")]
        [InlineData(LogLevel.Info, "More than 1000 different information lines were written once each; the rest are left out.")]
        [InlineData(LogLevel.Warning, "More than 1000 different warnings were written once each; the rest are left out.")]
        [InlineData(LogLevel.Error, "More than 1000 different errors were written once each; the rest are left out.")]
        public void Past_a_thousand_texts_at_a_level_one_line_says_so_and_the_rest_are_left_out(LogLevel level, string saysSo)
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));

            for (int text = 0; text < 1005; text++)
            {
                Write(once, level, "line " + text);
            }

            Assert.Equal(1001, sink.Entries.Count);
            Assert.Equal("line 999", sink.Entries[999].Message);
            Assert.Equal((level, saysSo), sink.Entries[1000]);
        }

        [Fact]
        public void A_level_that_is_full_leaves_the_others_their_room()
        {
            var sink = new FakeLogSink();
            var once = new LogOnce(new LogService(sink));
            for (int text = 0; text < 1005; text++)
            {
                once.Debug("detail " + text);
            }

            once.Error("The tick failed.");

            Assert.Equal((LogLevel.Error, "The tick failed."), sink.Entries.Last());
        }

        [Fact]
        public void From_many_threads_at_once_each_text_is_written_once()
        {
            var sink = new CountingSink();
            var once = new LogOnce(new LogService(sink));

            Parallel.For(0, 64, worker =>
            {
                for (int text = 0; text < 50; text++)
                {
                    once.Error("failure " + text);
                }
            });

            Assert.Equal(50, sink.Count);
        }

        [Fact]
        public void The_log_keeps_one_memory_for_the_session_at_every_level()
        {
            var sink = new FakeLogSink();
            var log = new LogService(sink);

            log.DebugOnce("A seat has no name.");
            log.DebugOnce("A seat has no name.");
            log.InfoOnce("The output is opened.");
            log.InfoOnce("The output is opened.");
            log.WarnOnce("A member is missing.");
            log.WarnOnce("A member is missing.");
            log.ErrorOnce("A patch failed.", new InvalidOperationException("broken"));
            log.ErrorOnce("A patch failed.", new InvalidOperationException("broken"));

            Assert.Equal(
                new[] { LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error },
                sink.Entries.Select(entry => entry.Level).ToArray());
        }

        private static void Write(LogOnce once, LogLevel level, string text)
        {
            switch (level)
            {
                case LogLevel.Debug:
                    once.Debug(text);
                    break;
                case LogLevel.Info:
                    once.Info(text);
                    break;
                case LogLevel.Warning:
                    once.Warn(text);
                    break;
                case LogLevel.Error:
                    once.Error(text);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), level, "LogOnce has no way to write at this level.");
            }
        }

        /// <summary>Counts the lines written, from any thread.</summary>
        private sealed class CountingSink : ILogSink
        {
            private int _count;

            public int Count => Volatile.Read(ref _count);

            public void Write(LogLevel level, string message) => Interlocked.Increment(ref _count);
        }
    }
}
