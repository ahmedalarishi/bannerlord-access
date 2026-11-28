using System.Diagnostics;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a repeated piece of work costs, as numbers for the log (round 108): how often,
    /// how long on average, how long at worst. The path beacon reads the course a few
    /// times a second; the plan asks for that cost to be measured before anything is
    /// decided about it.
    /// </summary>
    public class CostMeterTests
    {
        private static long Milliseconds(double milliseconds) => (long)(milliseconds * Stopwatch.Frequency / 1000.0);

        [Fact]
        public void WithNothingMeasuredThereIsNothingToSay()
        {
            var meter = new CostMeter();

            Assert.Equal(0, meter.Count);
            Assert.Null(meter.TakeSummary("Course reads"));
        }

        [Fact]
        public void ItSaysHowOftenHowLongOnAverageAndHowLongAtWorst()
        {
            var meter = new CostMeter();
            meter.Add(Milliseconds(0.2));
            meter.Add(Milliseconds(0.4));
            meter.Add(Milliseconds(3.0));

            Assert.Equal(3, meter.Count);
            Assert.Equal("Course reads: 3, 1.20 ms on average, 3.00 ms the longest, 3.6 ms in all.", meter.TakeSummary("Course reads"));
        }

        [Fact]
        public void TakingTheSummaryStartsAfresh()
        {
            var meter = new CostMeter();
            meter.Add(Milliseconds(5));
            meter.TakeSummary("Course reads");

            Assert.Equal(0, meter.Count);
            Assert.Null(meter.TakeSummary("Course reads"));

            meter.Add(Milliseconds(1));
            Assert.Equal("Course reads: 1, 1.00 ms on average, 1.00 ms the longest, 1.0 ms in all.", meter.TakeSummary("Course reads"));
        }

        [Fact]
        public void ANegativeTimeIsCountedAsNone()
        {
            // A clock that stepped back between the two stamps must not turn the sum around.
            var meter = new CostMeter();
            meter.Add(-500);
            meter.Add(Milliseconds(2));

            Assert.Equal("Course reads: 2, 1.00 ms on average, 2.00 ms the longest, 2.0 ms in all.", meter.TakeSummary("Course reads"));
        }
    }
}
