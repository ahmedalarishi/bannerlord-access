using System;
using System.Globalization;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The pace of a pulse by what kind of thing it is (round 145), and for people who
    /// are no enemies also by who they are (round 146).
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
    /// is what a pace has to say. A thing does too; nobody has asked otherwise.
    ///
    /// Round 145 gave them all the very same pace and laid them into one bar, one after
    /// the other. The owner's ear, on the listening files of that round: they are not
    /// to take turns. Since round 146 each goes around by itself
    /// (<see cref="PulseBeat"/>). With the very same pace, two whose beats fall together
    /// would then sound together at every round, for as long as both are there. So each
    /// person's pace is a little their own: the calm pace, longer or shorter by up to
    /// <see cref="OwnPaceWithin"/> of it, worked out from who they are
    /// (<see cref="IdentityShare"/>). A person has the same pace every time, and two
    /// beats that fall together part again.
    ///
    /// Pure, and never changed once made. <see cref="Pulses"/> has one and is given
    /// another when the player chooses another calm pace; the listening files play the
    /// same people at several.
    /// </summary>
    internal sealed class PulsePace
    {
        /// <summary>
        /// From one sound to the next, for someone who is no enemy, before it is made
        /// their own. The owner's word of round 146, from the listening file that played
        /// one townsman at this pace. A row of the options screen offers shorter ones.
        /// </summary>
        public const double CalmSeconds = 2.0;

        /// <summary>
        /// How far a person's own pace may lie from the calm pace, as a share of it: a
        /// tenth, so 1.8 to 2.2 seconds at two. Two people's paces then differ by 0.13
        /// seconds on the average, and that is how far two who began together are apart
        /// one round later. The ear decides this number: a listening file of round 146
        /// plays it against no width at all.
        /// </summary>
        public const double OwnPaceWithin = 0.1;

        /// <summary>The mod's own: people who are no enemies keep the calm pace, each a little their own.</summary>
        public static readonly PulsePace Calm = new PulsePace(CalmSeconds);

        /// <summary>As until round 145: every kind goes by how near it is.</summary>
        public static readonly PulsePace ByDistance = new PulsePace(null);

        /// <summary>
        /// What a person's own pace is worked out with, beside who they are. Without it
        /// the pace would come from the same number as their first beat, and two who
        /// begin together would keep nearly the same pace: the very two that have to part.
        /// </summary>
        private const string OwnPacePurpose = "pace";

        private readonly double? _calmSeconds;
        private readonly double _ownPaceWithin;

        /// <param name="calmSeconds">From one sound to the next for people who are no enemies. Null: they go by the distance, like everything else.</param>
        /// <param name="ownPaceWithin">How far a person's own pace may lie from it, as a share of it. Nothing: everyone keeps exactly the calm pace.</param>
        public PulsePace(double? calmSeconds, double ownPaceWithin = OwnPaceWithin)
        {
            if (calmSeconds is double seconds && !(seconds > 0 && seconds < double.PositiveInfinity))
            {
                throw new ArgumentOutOfRangeException(nameof(calmSeconds), calmSeconds, "A pace is a length of time.");
            }

            // At the whole of it the quickest person's pace would be no time at all.
            if (!(ownPaceWithin >= 0 && ownPaceWithin < 1))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ownPaceWithin), ownPaceWithin, "A person's own pace lies within less than the whole of the calm pace.");
            }

            _calmSeconds = calmSeconds;
            _ownPaceWithin = ownPaceWithin;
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

        /// <summary>Whether a kind's pace is the same wherever its things are: the people who are no enemies.</summary>
        public bool KeepsOnePace(SweepKind kind)
        {
            return _calmSeconds.HasValue && (kind == SweepKind.Friendly || kind == SweepKind.Neutral);
        }

        /// <summary>From one sound of a thing to its next.</summary>
        /// <param name="id">The thing's identity: someone who keeps one pace has their own by it.</param>
        /// <param name="byDistanceSeconds">What the distance code gives where the thing is now.</param>
        public double SecondsFor(SweepKind kind, string id, double byDistanceSeconds)
        {
            if (!KeepsOnePace(kind))
            {
                return byDistanceSeconds;
            }

            // The number is more than nothing and at the most one. So this runs from the
            // shorter end to the longer one, and for a number of a half it is the calm
            // pace itself.
            double offTheMiddle = 2 * IdentityShare.Of(id, OwnPacePurpose) - 1;
            return _calmSeconds!.Value * (1 + _ownPaceWithin * offTheMiddle);
        }
    }
}
