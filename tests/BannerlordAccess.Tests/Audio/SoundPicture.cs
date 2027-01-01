using System;
using System.Linq;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// What an ear gets of a short sound, as a picture that two sounds can be compared by
    /// (round 121): how its loudness lies over time, in steps of five milliseconds, and
    /// over the ear's critical bands. The whole picture adds up to one, so the volume does
    /// not count.
    ///
    /// What it is for: the sounds that say what a thing is must be told apart at any two
    /// distances, while the distance moves their pitch. <see cref="Apart"/> is zero for
    /// the same picture and two for pictures that share nothing. The number means little
    /// by itself. It is held against a pair that a listener tells apart with ease, the
    /// ping and the knock. It does not see fast beats: how rough a sound is has a measure
    /// of its own in the cue tests.
    /// </summary>
    internal static class SoundPicture
    {
        private const int Rate = 48000;
        private const int Hop = Rate / 200;
        private const int Window = Rate / 50;
        private const int Moments = 48;
        private const int Bands = 24;
        private const double Compression = 0.23; // loudness grows with the 0.23rd power of energy
        private const double Unheard = 1e-5;     // fifty decibels under the sound's strongest moment

        /// <summary>The critical band in which each step of a window's spectrum lies.</summary>
        private static readonly int[] BandOf = BandOfEach(Spectrum.Power(new float[Window], 1, 0, 0, Window).Length);

        public static double[] Of(short[] samples)
        {
            // Half a window of silence first, so that the start has a moment of its own.
            var padded = new float[Window / 2 + Math.Max(samples.Length, Moments * Hop) + 2 * Window];
            for (int i = 0; i < samples.Length; i++)
            {
                padded[Window / 2 + i] = samples[i] / 32768f;
            }

            var energy = new double[Moments * Bands];
            double strongest = 0;

            // No moment is looked at that begins after the end of the sound: it holds silence.
            for (int moment = 0; moment < Moments && moment * Hop < Window / 2 + samples.Length; moment++)
            {
                double[] power = Spectrum.Power(padded, 1, 0, moment * Hop, Window);
                for (int bin = 1; bin < power.Length; bin++)
                {
                    energy[moment * Bands + BandOf[bin]] += power[bin];
                }
            }

            foreach (double one in energy)
            {
                strongest = Math.Max(strongest, one);
            }

            double floor = Math.Pow(strongest * Unheard, Compression), whole = 0;
            for (int i = 0; i < energy.Length; i++)
            {
                energy[i] = Math.Max(0, Math.Pow(energy[i], Compression) - floor);
                whole += energy[i];
            }

            for (int i = 0; i < energy.Length; i++)
            {
                energy[i] /= whole;
            }

            return energy;
        }

        private static int[] BandOfEach(int steps)
        {
            double binHertz = Rate / (2.0 * steps);
            return Enumerable.Range(0, steps).Select(bin => Math.Min(Bands - 1, (int)Sharpness.Bark(bin * binHertz))).ToArray();
        }

        /// <summary>How far two pictures lie apart: zero for the same, two for pictures that share nothing.</summary>
        public static double Apart(double[] one, double[] other)
        {
            double sum = 0;
            for (int i = 0; i < one.Length; i++)
            {
                sum += Math.Abs(one[i] - other[i]);
            }

            return sum;
        }
    }
}
