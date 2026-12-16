using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// Presses every key the mod can read at a key table, alone, with Shift, with Ctrl and
    /// with both, and writes down what each press did (round 146). A table's test holds what
    /// is written down to a list, so a key that does more, less or something else than the
    /// list says is found, whichever key it is and whatever is held with it.
    ///
    /// How a line of the list is read:
    /// - "M: TurnToPath; Ctrl: ToggleBeacon" is the key M. First what it does alone, then each
    ///   of "Shift", "Ctrl" and "Ctrl+Shift" that does something else. One that is not named
    ///   does the same as the key alone: here Shift plus M turns to the path too.
    /// - "nothing" is a key that does nothing alone, and something with a modifier.
    /// - A key that does nothing at all has no line.
    /// - The keys stand in the order of their codes, which is the order of their places on a
    ///   keyboard, row by row.
    /// - Where the left and the right modifier of a pair differ, the line says both, and no
    ///   list has such a line.
    /// </summary>
    internal static class KeySweep
    {
        private static readonly (string Name, Key[] Left, Key[] Right)[] Modifiers =
        {
            ("Shift", new[] { Key.LeftShift }, new[] { Key.RightShift }),
            ("Ctrl", new[] { Key.LeftControl }, new[] { Key.RightControl }),
            ("Ctrl+Shift", new[] { Key.LeftControl, Key.LeftShift }, new[] { Key.RightControl, Key.RightShift }),
        };

        /// <summary>Holds what every key does at a table to the list.</summary>
        /// <param name="press">
        /// Presses a key with the given modifiers held, at a table of its own, and says what
        /// that did; an empty text where it did nothing.
        /// </param>
        internal static void AssertEveryKey(IEnumerable<string> expected, Func<Key, Key[], string> press)
        {
            string[] listed = expected.ToArray();
            string[] done = Of(press).ToArray();
            Problems.AssertNone(
                listed.Except(done).Select(line => "On the list, and not so: " + line)
                    .Concat(done.Except(listed).Select(line => "Not on the list: " + line)));

            // The same lines, in the order of the keyboard, none twice.
            Assert.Equal(listed, done);
        }

        /// <summary>
        /// Holds the order in which a table looks at its keys: where two of them go down in one
        /// frame, the one that stands first does what it does by itself, and the other does
        /// nothing. It holds with nothing else held, with Shift, with Ctrl and with both. A key
        /// that does nothing with what is held is passed over.
        /// </summary>
        /// <param name="inOrder">The table's keys, the one it looks at first in front.</param>
        /// <param name="press">Presses the given keys in one frame with the given modifiers held, at a table of its own, and says what that did.</param>
        internal static void AssertTheFirstOfTwoActs(Key[] inOrder, Func<Key[], Key[], string> press)
        {
            var problems = new List<string>();
            var doesNothing = new HashSet<Key>(inOrder);
            foreach ((string name, Key[] held) in Modifiers.Select(with => (with.Name, with.Left)).Prepend(("nothing else", Array.Empty<Key>())))
            {
                string[] byItself = inOrder.Select(key => press(new[] { key }, held)).ToArray();
                for (int first = 0; first < inOrder.Length; first++)
                {
                    if (byItself[first].Length > 0)
                    {
                        doesNothing.Remove(inOrder[first]);
                    }

                    for (int second = first + 1; second < inOrder.Length; second++)
                    {
                        string expected = byItself[first].Length > 0 ? byItself[first] : byItself[second];
                        string both = press(new[] { inOrder[second], inOrder[first] }, held);
                        if (both != expected)
                        {
                            problems.Add($"{inOrder[first]} and {inOrder[second]}, with {name} held: {Named(both)}. Expected: {Named(expected)}.");
                        }
                    }
                }
            }

            problems.AddRange(doesNothing.Select(key => $"{key} does nothing at this table, whatever is held: it has no place in the order."));
            Problems.AssertNone(problems);
        }

        private static IEnumerable<string> Of(Func<Key, Key[], string> press)
        {
            foreach (Key key in Enum.GetValues(typeof(Key)).Cast<Key>().OrderBy(key => (int)key))
            {
                string alone = press(key, Array.Empty<Key>());
                var line = new List<string> { $"{key}: {Named(alone)}" };
                foreach ((string name, Key[] left, Key[] right) in Modifiers)
                {
                    string withLeft = press(key, left);
                    string withRight = press(key, right);
                    if (withLeft != withRight)
                    {
                        line.Add($"left {name}: {Named(withLeft)}; right {name}: {Named(withRight)}");
                    }
                    else if (withLeft != alone)
                    {
                        line.Add($"{name}: {Named(withLeft)}");
                    }
                }

                if (alone.Length > 0 || line.Count > 1)
                {
                    yield return string.Join("; ", line);
                }
            }
        }

        private static string Named(string did) => did.Length == 0 ? "nothing" : did;
    }
}
