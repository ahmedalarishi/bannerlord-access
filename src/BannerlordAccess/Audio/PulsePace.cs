using System;
using System.Globalization;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The pace of a pulse by what kind of thing it is (round 145).
    ///
    /// Until round 145 everything pulsed faster the nearer it was. In the first session
    /// with pulses a tavern made 27 sounds a second, 22 of them the townspeople's, and
    /// one companion who walked behind the player chimed 283 times in 50 seconds. The
    /// owner's word after it: people on the player's side and people on no side need no
    /// pace that speeds up as they come near. They should pulse, and not as fast.
    ///
    /// So people who are no enemies keep a calm pace, wherever they stand. How near they
    /// are is still in their sound: the nearer the higher and the louder, the codes
    /// every cue has. An enemy goes by the distance as before: an enemy who comes closer
    /// is what a pace has to say. A thing keeps the calm pace too since round 149, by the
    /// owner's word. Until then a seat beside the player said itself six times a second.
    ///
    /// Everybody who keeps it keeps the very same, and each goes around by themselves
    /// (<see cref="PulseBeat"/>): they take no turns, as round 145 had them do. So two
    /// whose beats fall together stay together, as a quick double, for as long as both
    /// are there. Round 146 gave each person a pace a little their own against that, up
    /// to a tenth shorter or longer, and played both ways into one file. The owner's
    /// ear, round 147: the one pace for all sounds more natural.
    ///
    /// Pure, and never changed once made. <see cref="Pulses"/> has one and is given
    /// another when the player chooses another calm pace.
    /// </summary>
    internal sealed class PulsePace
    {
        /// <summary>
        /// From one sound to the next, for whatever is no enemy. The owner's word of round
        /// 149, after a session with the options screen's row at it. Round 146 had started
        /// with two seconds, from a listening file that played one townsman. The row offers
        /// that one still, and a shorter one.
        /// </summary>
        public const double CalmSeconds = 1.5;

        /// <summary>The mod's own: whatever is no enemy keeps the calm pace.</summary>
        public static readonly PulsePace Calm = new PulsePace(CalmSeconds);

        /// <summary>As until round 145: every kind goes by how near it is.</summary>
        public static readonly PulsePace ByDistance = new PulsePace(null);

        private readonly double? _calmSeconds;

        /// <param name="calmSeconds">From one sound to the next for whatever is no enemy. Null: it goes by the distance, as an enemy does.</param>
        public PulsePace(double? calmSeconds)
        {
            if (calmSeconds is double seconds && !(seconds > 0 && seconds < double.PositiveInfinity))
            {
                throw new ArgumentOutOfRangeException(nameof(calmSeconds), calmSeconds, "A pace is a length of time.");
            }

            _calmSeconds = calmSeconds;
        }

        /// <summary>
        /// The pace for a calm pace as the settings hold it: seconds, as text. A text
        /// that is no length of time leaves the mod's own.
        /// </summary>
        public static PulsePace FromSetting(string? calmSeconds)
        {
            return double.TryParse(calmSeconds, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds)
                && seconds > 0 && seconds < double.PositiveInfinity
                ? new PulsePace(seconds)
                : Calm;
        }

        /// <summary>Whether a kind's pace is the same wherever its things are: all but an enemy's.</summary>
        public bool KeepsOnePace(SweepKind kind)
        {
            return _calmSeconds.HasValue && kind != SweepKind.Hostile;
        }

        /// <summary>From one sound of a thing to its next.</summary>
        /// <param name="byDistanceSeconds">What the distance code gives where the thing is now.</param>
        public double SecondsFor(SweepKind kind, double byDistanceSeconds)
        {
            return KeepsOnePace(kind) ? _calmSeconds!.Value : byDistanceSeconds;
        }
    }
}
