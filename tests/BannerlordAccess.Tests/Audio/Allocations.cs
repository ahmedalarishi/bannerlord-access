using System;
using System.Globalization;
using System.Reflection;
using System.Runtime;
using System.Threading;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// How much memory a piece of code takes, in bytes. What runs every tick of the sound
    /// engine must take none: memory taken means the runtime pauses to collect it, and a
    /// pause on the game's thread is a stutter.
    ///
    /// The counter is the runtime's own, per thread. It exists since .NET Framework 4.8,
    /// which is what runs these tests and the game; the tests are compiled against 4.7.2,
    /// so it is reached by name. A runtime without it fails the test: it does not skip it.
    ///
    /// A check that fails says how it was measured: how often the runtime collected memory
    /// meanwhile, on which thread, with which collector, and what measuring once more gives.
    /// That is a diagnosis: a second measuring never lets the check pass.
    /// </summary>
    internal static class Allocations
    {
        private static readonly Func<long>? Counter = FindCounter();

        /// <summary>The bytes that one run of the action takes, after a run that is not counted.</summary>
        public static long During(Action action)
        {
            RunOnceUncounted(action);
            return Measure(action, out _);
        }

        /// <summary>
        /// Fails where one run of the action takes the limit or more, after a run that is not
        /// counted. The failure says how it was measured, and ends with what the test adds.
        /// </summary>
        public static void TakesLessThan(long limit, string what, Action action, Func<string>? alsoSay = null)
        {
            RunOnceUncounted(action);
            long bytes = Measure(action, out Collected collected);
            if (bytes < limit)
            {
                return;
            }

            long again = Measure(action, out Collected collectedAgain);
            Thread thread = Thread.CurrentThread;
            string named = string.IsNullOrEmpty(thread.Name) ? string.Empty : $" named \"{thread.Name}\"";
            string pooled = thread.IsThreadPoolThread ? ", a thread of the pool" : string.Empty;
            string collector = GCSettings.IsServerGC ? "server" : "workstation";
            string more = alsoSay == null ? string.Empty : " " + alsoSay();
            Assert.Fail(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} bytes for {1}, where fewer than {2} are allowed. "
                    + "While that was measured the runtime collected memory, in the whole process: "
                    + "generation 0 {3} times, generation 1 {4} times, generation 2 {5} times, "
                    + "on thread {6}{7}{8}, with the {9} collector. "
                    + "Measured once more at once: {10} bytes, with generation 0 collected {11} times.{12}",
                    bytes, what, limit,
                    collected.Generation0, collected.Generation1, collected.Generation2,
                    thread.ManagedThreadId, named, pooled, collector,
                    again, collectedAgain.Generation0, more));
        }

        /// <summary>First calls set up statics and compile code, so one run goes before the measured one.</summary>
        private static void RunOnceUncounted(Action action)
        {
            Assert.True(Counter != null, "This runtime has no per-thread allocation counter (GC.GetAllocatedBytesForCurrentThread).");
            action();
        }

        /// <summary>
        /// One run, counted. Nothing of this method's own takes memory between the two readings.
        ///
        /// The runtime hands memory to a thread by the piece, of about eight thousand bytes, and the
        /// counter leaves out what the thread still has at hand of its piece. A full collection that
        /// runs beside the program takes that rest away when it ends, and from then on the counter
        /// has it as taken. So a small collection goes first. It takes the rest away too, but the
        /// counter is told, and then the thread has nothing at hand. Code that takes something has a
        /// piece again, so for it the count can be too high by the rest of one. It is never too low.
        /// </summary>
        private static long Measure(Action action, out Collected collected)
        {
            GC.Collect(0);
            int generation0 = GC.CollectionCount(0);
            int generation1 = GC.CollectionCount(1);
            int generation2 = GC.CollectionCount(2);
            long before = Counter!();
            action();
            long bytes = Counter() - before;
            collected = new Collected(
                GC.CollectionCount(0) - generation0, GC.CollectionCount(1) - generation1, GC.CollectionCount(2) - generation2);
            return bytes;
        }

        private static Func<long>? FindCounter()
        {
            MethodInfo? method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Public | BindingFlags.Static);
            return method == null ? null : (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
        }

        /// <summary>How often the runtime collected memory, in the whole process, by generation.</summary>
        private readonly struct Collected
        {
            public Collected(int generation0, int generation1, int generation2)
            {
                Generation0 = generation0;
                Generation1 = generation1;
                Generation2 = generation2;
            }

            public int Generation0 { get; }

            public int Generation1 { get; }

            public int Generation2 { get; }
        }
    }
}
