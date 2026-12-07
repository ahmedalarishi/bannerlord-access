using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>One thing a sweep can sound: which one it is, what kind it is, and where it is in the world.</summary>
    internal readonly struct SweepThing
    {
        public SweepThing(string id, SweepKind kind, float x, float y, float z)
        {
            Id = id;
            Kind = kind;
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>The thing's identity: it is found again by this when its sound is due.</summary>
        public string Id { get; }

        /// <summary>What it is, which is what its sound says.</summary>
        public SweepKind Kind { get; }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }
    }

    /// <summary>What a sweep is told as it begins: what it is a sweep of, the listener, and the things as they stand.</summary>
    internal sealed class SweepScene
    {
        public SweepScene(string? category, ListenerPose listener, IReadOnlyList<SweepThing> things)
        {
            Category = category;
            Listener = listener;
            Things = things ?? Array.Empty<SweepThing>();
        }

        /// <summary>The one category of the bracket lists it is a sweep of, by the name the player knows. Null: everything around them.</summary>
        public string? Category { get; }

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
    /// you"). A sweep plays things one at a time: two like sounds at once merge into one
    /// in the middle, which the players of the two mods studied in round 99 found by ear.
    /// The order is a second sign of where a thing is, beside where its sound comes from:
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
    /// At most <see cref="MostThings"/> are played. Each kind keeps
    /// <see cref="KeptForEachKind"/> places for its nearest, and the other places go to
    /// whatever is nearest (round 121): in a room full of chairs the one enemy is heard.
    /// A thing on a person's own spot is theirs, the marker over someone with a quest or
    /// the seat they sit on: the person's sound stands for both.
    ///
    /// The line said afterwards counts what was played, kind by kind after a sweep of
    /// everything, and says how many of them are behind.
    ///
    /// The plan holds identities and nothing else of the game: where a thing is, is read
    /// again at the moment its sound plays.
    /// </summary>
    internal sealed class SweepPlan
    {
        /// <summary>How many things one sweep plays at the most.</summary>
        public const int MostThings = 12;

        /// <summary>How many places each kind keeps for its nearest, however near the things of other kinds are.</summary>
        public const int KeptForEachKind = 3;

        /// <summary>A thing within this of a person is on their spot.</summary>
        private const double OnePersonsSpotMeters = 0.5;

        /// <summary>A thing further around than this from the heading is behind.</summary>
        public const int BehindDegrees = NavBearingComposer.SideMaxDegrees;

        private const double OnTheSpot = 1e-4;

        private static readonly double BehindCosine = Math.Cos(BehindDegrees * Math.PI / 180.0);

        private SweepPlan(string? category, int total, List<Entry> played)
        {
            Total = total;
            Ahead = Pass(played, behind: false);
            Behind = Pass(played, behind: true);
            Counts = string.Join(", ", SweepKind.All
                .Select(kind => (Kind: kind, Count: played.Count(entry => entry.Kind == kind)))
                .Where(counted => counted.Count > 0)
                .Select(counted => $"{Number(counted.Count)} {counted.Kind.Words(counted.Count)}"));
            Line = category != null ? LineFor(category) : LineForEverything();
        }

        /// <summary>How many things there were, played or not.</summary>
        public int Total { get; }

        /// <summary>What is played, kind by kind: "1 hostile, 2 things".</summary>
        public string Counts { get; }

        /// <summary>The first pass, in playing order: ahead of the listener and beside them.</summary>
        public IReadOnlyList<string> Ahead { get; }

        /// <summary>The second pass, in playing order.</summary>
        public IReadOnlyList<string> Behind { get; }

        public int Count => Ahead.Count + Behind.Count;

        /// <summary>What is said after the sounds. For one category it has the words of the bracket list's category line.</summary>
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
                placed.Add(new Entry(thing, side, meters, behind));
            }

            List<Entry> people = placed.Where(entry => entry.Kind.IsPerson).ToList();
            List<Entry> nearestFirst = placed
                .Where(entry => entry.Kind.IsPerson || !people.Any(person => person.IsOnOneSpotWith(entry)))
                .OrderBy(entry => entry.Meters)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();
            List<Entry> kept = nearestFirst.GroupBy(entry => entry.Kind).SelectMany(kind => kind.Take(KeptForEachKind)).ToList();
            List<Entry> played = kept.Concat(nearestFirst.Except(kept)).Take(Math.Max(0, most)).ToList();
            return new SweepPlan(scene.Category, nearestFirst.Count, played);
        }

        private static List<string> Pass(List<Entry> played, bool behind)
        {
            return played
                .Where(entry => entry.Behind == behind)
                .OrderBy(entry => entry.Side)
                .ThenBy(entry => entry.Meters)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .Select(entry => entry.Id)
                .ToList();
        }

        private string LineFor(string category)
        {
            if (Count == 0)
            {
                return $"{category}: no targets.";
            }

            string noun = Total == 1 ? "target" : "targets";
            return (Count < Total
                ? $"{category}: the nearest {Number(Count)} of {Number(Total)} {noun}"
                : $"{category}: {Number(Count)} {noun}") + HowManyBehind(", ");
        }

        private string LineForEverything()
        {
            if (Count == 0)
            {
                return "No targets.";
            }

            // After the counts, "2 of them" gets a sentence of its own: it would sound like
            // one more kind otherwise.
            return Count < Total
                ? $"{Counts}. {Number(Count)} of {Number(Total)} targets" + HowManyBehind(", ")
                : Counts + HowManyBehind(". ");
        }

        /// <summary>The end of the line: how many of what was played are behind the listener.</summary>
        private string HowManyBehind(string beforeTheNumber)
        {
            if (Behind.Count == 0)
            {
                return ".";
            }

            if (Behind.Count == Count)
            {
                return Count == 1 ? ", behind you." : Count == 2 ? ", both behind you." : ", all behind you.";
            }

            return $"{beforeTheNumber}{Number(Behind.Count)} of them behind you.";
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private sealed class Entry
        {
            private readonly SweepThing _thing;

            public Entry(in SweepThing thing, double side, double meters, bool behind)
            {
                _thing = thing;
                Side = side;
                Meters = meters;
                Behind = behind;
            }

            public string Id => _thing.Id ?? string.Empty;

            public SweepKind Kind => _thing.Kind;

            /// <summary>How far to one side: -1 straight to the left, 1 straight to the right.</summary>
            public double Side { get; }

            public double Meters { get; }

            public bool Behind { get; }

            public bool IsOnOneSpotWith(Entry other)
            {
                double x = _thing.X - other._thing.X;
                double y = _thing.Y - other._thing.Y;
                double z = _thing.Z - other._thing.Z;
                return x * x + y * y + z * z <= OnePersonsSpotMeters * OnePersonsSpotMeters;
            }
        }
    }
}
