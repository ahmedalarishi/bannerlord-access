using System.Diagnostics;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The clock of <see cref="OutputCost"/> as a test sets it: time passes only where the test says so.</summary>
    public sealed class FakeCostClock
    {
        public double Milliseconds;
        public int Collections;
        public int FullCollections;

        public ClockReading Read() => At(Milliseconds, Collections, FullCollections);

        public static ClockReading At(double milliseconds, int collections = 0, int fullCollections = 0)
        {
            return new ClockReading((long)(milliseconds * Stopwatch.Frequency / 1000), collections, fullCollections);
        }
    }
}
