using System;
using System.Diagnostics;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod's own output costs: a line into the log, and a line handed to the screen
    /// reader (round 121). Twice the log had a gap of about a quarter of a second inside one
    /// key press (rounds 108 and 121), and nothing told where the time went. So the wait for
    /// the log, the write itself and the speech call are measured apart, and each line says
    /// how many garbage collections fell into its stretch.
    ///
    /// A slow call is a line of its own, by the rule of <see cref="SlowestSoFar"/>. A slow key
    /// press names its sums besides, because a call's own line stays away when an earlier
    /// call was slower.
    /// </summary>
    public sealed class OutputCost
    {
        private readonly Func<ClockReading> _clock;
        private readonly SlowestSoFar _slowestWait = new SlowestSoFar(KeyPressCost.LimitMilliseconds);
        private readonly SlowestSoFar _slowestWrite = new SlowestSoFar(KeyPressCost.LimitMilliseconds);
        private readonly SlowestSoFar _slowestSpeech = new SlowestSoFar(KeyPressCost.LimitMilliseconds);

        // The key press's sums. Only the thread that began the press adds to them.
        private int _keyPressThread;
        private ClockReading _keyPressBegan;
        private double _waiting;
        private double _writing;
        private double _speaking;

        public OutputCost(Func<ClockReading>? clock = null)
        {
            _clock = clock ?? ClockReading.Take;
        }

        public ClockReading Now() => _clock();

        /// <summary>
        /// The work of a key press begins: what this thread logs and speaks from here on is
        /// added up. Returns the stopwatch's ticks of that moment.
        /// </summary>
        public long BeginKeyPress()
        {
            _keyPressThread = Environment.CurrentManagedThreadId;
            _waiting = 0;
            _writing = 0;
            _speaking = 0;
            _keyPressBegan = Now();
            return _keyPressBegan.Ticks;
        }

        /// <summary>What the key press has spent on output since it began.</summary>
        public string DescribeKeyPress()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Of that: {0}, {1:F1} ms in speech calls. {2}",
                LogPart(_waiting, _writing),
                _speaking,
                Collections(_keyPressBegan, Now()));
        }

        /// <summary>
        /// A line went into the log: when it was asked for, when its turn came, and when it
        /// was written. Returns the line to write about it, or null. The log calls this while
        /// it holds its lock, so the slowest times need none of their own.
        /// </summary>
        public string? LogWritten(ClockReading asked, ClockReading begun, ClockReading done)
        {
            double waiting = Milliseconds(asked, begun);
            double writing = Milliseconds(begun, done);
            if (IsKeyPressThread)
            {
                _waiting += waiting;
                _writing += writing;
            }

            // Both are asked, also when the first one already brings the line: each keeps its own slowest.
            return _slowestWait.TakeIfSlower(waiting) | _slowestWrite.TakeIfSlower(writing)
                ? "Slow log write: " + LogPart(waiting, writing) + ". " + Collections(asked, done)
                : null;
        }

        /// <summary>A line was handed to the screen reader. Returns the line to log about it, or null.</summary>
        public string? Spoken(ClockReading begun, ClockReading done)
        {
            double speaking = Milliseconds(begun, done);
            if (IsKeyPressThread)
            {
                _speaking += speaking;
            }

            return _slowestSpeech.TakeIfSlower(speaking)
                ? string.Format(CultureInfo.InvariantCulture, "Slow speech call: {0:F1} ms. {1}", speaking, Collections(begun, done))
                : null;
        }

        private bool IsKeyPressThread => Environment.CurrentManagedThreadId == _keyPressThread;

        private static double Milliseconds(ClockReading from, ClockReading to)
        {
            return (to.Ticks - from.Ticks) * 1000.0 / Stopwatch.Frequency;
        }

        private static string LogPart(double waiting, double writing)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:F1} ms waiting for the log, {1:F1} ms writing it", waiting, writing);
        }

        private static string Collections(ClockReading from, ClockReading to)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Garbage collections meanwhile: {0}, of them full: {1}.",
                to.Collections - from.Collections,
                to.FullCollections - from.FullCollections);
        }
    }

    /// <summary>The stopwatch, and how many garbage collections the runtime has counted, at one moment.</summary>
    public readonly struct ClockReading
    {
        public ClockReading(long ticks, int collections, int fullCollections)
        {
            Ticks = ticks;
            Collections = collections;
            FullCollections = fullCollections;
        }

        public long Ticks { get; }

        /// <summary>All of them: every collection goes through the youngest generation.</summary>
        public int Collections { get; }

        /// <summary>The ones among them that went through the oldest generation too.</summary>
        public int FullCollections { get; }

        public static ClockReading Take()
        {
            return new ClockReading(Stopwatch.GetTimestamp(), GC.CollectionCount(0), GC.CollectionCount(GC.MaxGeneration));
        }
    }
}
