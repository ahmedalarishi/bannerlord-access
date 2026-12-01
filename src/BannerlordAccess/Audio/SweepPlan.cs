using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>One thing a sweep can sound: which one it is, and where it is in the world.</summary>
    internal readonly struct SweepThing
    {
        public SweepThing(string id, float x, float y, float z)
        {
            Id = id;
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>The thing's identity: it is found again by this when its sound is due.</summary>
        public string Id { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }
    }

    /// <summary>What a sweep is told as it begins: the kind of things, the listener, and the things as they stand.</summary>
    internal sealed class SweepScene
    {
        public SweepScene(string kind, ListenerPose listener, IReadOnlyList<SweepThing> things)
        {
            Kind = kind ?? string.Empty;
            Listener = listener;
            Things = things ?? Array.Empty<SweepThing>();
        }

        /// <summary>The kind's name as the player knows it: the bracket list's category.</summary>
        public string Kind { get; }

        public ListenerPose Listener { get; }

        public IReadOnlyList<SweepThing> Things { get; }
    }

    /// <summary>One thing as it stands at the moment its sound is due, with the listener as they stand then.</summary>
    internal readonly struct SweepSighting
    {
        public SweepSighting(ListenerPose listener, SweepThing thing)
        {
            Listener = listener;
            Thing = thing;
        }

        public ListenerPose Listener { get; }

        public SweepThing Thing { get; }
    }

    /// <summary>
    /// The order of one sweep (round 111, step 3 of the sound engine: "what is around
    /// you"). A sweep plays the things of one kind one at a time: two like sounds at
    /// once merge into one in the middle, which the players of the two mods studied in
    /// round 99 found by ear. The order is a second sign of where a thing is, beside
    /// where its sound comes from:
    ///
    ///  - first what is ahead of the listener and beside them, from left to right;
    ///  - then, after a pause, what is behind them, from left to right again.
    ///
    /// Left to right is how far to one side a thing is, which is what the ears get. So
    /// within a pass each sound comes from the same place as the one before or from
    /// further right. Behind begins where the spoken directions begin to say "behind
    /// you" and where the path beacon changes to its knock. A thing behind is also the
    /// darker sound, by the coding every cue has; the pause says it a second time.
    ///
    /// Only the nearest <see cref="MostThings"/> are played. The line said afterwards
    /// gives the count, and how many of them are behind.
    ///
    /// The plan holds identities and nothing else of the game: where a thing is, is read
    /// again at the moment its sound plays.
    /// </summary>
    internal sealed class SweepPlan
    {
        /// <summary>How many things one sweep plays at the most: the nearest ones.</summary>
        public const int MostThings = 12;

        /// <summary>A thing further around than this from the heading is behind.</summary>
        public const int BehindDegrees = NavBearingComposer.SideMaxDegrees;

        private const double OnTheSpot = 1e-4;

        private static readonly double BehindCosine = Math.Cos(BehindDegrees * Math.PI / 180.0);

        private SweepPlan(string kind, int total, IReadOnlyList<string> ahead, IReadOnlyList<string> behind)
        {
            Kind = kind;
            Total = total;
            Ahead = ahead;
            Behind = behind;
            Line = ComposeLine(kind, total, ahead.Count + behind.Count, behind.Count);
        }

        public string Kind { get; }

        /// <summary>How many things of the kind there were, played or not.</summary>
        public int Total { get; }

        /// <summary>The first pass, in playing order: ahead of the listener and beside them.</summary>
        public IReadOnlyList<string> Ahead { get; }

        /// <summary>The second pass, in playing order.</summary>
        public IReadOnlyList<string> Behind { get; }

        public int Count => Ahead.Count + Behind.Count;

        /// <summary>What is said after the sounds, in the words of the bracket list's category line.</summary>
        public string Line { get; }

        public static SweepPlan Make(SweepScene scene, int most = MostThings)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            var placed = new List<Entry>();
            foreach (SweepThing thing in scene.Things)
            {
                if (!ListenerSpace.TryPlace(scene.Listener, thing.X, thing.Y, thing.Z, out float right, out float up, out float ahead))
                {
                    continue;
                }

                double flat = Math.Sqrt((double)right * right + (double)ahead * ahead);
                double meters = Math.Sqrt((double)right * right + (double)up * up + (double)ahead * ahead);
                if (double.IsNaN(meters) || double.IsInfinity(meters))
                {
                    continue; // a place that is not a number is no place
                }

                // A thing on the listener's own spot has no direction: it is neither to a
                // side nor behind.
                bool onTheSpot = flat < OnTheSpot;

                // Rounded, so that two things in one direction count as equally far to the
                // side, and the nearer of them comes first.
                double side = onTheSpot ? 0 : Math.Round(right / flat, 3);
                bool behind = !onTheSpot && ahead / flat < BehindCosine;
                placed.Add(new Entry(thing.Id ?? string.Empty, side, meters, behind));
            }

            List<Entry> nearest = placed
                .OrderBy(entry => entry.Meters)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .Take(Math.Max(0, most))
                .ToList();
            return new SweepPlan(scene.Kind, placed.Count, Pass(nearest, behind: false), Pass(nearest, behind: true));
        }

        private static List<string> Pass(List<Entry> nearest, bool behind)
        {
            return nearest
                .Where(entry => entry.Behind == behind)
                .OrderBy(entry => entry.Side)
                .ThenBy(entry => entry.Meters)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .Select(entry => entry.Id)
                .ToList();
        }

        private static string ComposeLine(string kind, int total, int count, int behind)
        {
            if (count == 0)
            {
                return $"{kind}: no targets.";
            }

            string noun = total == 1 ? "target" : "targets";
            string head = count < total
                ? $"{kind}: the nearest {Number(count)} of {Number(total)} {noun}"
                : $"{kind}: {Number(count)} {noun}";
            if (behind == 0)
            {
                return head + ".";
            }

            if (behind == count)
            {
                return head + (count == 1 ? ", behind you." : count == 2 ? ", both behind you." : ", all behind you.");
            }

            return head + $", {Number(behind)} of them behind you.";
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private readonly struct Entry
        {
            public Entry(string id, double side, double meters, bool behind)
            {
                Id = id;
                Side = side;
                Meters = meters;
                Behind = behind;
            }

            public string Id { get; }

            /// <summary>How far to one side: -1 straight to the left, 1 straight to the right.</summary>
            public double Side { get; }

            public double Meters { get; }

            public bool Behind { get; }
        }
    }
}
