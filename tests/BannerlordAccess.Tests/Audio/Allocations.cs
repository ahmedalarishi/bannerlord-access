using System;
using System.Reflection;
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
    /// </summary>
    internal static class Allocations
    {
        private static readonly Func<long>? Counter = FindCounter();

        public static long During(Action action)
        {
            Assert.True(Counter != null, "This runtime has no per-thread allocation counter (GC.GetAllocatedBytesForCurrentThread).");
            action(); // once before measuring: first calls set up statics and compile code
            long before = Counter!();
            action();
            return Counter() - before;
        }

        private static Func<long>? FindCounter()
        {
            MethodInfo? method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Public | BindingFlags.Static);
            return method == null ? null : (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
        }
    }
}
