using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The recipe of one cue sound, as numbers (round 102, step 1b of the sound engine).
    /// <see cref="CueSynth.Cue"/> turns it into samples.
    ///
    /// A cue is a pitch with overtones above it, shaped by a quick rise and a dying away.
    /// Three of its numbers are the plan's codes: the overtones give it brightness, which
    /// the darker version loses (behind); the glide moves its pitch (above or below).
    /// Nothing here knows about places: <c>Placement</c> decides which version of a
    /// cue a place gets.
    /// </summary>
    internal sealed class CueSpec
    {
        /// <summary>The cue's pitch: the lowest of its tones, in hertz. With a glide, the pitch at the cue's middle.</summary>
        public double FrequencyHz { get; set; } = 1200;

        /// <summary>How long the cue lasts.</summary>
        public double Milliseconds { get; set; } = 100;

        /// <summary>
        /// The loudest sample of the cue as it is made, as a share of full scale. The darker
        /// version is made on the same scale, so it is the quieter one, as a sound behind is.
        /// </summary>
        public double Peak { get; set; } = 0.5;

        /// <summary>How many tones the cue has: its pitch and the overtones at whole multiples of it.</summary>
        public int Partials { get; set; } = 6;

        /// <summary>Each overtone's strength as a share of the one below it, above zero and at most one.</summary>
        public double PartialRolloff { get; set; } = 0.85;

        /// <summary>How far the cue has died away by its end, in decibels. 60 is a tick; a small number holds its tone.</summary>
        public double DecayDb { get; set; } = 18;

        /// <summary>
        /// How far the pitch travels over the cue, in semitones: positive rises, negative
        /// falls, zero stays. The travel is centred on <see cref="FrequencyHz"/>, so a rising
        /// and a falling cue are mirror images around the same pitch.
        /// </summary>
        public double GlideSemitones { get; set; }

        /// <summary>How much of its brightness the cue loses, in decibels above <see cref="DarkenCornerHz"/>. Zero leaves it as made.</summary>
        public double DarkenDb { get; set; }

        /// <summary>Where the darkening sets in: at this frequency half of it is reached, well below it nothing changes.</summary>
        public double DarkenCornerHz { get; set; } = 3000;

        public CueSpec Clone() => (CueSpec)MemberwiseClone();

        /// <summary>A copy with some numbers changed.</summary>
        public CueSpec With(Action<CueSpec> change)
        {
            CueSpec copy = Clone();
            change(copy);
            return copy;
        }
    }
}
