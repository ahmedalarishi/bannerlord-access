using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Audio
{
    /// <summary>One more note of a cue that is a chord: where it stands above the pitch, and how strong it is beside it.</summary>
    internal readonly struct ChordNote
    {
        public ChordNote(double multiple, double strength)
        {
            Multiple = multiple;
            Strength = strength;
        }

        /// <summary>The note as a multiple of the cue's pitch: 1.5 is a fifth above it.</summary>
        public double Multiple { get; }

        /// <summary>The note's strength as a share of the pitch's own.</summary>
        public double Strength { get; }
    }

    /// <summary>
    /// The recipe of one cue sound, as numbers (round 102, step 1b of the sound engine).
    /// <see cref="CueSynth.Cue"/> turns it into samples.
    ///
    /// A cue is a pitch with overtones above it, shaped by a quick rise and a dying away.
    /// Three of its numbers are the plan's codes: the overtones give it brightness, which
    /// the darker version loses (behind); the glide moves its pitch (above or below).
    /// Nothing here knows about places: <c>Placement</c> decides which version of a
    /// cue a place gets.
    ///
    /// Round 121, for the sounds of people: what a cue is has to be told at any distance,
    /// and the distance moves its pitch. So a cue can differ from another by more than its
    /// pitch and its overtones: by a slow rise, by overtones that open one after the
    /// other, by beats that make it rough, by notes that make it a chord. A recipe that
    /// names none of them is the struck, plain cue of before.
    /// </summary>
    internal sealed class CueSpec
    {
        /// <summary>The rise and the fall of a cue that is struck: just long enough that neither end clicks.</summary>
        public const double StruckMilliseconds = 2;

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

        /// <summary>How long the cue takes to rise to its strength. Two is a strike; tens of milliseconds are a swell.</summary>
        public double RiseMilliseconds { get; set; } = StruckMilliseconds;

        /// <summary>How long the cue takes to fall silent at its very end. Two only keeps it from clicking; more lets it fade.</summary>
        public double FallMilliseconds { get; set; } = StruckMilliseconds;

        /// <summary>
        /// How much longer each whole step up the overtones takes to rise, in milliseconds.
        /// The overtones then come in one after the other, and the sound opens as a mouth
        /// does on "woo". Zero: all rise together.
        /// </summary>
        public double OvertoneLagMilliseconds { get; set; }

        /// <summary>How many times a second the cue's strength dips. Some sixty times a second are heard as a rough sound, not as dips.</summary>
        public double BeatHz { get; set; }

        /// <summary>How deep each dip goes, from zero (none) to one (down to silence).</summary>
        public double BeatDepth { get; set; }

        /// <summary>More notes that sound with the pitch, each with its own overtones. None: a single note.</summary>
        public IReadOnlyList<ChordNote> Chord { get; set; } = Array.Empty<ChordNote>();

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

        /// <summary>The cue's notes: its own pitch, then those of its chord.</summary>
        public IEnumerable<ChordNote> Notes() => new[] { new ChordNote(1, 1) }.Concat(Chord);

        /// <summary>
        /// One note's tones, each as a multiple of the cue's pitch with its strength: the
        /// note itself, then its overtones at whole multiples of it, from the lowest up.
        /// </summary>
        public IEnumerable<(double Multiple, double Strength)> TonesOf(ChordNote note)
        {
            double strength = note.Strength;
            for (int partial = 1; partial <= Partials; partial++)
            {
                yield return (partial * note.Multiple, strength);
                strength *= PartialRolloff;
            }
        }

        /// <summary>Every tone the recipe names, note by note.</summary>
        public IEnumerable<(double Multiple, double Strength)> Tones() => Notes().SelectMany(TonesOf);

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
