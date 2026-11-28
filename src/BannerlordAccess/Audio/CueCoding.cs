namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The plan's codes as numbers (round 102, step 1b of the sound engine): one code for
    /// each thing a sound tells.
    ///
    ///  - Left or right: the rendering. Nothing to set here.
    ///  - Ahead or behind: timbre. Behind is darker, in <see cref="DarknessSteps"/> steps
    ///    down to <see cref="DarkestDb"/>.
    ///  - Above or below: a glide inside the cue, <see cref="GlideSemitones"/> wide. Rising
    ///    means above, falling below, none level.
    ///  - Near or far: rate. Faster means nearer; volume follows as the second sign and
    ///    never falls to nothing. Since round 103 the pitch is the third sign: a nearer
    ///    cue is higher, in <see cref="PitchSteps"/> steps down to
    ///    <see cref="FarPitchSemitones"/> lower at the far end. A listener asked for it:
    ///    the pace takes two repeats to hear, the pitch is there in one. It is the whole
    ///    cue moved down, where the glide for height is a move inside the cue.
    ///
    /// Both sides read the same object: <see cref="CueVersions"/> makes each cue's versions
    /// by it, and <see cref="Placement"/> chooses among them by it, so the two cannot
    /// disagree. These are the numbers a sounds screen will let a player change.
    /// </summary>
    internal sealed class CueCoding
    {
        /// <summary>How many versions of a cue there are from as made (ahead and at the sides) to darkest (straight behind).</summary>
        public int DarknessSteps { get; set; } = 5;

        /// <summary>What the darkest version has lost above the cue's corner, in decibels.</summary>
        public double DarkestDb { get; set; } = 10;

        /// <summary>How far a cue's pitch travels when it says above or below, in semitones.</summary>
        public double GlideSemitones { get; set; } = 7;

        /// <summary>A place within this angle of level has no glide.</summary>
        public float LevelBandDegrees { get; set; } = 10f;

        /// <summary>A place within this height of the listener's has no glide, whatever the angle: a step, a table.</summary>
        public float LevelBandMeters { get; set; } = 1f;

        /// <summary>At this distance and nearer, a repeating cue repeats at its fastest and plays at its full volume.</summary>
        public float NearMeters { get; set; } = 2f;

        /// <summary>At this distance and farther, a repeating cue repeats at its slowest and plays at its lowest volume.</summary>
        public float FarMeters { get; set; } = 60f;

        /// <summary>The time from one repeat to the next at <see cref="NearMeters"/>.</summary>
        public float NearPeriodSeconds { get; set; } = 0.16f;

        /// <summary>The time from one repeat to the next at <see cref="FarMeters"/>.</summary>
        public float FarPeriodSeconds { get; set; } = 1.0f;

        /// <summary>The volume left at <see cref="FarMeters"/>, as a share of the volume at <see cref="NearMeters"/>.</summary>
        public float FarGain { get; set; } = 0.35f;

        /// <summary>How many versions of a cue there are from as made (near) to lowest (far).</summary>
        public int PitchSteps { get; set; } = 8;

        /// <summary>
        /// How much lower a cue is at <see cref="FarMeters"/> than at <see cref="NearMeters"/>,
        /// in semitones. Zero switches the sign off. A fifth by default: enough to hear a
        /// distance in a single cue, and little enough that the lowest ping stays well
        /// above the highest knock, so that what a cue is does not get mixed up with how
        /// far it is.
        /// </summary>
        public double FarPitchSemitones { get; set; } = 7;

        /// <summary>The loudness every cue is brought to, as made and level, by the cue measure of <see cref="Loudness"/>.</summary>
        public double LoudnessLkfs { get; set; } = -26;
    }
}
