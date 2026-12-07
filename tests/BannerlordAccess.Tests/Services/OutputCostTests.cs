using System;
using System.Diagnostics;
using System.Threading;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Fakes.FakeCostClock;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a line into the log and a line to the screen reader cost, and what the log says
    /// of it (round 121). <see cref="OutputCost"/> says why.
    /// </summary>
    public class OutputCostTests
    {
        private readonly OutputCost _cost = new OutputCost();

        [Fact]
        public void A_log_line_that_took_more_than_eight_milliseconds_to_write_is_one_line()
        {
            Assert.Equal(
                "Slow log write: 0.0 ms waiting for the log, 12.5 ms writing it. Garbage collections meanwhile: 0, of them full: 0.",
                _cost.LogWritten(At(100), At(100), At(112.5)));
        }

        [Fact]
        public void A_log_line_that_waited_more_than_eight_milliseconds_is_one_line()
        {
            Assert.Equal(
                "Slow log write: 20.0 ms waiting for the log, 0.5 ms writing it. Garbage collections meanwhile: 0, of them full: 0.",
                _cost.LogWritten(At(100), At(120), At(120.5)));
        }

        [Fact]
        public void A_speech_call_that_took_more_than_eight_milliseconds_is_one_line()
        {
            Assert.Equal(
                "Slow speech call: 245.0 ms. Garbage collections meanwhile: 0, of them full: 0.",
                _cost.Spoken(At(100), At(345)));
        }

        [Fact]
        public void Eight_milliseconds_or_less_is_no_line()
        {
            Assert.Null(_cost.LogWritten(At(0), At(8), At(8)));
            Assert.Null(_cost.LogWritten(At(0), At(0), At(8)));
            Assert.Null(_cost.Spoken(At(0), At(8)));
        }

        [Fact]
        public void Each_of_the_three_is_written_again_only_when_it_is_slower_than_ever()
        {
            // The wait and the write at once: each remembers its own.
            Assert.NotNull(_cost.LogWritten(At(0), At(30), At(50)));

            Assert.Null(_cost.LogWritten(At(0), At(30), At(50)));
            Assert.Null(_cost.LogWritten(At(0), At(30), At(30)));
            Assert.Null(_cost.LogWritten(At(0), At(0), At(20)));
            Assert.NotNull(_cost.LogWritten(At(0), At(0), At(21)));
            Assert.NotNull(_cost.LogWritten(At(0), At(31), At(31)));

            Assert.NotNull(_cost.Spoken(At(0), At(10)));
            Assert.Null(_cost.Spoken(At(0), At(10)));
            Assert.NotNull(_cost.Spoken(At(0), At(11)));
        }

        [Fact]
        public void A_slow_call_says_how_many_garbage_collections_fell_into_it()
        {
            Assert.EndsWith(
                "Garbage collections meanwhile: 3, of them full: 1.",
                _cost.LogWritten(At(0, 7, 2), At(0, 8, 2), At(12, 10, 3)));
            Assert.EndsWith(
                "Garbage collections meanwhile: 1, of them full: 0.",
                _cost.Spoken(At(0, 10, 3), At(12, 11, 3)));
        }

        [Fact]
        public void A_key_press_adds_up_what_its_output_cost()
        {
            var clock = new FakeCostClock { Milliseconds = 50, Collections = 4, FullCollections = 1 };
            var cost = new OutputCost(clock.Read);
            cost.BeginKeyPress();

            cost.LogWritten(At(51), At(53), At(54));
            cost.Spoken(At(54), At(60));
            cost.LogWritten(At(60), At(60.5), At(62));
            cost.Spoken(At(62), At(62.5));
            clock.Collections = 6;
            clock.FullCollections = 2;

            Assert.Equal(
                "Of that: 2.5 ms waiting for the log, 2.5 ms writing it, 6.5 ms in speech calls. Garbage collections meanwhile: 2, of them full: 1.",
                cost.DescribeKeyPress());
        }

        [Fact]
        public void The_next_key_press_begins_at_nothing()
        {
            var clock = new FakeCostClock();
            var cost = new OutputCost(clock.Read);
            cost.BeginKeyPress();
            cost.LogWritten(At(0), At(2), At(3));
            cost.Spoken(At(3), At(9));
            clock.Collections = 1;
            clock.Milliseconds = 70;

            Assert.Equal(At(70).Ticks, cost.BeginKeyPress());

            Assert.Equal(
                "Of that: 0.0 ms waiting for the log, 0.0 ms writing it, 0.0 ms in speech calls. Garbage collections meanwhile: 0, of them full: 0.",
                cost.DescribeKeyPress());
        }

        [Fact]
        public void What_another_thread_writes_meanwhile_is_no_part_of_the_key_press()
        {
            _cost.BeginKeyPress();

            var watchdog = new Thread(() =>
            {
                _cost.LogWritten(At(0), At(2), At(4));
                _cost.Spoken(At(4), At(6));
            });
            watchdog.Start();

            Assert.True(watchdog.Join(TimeSpan.FromSeconds(10)));
            Assert.StartsWith(
                "Of that: 0.0 ms waiting for the log, 0.0 ms writing it, 0.0 ms in speech calls.",
                _cost.DescribeKeyPress());
        }

        /// <summary>The question that brought this on: a quarter of a second, and no telling where.</summary>
        [Theory]
        [InlineData(245, 0, "Of that: 0.0 ms waiting for the log, 245.0 ms writing it, 0.0 ms in speech calls.")]
        [InlineData(0, 245, "Of that: 0.0 ms waiting for the log, 0.0 ms writing it, 245.0 ms in speech calls.")]
        public void A_spoken_line_tells_the_logs_write_from_the_speech_call(double writing, double speaking, string expected)
        {
            var clock = new FakeCostClock();
            var cost = new OutputCost(clock.Read);
            var provider = new FakeSpeechProvider { WhileSpeaking = () => clock.Milliseconds += speaking };
            var writer = new FakeSlowWriter(clock);
            var log = new LogService(new FileLogSink(writer, cost));
            var controller = new SpeechController(provider, log, cost);
            controller.Initialize();
            var speech = new ScreenReaderService(
                controller, new NarrationScheduler(new FakeClock(), TimeSpan.FromMilliseconds(500)), log);

            writer.NextLinesTake(writing);
            cost.BeginKeyPress();
            speech.Announce("Tavern, 12 meters, ahead.");

            Assert.StartsWith(expected, cost.DescribeKeyPress());
        }

        [Fact]
        public void The_clocks_reading_holds_the_runtimes_own_counts()
        {
            GC.Collect(0); // A collection that is not a full one: the two counts differ.
            long ticks = Stopwatch.GetTimestamp();
            int collections = GC.CollectionCount(0);
            int fullCollections = GC.CollectionCount(2);

            ClockReading reading = ClockReading.Take();

            Assert.InRange(reading.Ticks, ticks, Stopwatch.GetTimestamp());
            Assert.InRange(reading.Collections, collections, GC.CollectionCount(0));
            Assert.InRange(reading.FullCollections, fullCollections, GC.CollectionCount(2));
        }
    }
}
