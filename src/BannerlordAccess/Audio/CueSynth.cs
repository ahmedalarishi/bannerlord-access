using System;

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
    ///    frequency are weakened, each by what a shelf filter would take from it.
    /// </summary>
    internal static class CueSynth
    {
        /// <summary>The rate every cue is made at, in samples per second.</summary>
        public const int SampleRate = 48000;

        private const double EdgeSeconds = 0.002;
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
            double edge = Math.Min(EdgeSeconds * SampleRate, length / 4.0);
            double decayPerSample = spec.DecayDb * Math.Log(10) / 20.0 / length;
            double glideOctaves = spec.GlideSemitones / 12.0;

            // An overtone the sample rate cannot carry would fold back as a wrong pitch: it
            // is left out, for the whole cue, judged at the highest pitch the glide reaches.
            double highestPitch = spec.FrequencyHz * Math.Pow(2, Math.Abs(glideOctaves) / 2);
            int partials = Math.Min(spec.Partials, (int)Math.Ceiling(SampleRate / 2.0 / highestPitch) - 1);

            var shape = new double[length];
            double cycles = 0; // how far the pitch's own tone has come, in turns
            for (int i = 0; i < length; i++)
            {
                double frequency = spec.FrequencyHz * Math.Pow(2, glideOctaves * (i / (double)(length - 1) - 0.5));
                double sum = 0, strength = 1;
                for (int partial = 1; partial <= partials; partial++)
                {
                    double kept = spec.DarkenDb > 0 ? ShelfGain(partial * frequency, spec.DarkenCornerHz, spec.DarkenDb) : 1;
                    sum += strength * kept * Math.Sin(2 * Math.PI * partial * cycles);
                    strength *= spec.PartialRolloff;
                }

                shape[i] = sum * Math.Exp(-decayPerSample * i) * Edges(i, length, edge);
                cycles += frequency / SampleRate;
                cycles -= Math.Floor(cycles);
            }

            return shape;
        }

        /// <summary>
        /// What is left of a tone at this frequency when a sound is darkened: one well below
        /// the corner, the full cut well above it, half the cut (in decibels) at the corner.
        /// The curve is the textbook high shelf of the second order.
        /// </summary>
        internal static double ShelfGain(double frequencyHz, double cornerHz, double cutDb)
        {
            if (!(cutDb > 0))
            {
                return 1;
            }

            double a = Math.Pow(10, -cutDb / 40.0);
            double w2 = frequencyHz / cornerHz * (frequencyHz / cornerHz);
            double numerator = (1 - a * w2) * (1 - a * w2) + 2 * a * w2;
            double denominator = (a - w2) * (a - w2) + 2 * a * w2;
            return a * Math.Sqrt(numerator / denominator);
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

        /// <summary>The gentle rise at the start and fall at the end that make both ends exactly zero.</summary>
        private static double Edges(int i, int length, double edge)
        {
            double gain = 1;
            if (i < edge)
            {
                gain *= 0.5 * (1 - Math.Cos(Math.PI * i / edge));
            }

            int fromEnd = length - 1 - i;
            if (fromEnd < edge)
            {
                gain *= 0.5 * (1 - Math.Cos(Math.PI * fromEnd / edge));
            }

            return gain;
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

            return length;
        }
    }
}
