using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The pace of a pulse by what kind of thing it is (round 145).
    ///
    /// Until this round everything pulsed faster the nearer it was. In the first session
    /// with pulses a tavern made 27 sounds a second, 22 of them the townspeople's, and
    /// one companion who walked behind the player chimed 283 times in 50 seconds. The
    /// owner's word after it: people on the player's side and people on no side need no
    /// pace that speeds up as they come near. They should pulse, and not as fast.
    ///
    /// So people who are no enemies keep one calm pace, wherever they stand, and the
    /// beat lays them into one bar, one after the other (<see cref="PulseBeat"/>). How
    /// near they are is still in their sound: the nearer the higher and the louder, the
    /// codes every cue has. An enemy goes by the distance as before: an enemy who comes
    /// closer is what a pace has to say. A thing does too; nobody has asked otherwise.
    ///
    /// Pure, and never changed once made. <see cref="Pulses"/> has one and can be given
    /// another: the listening files play the same people at several paces.
    /// </summary>
    internal sealed class PulsePace
    {
        /// <summary>
        /// From one sound to the next, for someone who keeps the calm pace. With as many
        /// people as pulse at once, that is a sound every half second, and a quiet after
        /// each. The ear decides this number; a listening file plays a shorter and a
        /// longer one.
        /// </summary>
        public const double CalmSeconds = 2.0;

        /// <summary>The mod's own: people who are no enemies keep the calm pace.</summary>
        public static readonly PulsePace Calm = new PulsePace(CalmSeconds);

        /// <summary>As until round 145: every kind goes by how near it is.</summary>
        public static readonly PulsePace ByDistance = new PulsePace(null);

        private readonly double? _calmSeconds;

        /// <param name="calmSeconds">From one sound to the next for people who are no enemies. Null: they go by the distance, like everything else.</param>
        public PulsePace(double? calmSeconds)
        {
            if (calmSeconds is double seconds && !(seconds > 0 && seconds < double.PositiveInfinity))
            {
                throw new ArgumentOutOfRangeException(nameof(calmSeconds), calmSeconds, "A pace is a length of time.");
            }

            _calmSeconds = calmSeconds;
        }

        /// <summary>Whether a kind's pace is the same wherever its things are: the people who are no enemies.</summary>
        public bool KeepsOnePace(SweepKind kind)
        {
            return _calmSeconds.HasValue && (kind == SweepKind.Friendly || kind == SweepKind.Neutral);
        }

        /// <summary>From one sound of a thing to its next.</summary>
        /// <param name="byDistanceSeconds">What the distance code gives where the thing is now.</param>
        public double SecondsFor(SweepKind kind, double byDistanceSeconds)
        {
            return KeepsOnePace(kind) ? _calmSeconds!.Value : byDistanceSeconds;
        }
    }
}
