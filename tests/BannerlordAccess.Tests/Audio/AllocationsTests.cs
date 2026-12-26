using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using Xunit;
using Xunit.Sdk;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The memory check itself (<see cref="Allocations"/>): what it lets pass, what it refuses,
    /// and what a refusal says. A refusal tells how it was measured: how often the runtime
    /// collected memory meanwhile, on which thread, and what measuring once more gives. That
    /// second number is told and never believed: the check fails all the same.
    /// </summary>
    public class AllocationsTests
    {
        private byte[]? _kept;

        [Fact]
        public void Code_that_takes_no_memory_passes()
        {
            int sum = 0;

            Allocations.TakesLessThan(1, "a thousand additions", () =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    sum += i;
                }
            });

            Assert.True(sum > 0);
        }

        [Fact]
        public void The_bytes_of_one_run_are_counted_after_a_run_that_is_not()
        {
            int runs = 0;

            long bytes = Allocations.During(() =>
            {
                runs++;
                _kept = new byte[2000];
            });

            Assert.Equal(2, runs);
            Assert.InRange(bytes, 2000, 2100);
        }

        /// <summary>
        /// The tests beside this one take memory all the time, so a full collection can have begun
        /// before a check measures and end while it does. Here one begins in the run that is not
        /// counted, and the counted run waits for its end. A large object is cleaned up by a full
        /// collection only: once this one is gone, a full one has ended.
        /// </summary>
        [Fact]
        public void What_a_full_collection_takes_away_when_it_ends_is_not_counted_as_taken()
        {
            object[] many = Enumerable.Range(0, 1000000).Select(number => (object)number).ToArray(); // to look through, so that it takes a while
            WeakReference large = LargeAndLetGo();
            bool begun = false;

            long bytes = Allocations.During(() =>
            {
                if (!begun)
                {
                    begun = true;
                    BeginAFullCollection();
                    _kept = new byte[100]; // so the thread has a piece of memory at hand, and most of it left
                    return;
                }

                int start = Environment.TickCount;
                for (int waits = 1; large.IsAlive && Environment.TickCount - start < 30000; waits++)
                {
                    Thread.Sleep(1);
                    if (waits % 50 == 0)
                    {
                        BeginAFullCollection(); // another one may have been under way, and one begins only after it
                    }
                }
            });

            GC.KeepAlive(many);
            Assert.False(large.IsAlive, "No full collection ended, so nothing was tried here.");
            Assert.Equal(0, bytes);
        }

        private static void BeginAFullCollection() => GC.Collect(2, GCCollectionMode.Forced, blocking: false);

        /// <summary>In a method of its own, so that nothing holds the object any more.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference LargeAndLetGo() => new WeakReference(new byte[100000]);

        [Fact]
        public void The_limit_itself_is_too_much()
        {
            long oneArray = Allocations.During(() => _kept = new byte[2000]);

            Allocations.TakesLessThan(oneArray + 1, "one array", () => _kept = new byte[2000]);
            Assert.ThrowsAny<XunitException>(() => Allocations.TakesLessThan(oneArray, "one array", () => _kept = new byte[2000]));
        }

        [Fact]
        public void A_refusal_says_what_was_taken_and_how_it_was_measured()
        {
            XunitException refusal = Assert.ThrowsAny<XunitException>(
                () => Allocations.TakesLessThan(1024, "one array", () => _kept = new byte[2000]));

            Match said = Regex.Match(
                refusal.Message,
                @"^(?<bytes>\d+) bytes for one array, where fewer than 1024 are allowed\. "
                + @"While that was measured the runtime collected memory, in the whole process: "
                + @"generation 0 \d+ times, generation 1 \d+ times, generation 2 \d+ times, "
                + @"on thread (?<thread>\d+).*?, with the (?:server|workstation) collector\. "
                + @"Measured once more at once: (?<again>\d+) bytes, with generation 0 collected \d+ times\.$");

            Assert.True(said.Success, refusal.Message);
            Assert.InRange(long.Parse(said.Groups["bytes"].Value, CultureInfo.InvariantCulture), 2000, 2100);
            Assert.InRange(long.Parse(said.Groups["again"].Value, CultureInfo.InvariantCulture), 2000, 2100);
            Assert.Equal(Thread.CurrentThread.ManagedThreadId.ToString(CultureInfo.InvariantCulture), said.Groups["thread"].Value);
        }

        /// <summary>
        /// The second measuring is a diagnosis. Where it finds nothing, the check has failed all the
        /// same, and the number that the refusal begins with is the first measuring's.
        /// </summary>
        [Fact]
        public void A_second_measuring_that_finds_nothing_does_not_let_the_check_pass()
        {
            int runs = 0;

            XunitException refusal = Assert.ThrowsAny<XunitException>(() => Allocations.TakesLessThan(1024, "the second run alone", () =>
            {
                runs++;
                if (runs == 2)
                {
                    _kept = new byte[2000];
                }
            }));

            Assert.Equal(3, runs);
            Match said = Regex.Match(refusal.Message, @"^(?<bytes>\d+) bytes for the second run alone, ");
            Assert.True(said.Success, refusal.Message);
            Assert.InRange(long.Parse(said.Groups["bytes"].Value, CultureInfo.InvariantCulture), 2000, 2100);
            Assert.Contains("Measured once more at once: 0 bytes", refusal.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void A_refusal_counts_the_collections_that_ran_while_it_measured()
        {
            XunitException refusal = Assert.ThrowsAny<XunitException>(() => Allocations.TakesLessThan(1, "an array and a collection", () =>
            {
                _kept = new byte[100];
                GC.Collect(0);
            }));

            Match said = Regex.Match(refusal.Message, @"in the whole process: generation 0 (\d+) times,");

            Assert.True(said.Success, refusal.Message);
            Assert.True(int.Parse(said.Groups[1].Value, CultureInfo.InvariantCulture) >= 1, refusal.Message);
        }

        [Fact]
        public void A_refusal_ends_with_what_the_test_has_to_add()
        {
            int asked = 0;

            XunitException refusal = Assert.ThrowsAny<XunitException>(() => Allocations.TakesLessThan(
                1, "one array", () => _kept = new byte[100], () =>
                {
                    asked++;
                    return "The device's log: nothing.";
                }));

            Assert.EndsWith(" The device's log: nothing.", refusal.Message, StringComparison.Ordinal);
            Assert.Equal(1, asked);
        }

        [Fact]
        public void What_the_test_has_to_add_is_not_asked_for_where_the_check_passes()
        {
            int asked = 0;

            Allocations.TakesLessThan(1, "nothing at all", () => { }, () =>
            {
                asked++;
                return "never said";
            });

            Assert.Equal(0, asked);
        }
    }
}
