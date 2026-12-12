using System;
using System.Collections.Generic;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The two rules by which a sound system picks among the things around a listener
    /// (round 121 for the sweep; shared with pulses since round 144):
    ///
    ///  - A thing on a person's own spot is theirs: the marker over someone with a quest,
    ///    the seat they sit on. The person's sound stands for both.
    ///  - Each kind keeps places for its nearest, and the other places go to whatever is
    ///    nearest. In a room full of chairs the one enemy is heard.
    /// </summary>
    internal static class ThingChoice
    {
        /// <summary>A thing within this of a person is on their spot.</summary>
        public const double OnePersonsSpotMeters = 0.5;

        /// <summary>Whether two things stand on one spot.</summary>
        public static bool AreOnOneSpot(in SweepThing one, in SweepThing other)
        {
            double x = one.X - other.X;
            double y = one.Y - other.Y;
            double z = one.Z - other.Z;
            return x * x + y * y + z * z <= OnePersonsSpotMeters * OnePersonsSpotMeters;
        }

        /// <summary>The same things in the same order, without each one that is no person and stands on a person's spot.</summary>
        public static List<T> WithoutWhatIsOnAPersonsSpot<T>(IReadOnlyList<T> things, Func<T, SweepThing> thingOf)
        {
            var people = new List<SweepThing>();
            foreach (T thing in things)
            {
                SweepThing candidate = thingOf(thing);
                if (candidate.Kind.IsPerson)
                {
                    people.Add(candidate);
                }
            }

            var kept = new List<T>(things.Count);
            foreach (T thing in things)
            {
                SweepThing candidate = thingOf(thing);
                if (candidate.Kind.IsPerson || !IsOnASpotOf(people, candidate))
                {
                    kept.Add(thing);
                }
            }

            return kept;
        }

        /// <summary>
        /// From a list that is nearest first, at most so many: first each kind's nearest,
        /// as many as it keeps places for, then whatever else is nearest.
        /// </summary>
        public static List<T> NearestOfEachKind<T>(IReadOnlyList<T> nearestFirst, Func<T, SweepKind> kindOf, int keptForEachKind, int most)
        {
            var chosen = new List<T>();
            var taken = new bool[nearestFirst.Count];
            var keptOfKind = new Dictionary<SweepKind, int>();
            for (int index = 0; index < nearestFirst.Count && chosen.Count < most; index++)
            {
                SweepKind kind = kindOf(nearestFirst[index]);
                keptOfKind.TryGetValue(kind, out int kept);
                if (kept < keptForEachKind)
                {
                    keptOfKind[kind] = kept + 1;
                    taken[index] = true;
                    chosen.Add(nearestFirst[index]);
                }
            }

            for (int index = 0; index < nearestFirst.Count && chosen.Count < most; index++)
            {
                if (!taken[index])
                {
                    chosen.Add(nearestFirst[index]);
                }
            }

            return chosen;
        }

        private static bool IsOnASpotOf(List<SweepThing> people, in SweepThing thing)
        {
            foreach (SweepThing person in people)
            {
                if (AreOnOneSpot(person, thing))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
