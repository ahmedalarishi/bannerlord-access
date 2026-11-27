using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// Makes the mod's cue sounds as samples (round 100). Cue sounds are code, not files:
    /// nothing to license, nothing to edit by ear, every cue described by numbers and the
    /// same on every machine. Pure: no device, no game.
    ///
    /// Step 1a needs one sound, the tick. The cue vocabulary of the plan (a sound per
    /// system and per kind of thing, the glide for height, loudness matched by
    /// measurement) is built on this in step 1b.
    /// </summary>
    internal static class CueSynth
    {
        /// <summary>The rate every cue is made at, in samples per second.</summary>
        public const int SampleRate = 48000;

        private const double AttackSeconds = 0.002;

        /// <summary>
        /// A short tick: one pitch, rising within two milliseconds and dying away to a
        /// thousandth of its strength by the end. It begins and ends at exactly zero, so
        /// it cannot click, and its loudest sample is <paramref name="peak"/> of full scale.
        /// Mono, 16 bit, at <see cref="SampleRate"/>.
        /// </summary>
        public static short[] Tick(double frequencyHz = 2000, double milliseconds = 60, double peak = 0.5)
        {
            if (!(frequencyHz > 0) || frequencyHz >= SampleRate / 2.0)
            {
                throw new ArgumentOutOfRangeException(nameof(frequencyHz), "A pitch must lie between zero and half the sample rate.");
            }

            int length = (int)(SampleRate * milliseconds / 1000.0);
            if (!(milliseconds > 0) || length < 16)
            {
                throw new ArgumentOutOfRangeException(nameof(milliseconds), "A tick needs some length.");
            }

            if (!(peak > 0) || peak > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(peak), "The peak is a share of full scale, above zero and at most one.");
            }

            double edge = Math.Min(AttackSeconds * SampleRate, length / 4.0);
            double decayPerSample = Math.Log(1000.0) / length;
            var shape = new double[length];
            double loudest = 0;
            for (int i = 0; i < length; i++)
            {
                double envelope = Math.Exp(-decayPerSample * i);
                if (i < edge)
                {
                    envelope *= 0.5 * (1 - Math.Cos(Math.PI * i / edge));
                }

                int fromEnd = length - 1 - i;
                if (fromEnd < edge)
                {
                    envelope *= 0.5 * (1 - Math.Cos(Math.PI * fromEnd / edge));
                }

                shape[i] = envelope * Math.Sin(2 * Math.PI * frequencyHz * i / SampleRate);
                loudest = Math.Max(loudest, Math.Abs(shape[i]));
            }

            double scale = peak * short.MaxValue / loudest;
            var samples = new short[length];
            for (int i = 0; i < length; i++)
            {
                samples[i] = (short)Math.Round(shape[i] * scale);
            }

            return samples;
        }
    }
}
