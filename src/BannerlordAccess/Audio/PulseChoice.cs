using System;
using System.Collections.Generic;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// What pulses are told of the scene at one moment: the listener, and things as they
    /// stand. A look gives everything that may sound; a read gives the things whose
    /// sound is due, as they stand when it plays.
    /// </summary>
    internal sealed class PulseScene
    {
        public PulseScene(ListenerPose listener, IReadOnlyList<SweepThing> things)
        {
            Listener = listener;
            Things = things ?? Array.Empty<SweepThing>();
        }

        public ListenerPose Listener { get; }

        public IReadOnlyList<SweepThing> Things { get; }
    }

    /// <summary>
    /// Which of the things around the listener pulse (round 144): the nearest
    /// <see cref="MostThings"/> within the reach of the distance code, where a sound
    /// still says how far a thing is. Each kind that is switched on keeps
    /// <see cref="KeptForEachKind"/> place for its nearest, and a thing on a person's own
    /// spot is theirs: the sweep's two rules (<see cref="ThingChoice"/>).
    ///
    /// The set must not flicker at its edge: people shift about, and a sound that comes
    /// and goes says something that is not there. So what sounds already is counted as
    /// nearer than it is (<see cref="HeldAsIfAt"/>), against another thing for a place
    /// and at the end of the reach.
    ///
    /// Pure, and made afresh at every look. What it gives holds identities, kinds and
    /// paces; where a thing is, is read again as its sound plays.
    /// </summary>
    internal static class PulseChoice
    {
        /// <summary>
        /// How many things pulse at once, at the most. Six until round 145: in the
        /// listening file that played two, four and six people of one kind, four were
        /// the most that could still be told apart, each one and where they stand.
        /// </summary>
        public const int MostThings = 4;

        /// <summary>How many places each kind keeps for its nearest, however near the things of other kinds are.</summary>
        public const int KeptForEachKind = 1;

        /// <summary>
        /// What sounds already counts as this share of its distance. Another thing takes
        /// its place only when it is nearer by more than a fifth, and it stays until it is
        /// a quarter beyond the reach.
        /// </summary>
        public const double HeldAsIfAt = 0.8;

        /// <param name="isOn">Whether a kind is switched on.</param>
        /// <param name="soundsAlready">Whether a thing sounds already, by its identity.</param>
        /// <param name="coding">The codes every cue has: the reach, and the pace by distance.</param>
        /// <param name="pace">Which kinds keep one pace wherever they are, and which pace each of their things has.</param>
        /// <returns>The things that pulse from now on, nearest first.</returns>
        public static List<PulseThing> Make(
            PulseScene scene, Func<SweepKind, bool> isOn, Func<string, bool> soundsAlready, CueCoding coding, PulsePace pace)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            if (pace == null)
            {
                throw new ArgumentNullException(nameof(pace));
            }

            var inReach = new List<Candidate>();
            foreach (SweepThing thing in scene.Things)
            {
                if (thing.Id == null || !isOn(thing.Kind))
                {
                    continue;
                }

                double x = thing.X - scene.Listener.X;
                double y = thing.Y - scene.Listener.Y;
                double z = thing.Z - scene.Listener.Z;
                double meters = Math.Sqrt(x * x + y * y + z * z);

                // Within the reach. A place that is not a number is no place: for it
                // this comparison is false, and it is left out with what is too far.
                double counted = soundsAlready(thing.Id) ? meters * HeldAsIfAt : meters;
                if (counted <= coding.FarMeters)
                {
                    inReach.Add(new Candidate(thing, meters, counted));
                }
            }

            List<Candidate> nearestFirst = ThingChoice.WithoutWhatIsOnAPersonsSpot(inReach, candidate => candidate.Thing);
            nearestFirst.Sort(NearestFirst);
            List<Candidate> chosen = ThingChoice.NearestOfEachKind(nearestFirst, candidate => candidate.Thing.Kind, KeptForEachKind, MostThings);
            chosen.Sort(NearestFirst);

            var pulsing = new List<PulseThing>(chosen.Count);
            foreach (Candidate candidate in chosen)
            {
                float meters = (float)candidate.Meters;
                SweepKind kind = candidate.Thing.Kind;
                pulsing.Add(new PulseThing(
                    candidate.Thing.Id, kind, meters, pace.SecondsFor(kind, candidate.Thing.Id, Placement.PeriodAt(meters, coding)), pace.KeepsOnePace(kind)));
            }

            return pulsing;
        }

        private static int NearestFirst(Candidate one, Candidate other)
        {
            int byDistance = one.Counted.CompareTo(other.Counted);
            return byDistance != 0 ? byDistance : string.CompareOrdinal(one.Thing.Id, other.Thing.Id);
        }

        private readonly struct Candidate
        {
            public Candidate(in SweepThing thing, double meters, double counted)
            {
                Thing = thing;
                Meters = meters;

                // To the millimeter, so that two things that are equally far by any
                // sensible measure go by their identity, and not by the last digit.
                Counted = Math.Round(counted, 3);
            }

            public SweepThing Thing { get; }

            /// <summary>How far it is.</summary>
            public double Meters { get; }

            /// <summary>How far it counts as: nearer than it is, where it sounds already.</summary>
            public double Counted { get; }
        }
    }
}
