using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod's own output costs: a line into the log, and a line handed to the screen
    /// reader (round 121). Twice the log had a gap of about a quarter of a second inside one
    /// key press (rounds 108 and 121), and nothing told where the time went. So the wait for
    /// the log, the making of a line, its write and the speech call are measured apart, and
    /// each note says how many garbage collections fell into its stretch.
    ///
    /// A slow call is a line of its own, by the rule of <see cref="SlowestSoFar"/>. A slow key
    /// press names its sums besides, because a call's own line stays away when an earlier
    /// call was slower.
    ///
    /// Round 124 saw the third gap with these numbers, and mended two things about them.
    /// The stretch called "writing" also held the time before the line's text was made, so
    /// a thread that waited there for a garbage collection was taken for a slow write. And a
    /// note comes only for the slowest line so far, so nothing said how often the game was
    /// kept waiting. Now the making and the write are two parts, a note names the thread, and
    /// <see cref="DescribeSession"/> counts the lines that kept the game's thread.
    /// </summary>
    public sealed class OutputCost
    {
        /// <summary>The steps of the session's count, in milliseconds. A line is counted at every step it is over.</summary>
        private static readonly double[] CountedOver = { 1, 8, 50, 200 };

        private readonly Func<ClockReading> _clock;
        private readonly SlowestSoFar _slowestWait = new SlowestSoFar(KeyPressCost.LimitMilliseconds);
        private readonly SlowestSoFar _slowestMaking = new SlowestSoFar(KeyPressCost.LimitMilliseconds);
        private readonly SlowestSoFar _slowestWrite = new SlowestSoFar(KeyPressCost.LimitMilliseconds);
        private readonly SlowestSoFar _slowestSpeech = new SlowestSoFar(KeyPressCost.LimitMilliseconds);

        // The key press's sums. Only the thread that began the press adds to them.
        private int _keyPressThread;
        private ClockReading _keyPressBegan;
        private double _waiting;
        private double _making;
        private double _writing;
        private double _speaking;

        // The session's count. The log adds to it while it holds its lock.
        private readonly int[] _linesOver = new int[CountedOver.Length];
        private int _lines;
        private double _slowestOnTheGamesThread;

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
            _making = 0;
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
                "Of that: {0:F1} ms waiting for the log, {1:F1} ms making its lines, {2:F1} ms writing them, {3:F1} ms in speech calls. {4}",
                _waiting,
                _making,
                _writing,
                _speaking,
                Collections(_keyPressBegan, Now()));
        }

        /// <summary>
        /// A line went into the log: when it was asked for, when its turn came, when its text
        /// was made, and when it was written. Returns the line to write about it, or null.
        /// The log calls this while it holds its lock, so the slowest times and the session's
        /// count need no lock of their own.
        /// </summary>
        public string? LogWritten(ClockReading asked, ClockReading begun, ClockReading made, ClockReading done)
        {
            double waiting = Milliseconds(asked, begun);
            double making = Milliseconds(begun, made);
            double writing = Milliseconds(made, done);
            _lines++;
            if (IsOnTheGamesThread)
            {
                _waiting += waiting;
                _making += making;
                _writing += writing;
                Count(Milliseconds(asked, done));
            }

            // All three are asked, also when the first one already brings the line: each keeps its own slowest.
            return _slowestWait.TakeIfSlower(waiting) | _slowestMaking.TakeIfSlower(making) | _slowestWrite.TakeIfSlower(writing)
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "Slow log line: {0:F1} ms waiting for the log, {1:F1} ms making the line, {2:F1} ms writing it, {3}. {4}",
                    waiting,
                    making,
                    writing,
                    ThreadWords(),
                    Collections(asked, done))
                : null;
        }

        /// <summary>
        /// The session's last line: how many lines the log took, and how many of them kept
        /// the game's thread for longer than each step. A line is one call of the log, with
        /// its wait, its making and its write together.
        /// </summary>
        public string DescribeSession()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "Log lines this session: {0}. On the game's thread, lines over 1 ms: {1}, of them over 8 ms: {2}, over 50 ms: {3}, over 200 ms: {4}. The slowest took {5:F1} ms.",
                _lines,
                _linesOver[0],
                _linesOver[1],
                _linesOver[2],
                _linesOver[3],
                _slowestOnTheGamesThread);
        }

        /// <summary>A line was handed to the screen reader. Returns the line to log about it, or null.</summary>
        public string? Spoken(ClockReading begun, ClockReading done)
        {
            double speaking = Milliseconds(begun, done);
            if (IsOnTheGamesThread)
            {
                _speaking += speaking;
            }

            return _slowestSpeech.TakeIfSlower(speaking)
                ? string.Format(CultureInfo.InvariantCulture, "Slow speech call: {0:F1} ms. {1}", speaking, Collections(begun, done))
                : null;
        }

        /// <summary>
        /// Keys are read in the game's tick, so the thread that began the last key press is
        /// the game's. Before the first key press no thread is known as that.
        /// </summary>
        private bool IsOnTheGamesThread => Environment.CurrentManagedThreadId == _keyPressThread;

        private void Count(double milliseconds)
        {
            for (int step = 0; step < CountedOver.Length; step++)
            {
                if (milliseconds > CountedOver[step])
                {
                    _linesOver[step]++;
                }
            }

            if (milliseconds > _slowestOnTheGamesThread)
            {
                _slowestOnTheGamesThread = milliseconds;
            }
        }

        private string ThreadWords()
        {
            if (IsOnTheGamesThread)
            {
                return "on the game's thread";
            }

            string? name = Thread.CurrentThread.Name;
            return string.IsNullOrEmpty(name)
                ? "on thread " + Environment.CurrentManagedThreadId.ToString(CultureInfo.InvariantCulture)
                : "on the thread '" + name + "'";
        }

        private static double Milliseconds(ClockReading from, ClockReading to)
        {
            return (to.Ticks - from.Ticks) * 1000.0 / Stopwatch.Frequency;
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
