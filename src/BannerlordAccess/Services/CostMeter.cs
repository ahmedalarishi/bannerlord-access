using System;
using System.Diagnostics;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a repeated piece of work costs, as numbers for the log (round 108): how often
    /// it ran, how long it took on average and at worst, and all of it together. Fed
    /// with differences of <see cref="Stopwatch.GetTimestamp"/>.
    ///
    /// The path beacon's reads of the course are measured with it: the plan for the
    /// sound engine says that cost is measured first, and any limit on how often the
    /// course is read is put to the user with the numbers.
    /// </summary>
    internal sealed class CostMeter
    {
        private long _total;
        private long _longest;

        public int Count { get; private set; }

        /// <summary>One run of the work, by its two stopwatch stamps' difference.</summary>
        public void Add(long stopwatchTicks)
        {
            if (stopwatchTicks < 0)
            {
                stopwatchTicks = 0;
            }

            Count++;
            _total += stopwatchTicks;
            if (stopwatchTicks > _longest)
            {
                _longest = stopwatchTicks;
            }
        }

        /// <summary>The numbers since the last summary in one line, and a fresh start. Null when nothing was measured.</summary>
        public string? TakeSummary(string what)
        {
            if (Count == 0)
            {
                return null;
            }

            double toMilliseconds = 1000.0 / Stopwatch.Frequency;
            string line = string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1}, {2:F2} ms on average, {3:F2} ms the longest, {4:F1} ms in all.",
                what,
                Count,
                _total * toMilliseconds / Count,
                _longest * toMilliseconds,
                _total * toMilliseconds);
            Count = 0;
            _total = 0;
            _longest = 0;
            return line;
        }
    }
}
