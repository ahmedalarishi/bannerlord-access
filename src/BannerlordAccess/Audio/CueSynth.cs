using System;
using System.Linq;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// Makes the mod's cue sounds as samples (round 100; the cue's shape in round 102). Cue
    /// sounds are code, not files: nothing to license, nothing to edit by ear, every cue
    /// described by numbers and the same on every machine. Pure: no device, no game.
    ///
    /// What a cue tells by its own shape is made here and not in the sound device, so it is
    /// the same through every output and can be tested as numbers:
    ///  - brightness, from overtones at whole multiples of the pitch;
    ///  - a glide of the pitch, the plan's code for above (rising) and below (falling);
    ///  - a darker version, the plan's code for behind: the overtones above a corner
    ///    frequency are weakened, each by what a shelf filter would take from it;
    ///  - what a cue is, beyond its pitch and its overtones (round 121): how it rises and
    ///    ends, whether its overtones open one after the other, beats that make it rough,
    ///    and the notes of a chord.
    /// </summary>
    internal static class CueSynth
    {
        /// <summary>The rate every cue is made at, in samples per second.</summary>
        public const int SampleRate = 48000;

        private const double LargestGlideSemitones = 24;

        /// <summary>
        /// A short tick: one pitch, rising within two milliseconds and dying away to a
        /// thousandth of its strength by the end. It begins and ends at exactly zero, so
        /// it cannot click, and its loudest sample is <paramref name="peak"/> of full scale.
        /// Mono, 16 bit, at <see cref="SampleRate"/>.
        /// </summary>
        public static short[] Tick(double frequencyHz = 2000, double milliseconds = 60, double peak = 0.5)
        {
            return Cue(new CueSpec
            {
                FrequencyHz = frequencyHz,
                Milliseconds = milliseconds,
                Peak = peak,
                Partials = 1,
                DecayDb = 60,
            });
        }

        /// <summary>
        /// The cue a recipe describes: mono, 16 bit, at <see cref="SampleRate"/>. It begins
        /// and ends at exactly zero. The loudest sample of the cue as made (not darkened) is
        /// the recipe's peak; a darkened cue is made on that same scale.
        /// </summary>
        public static short[] Cue(CueSpec spec)
        {
            double[] shape = Shape(spec);
            double[] asMade = spec.DarkenDb > 0 ? Shape(spec.With(s => s.DarkenDb = 0)) : shape;
            return Quantize(shape, spec.Peak / Loudest(asMade));
        }

        /// <summary>
        /// The cue's samples before they are scaled: the pitch's own tone has the strength
        /// one. For callers that set the scale themselves (the cue bank matches loudness
        /// across cues and keeps one scale for all versions of a cue).
        /// </summary>
        internal static double[] Shape(CueSpec spec)
        {
            int length = Validate(spec);
            double decayPerSample = spec.DecayDb * Math.Log(10) / 20.0 / length;
            double glideOctaves = spec.GlideSemitones / 12.0;

            double highestPitch = spec.FrequencyHz * Math.Pow(2, Math.Abs(glideOctaves) / 2);
            Note[] notes = spec.Notes().Select(note => new Note(spec, note, highestPitch, length)).ToArray();
            double fall = EdgeSamples(spec.FallMilliseconds, length);
            double beatPerSample = 2 * Math.PI * spec.BeatHz / SampleRate;

            // A darker version is made while the game runs, the first time a place asks for
            // it. So what stays the same from one sample to the next is worked out once.
            bool glides = spec.GlideSemitones != 0;
            double frequency = spec.FrequencyHz;
            double cycles = 0; // how far the pitch's own tone has come, in turns
            var shape = new double[length];
            for (int i = 0; i < length; i++)
            {
                if (glides)
                {
                    frequency = spec.FrequencyHz * Math.Pow(2, glideOctaves * (i / (double)(length - 1) - 0.5));
                }

                double sum = 0;
                foreach (Note note in notes)
                {
                    if (i == 0 || glides)
                    {
                        note.DarkenAt(frequency);
                    }

                    sum += note.Sample(i, cycles);
                }

                double beat = spec.BeatDepth > 0 ? 1 - spec.BeatDepth * 0.5 * (1 - Math.Cos(beatPerSample * i)) : 1;
                shape[i] = sum * Math.Exp(-decayPerSample * i) * beat * Edge(length - 1 - i, fall);
                cycles += frequency / SampleRate;
            }

            return shape;
        }

        /// <summary>One note of a cue while the cue is made: its own tone and its overtones.</summary>
        private sealed class Note
        {
            private readonly (double Multiple, double Strength)[] _tones;
            private readonly double[] _rises;
            private readonly double[] _kept;
            private readonly double _multiple;
            private readonly double _cornerHz;
            private readonly double _shelf;

            public Note(CueSpec spec, ChordNote note, double highestPitch, int length)
            {
                // A tone the sample rate cannot carry would fold back as a wrong pitch: it is
                // left out, for the whole cue, judged at the highest pitch the glide reaches.
                _tones = spec.TonesOf(note).Where(tone => tone.Multiple * highestPitch < SampleRate / 2.0).ToArray();

                // Each tone's own rise: the higher it stands, the later it is there. Without a
                // lag they are all the same.
                _rises = _tones
                    .Select(tone => EdgeSamples(spec.RiseMilliseconds + (tone.Multiple - 1) * spec.OvertoneLagMilliseconds, length))
                    .ToArray();
                _kept = _tones.Select(tone => 1.0).ToArray();
                _multiple = note.Multiple;
                _cornerHz = spec.DarkenCornerHz;
                _shelf = ShelfAmount(spec.DarkenDb);
            }

            /// <summary>Works out what the darkening leaves of each tone while the cue's pitch is this one.</summary>
            public void DarkenAt(double pitchHz)
            {
                for (int tone = 0; _shelf < 1 && tone < _tones.Length; tone++)
                {
                    _kept[tone] = ShelfCurve(_tones[tone].Multiple * pitchHz / _cornerHz, _shelf);
                }
            }

            /// <summary>
            /// The note at one sample. Its tones stand at whole multiples of it, and the sine
            /// of each multiple follows from the two below it. So a sample costs one sine and
            /// one cosine, however many overtones there are.
            /// </summary>
            public double Sample(int i, double cycles)
            {
                double turn = 2 * Math.PI * _multiple * cycles;
                double twiceCosine = 2 * Math.Cos(turn);
                double below = 0;
                double here = Math.Sin(turn);
                double sum = 0;
                for (int tone = 0; tone < _tones.Length; tone++)
                {
                    sum += _tones[tone].Strength * _kept[tone] * Edge(i, _rises[tone]) * here;
                    double above = twiceCosine * here - below;
                    below = here;
                    here = above;
                }

                return sum;
            }
        }

        /// <summary>
        /// What is left of a tone at this frequency when a sound is darkened: one well below
        /// the corner, the full cut well above it, half the cut (in decibels) at the corner.
        /// The curve is the textbook high shelf of the second order.
        /// </summary>
        internal static double ShelfGain(double frequencyHz, double cornerHz, double cutDb)
        {
            return cutDb > 0 ? ShelfCurve(frequencyHz / cornerHz, ShelfAmount(cutDb)) : 1;
        }

        /// <summary>The shelf's constant for a cut: one when nothing is cut, smaller the deeper the cut.</summary>
        private static double ShelfAmount(double cutDb) => Math.Pow(10, -cutDb / 40.0);

        /// <summary>The shelf's curve: what is left of a tone this many times as high as the corner.</summary>
        private static double ShelfCurve(double timesTheCorner, double amount)
        {
            double squared = timesTheCorner * timesTheCorner;
            double numerator = (1 - amount * squared) * (1 - amount * squared) + 2 * amount * squared;
            double denominator = (amount - squared) * (amount - squared) + 2 * amount * squared;
            return amount * Math.Sqrt(numerator / denominator);
        }

        /// <summary>Samples on a scale where one is full scale, as 16 bit. A sample beyond full scale is refused, never clipped.</summary>
        internal static short[] Quantize(double[] shape, double scale)
        {
            var samples = new short[shape.Length];
            for (int i = 0; i < shape.Length; i++)
            {
                double value = shape[i] * scale * short.MaxValue;
                if (Math.Abs(value) > short.MaxValue + 0.5)
                {
                    throw new InvalidOperationException("The sound would clip: a sample lies beyond full scale.");
                }

                samples[i] = (short)Math.Round(value);
            }

            return samples;
        }

        /// <summary>The largest sample of a sound, without its sign.</summary>
        internal static double Loudest(double[] shape)
        {
            double loudest = 0;
            foreach (double sample in shape)
            {
                loudest = Math.Max(loudest, Math.Abs(sample));
            }

            return loudest;
        }

        /// <summary>How many samples an edge takes. One that only keeps a cue from clicking never takes more than a quarter of it.</summary>
        private static double EdgeSamples(double milliseconds, int length)
        {
            double samples = milliseconds * SampleRate / 1000.0;
            return milliseconds <= CueSpec.StruckMilliseconds ? Math.Min(samples, length / 4.0) : samples;
        }

        /// <summary>The gentle rise at the start, or fall at the end, so many samples from that end: exactly zero at the end itself.</summary>
        private static double Edge(int fromEnd, double samples)
        {
            return fromEnd < samples ? 0.5 * (1 - Math.Cos(Math.PI * fromEnd / samples)) : 1;
        }

        private static bool IsEdge(double milliseconds, double cue)
        {
            return milliseconds > 0 && (milliseconds <= CueSpec.StruckMilliseconds || milliseconds <= cue / 2);
        }

        /// <summary>Refuses a recipe that cannot be a sound, and says how many samples a good one has.</summary>
        private static int Validate(CueSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!(spec.FrequencyHz > 0) || spec.FrequencyHz >= SampleRate / 2.0)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "A pitch must lie between zero and half the sample rate.");
            }

            if (!(Math.Abs(spec.GlideSemitones) <= LargestGlideSemitones)
                || spec.FrequencyHz * Math.Pow(2, Math.Abs(spec.GlideSemitones) / 24.0) >= SampleRate / 2.0)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "The glide carries the pitch out of what the sample rate can hold, or is larger than two octaves.");
            }

            int length = (int)(SampleRate * spec.Milliseconds / 1000.0);
            if (!(spec.Milliseconds > 0) || length < 16)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "A cue needs some length.");
            }

            if (!(spec.Peak > 0) || spec.Peak > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "The peak is a share of full scale, above zero and at most one.");
            }

            if (spec.Partials < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "A cue has at least its own pitch.");
            }

            if (!(spec.PartialRolloff > 0) || spec.PartialRolloff > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "An overtone's share of the one below it lies above zero and at most at one.");
            }

            if (!(spec.DecayDb >= 0) || !(spec.DarkenDb >= 0) || !(spec.DarkenCornerHz > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "The dying away and the darkening are not negative, and the darkening needs a corner above zero.");
            }

            if (!IsEdge(spec.RiseMilliseconds, spec.Milliseconds) || !IsEdge(spec.FallMilliseconds, spec.Milliseconds))
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "A cue's rise and its fall take some time, and at most half of the cue each.");
            }

            if (spec.Chord == null || spec.Chord.Any(note => !(note.Multiple > 0) || !(note.Strength > 0)))
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "A note of a chord has a pitch and a strength above zero.");
            }

            double lastRise = spec.RiseMilliseconds + (spec.Tones().Max(tone => tone.Multiple) - 1) * spec.OvertoneLagMilliseconds;
            if (!(spec.OvertoneLagMilliseconds >= 0) || lastRise > spec.Milliseconds)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "The overtones' lag is not negative, and the last of them has risen before the cue ends.");
            }

            if (!(spec.BeatHz >= 0) || !(spec.BeatDepth >= 0) || spec.BeatDepth > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "Beats do not come less often than never, and a dip goes from none down to silence.");
            }

            return length;
        }
    }
}
