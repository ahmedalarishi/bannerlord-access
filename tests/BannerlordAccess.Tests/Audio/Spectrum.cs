using System;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// How a stretch of sound divides over the frequencies (round 102): the tool the motion
    /// tests use to tell a smooth change from a click. A click is short, and what is short
    /// in time is broad in frequency: it puts energy far from the tone that was playing.
    /// </summary>
    internal static class Spectrum
    {
        /// <summary>
        /// The power at each frequency of a stretch of one channel, from zero up to half
        /// the sample rate, in equal steps of <c>rate / result.Length / 2</c> hertz. The
        /// stretch is faded in and out (a Hann window), so that the tone itself does not
        /// smear over the far frequencies.
        /// </summary>
        public static double[] Power(float[] interleaved, int channels, int channel, int fromFrame, int frames)
        {
            int size = 1;
            while (size < frames)
            {
                size <<= 1;
            }

            var real = new double[size];
            var imaginary = new double[size];
            for (int i = 0; i < frames; i++)
            {
                double window = 0.5 * (1 - Math.Cos(2 * Math.PI * i / (frames - 1)));
                real[i] = interleaved[(fromFrame + i) * channels + channel] * window;
            }

            Transform(real, imaginary);

            var power = new double[size / 2];
            for (int i = 0; i < power.Length; i++)
            {
                power[i] = real[i] * real[i] + imaginary[i] * imaginary[i];
            }

            return power;
        }

        /// <summary>
        /// The power at each frequency of a whole sound, as it is: no fade is laid over it.
        /// For a sound that begins and ends in silence by itself, as a cue does.
        /// </summary>
        public static double[] Power(double[] samples)
        {
            int size = 2;
            while (size < samples.Length)
            {
                size <<= 1;
            }

            var real = new double[size];
            var imaginary = new double[size];
            Array.Copy(samples, real, samples.Length);
            Transform(real, imaginary);

            var power = new double[size / 2];
            for (int i = 0; i < power.Length; i++)
            {
                power[i] = real[i] * real[i] + imaginary[i] * imaginary[i];
            }

            return power;
        }

        /// <summary>The share of a stretch's power that lies at or above a frequency.</summary>
        public static double ShareAbove(double[] power, double hertz, int sampleRate)
        {
            double binHertz = sampleRate / (2.0 * power.Length);
            double whole = 0, above = 0;
            for (int i = 0; i < power.Length; i++)
            {
                whole += power[i];
                if (i * binHertz >= hertz)
                {
                    above += power[i];
                }
            }

            return whole > 0 ? above / whole : 0;
        }

        /// <summary>The fast Fourier transform, in place, for a length that is a power of two.</summary>
        private static void Transform(double[] real, double[] imaginary)
        {
            int n = real.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1)
                {
                    j ^= bit;
                }

                j ^= bit;
                if (i < j)
                {
                    (real[i], real[j]) = (real[j], real[i]);
                    (imaginary[i], imaginary[j]) = (imaginary[j], imaginary[i]);
                }
            }

            for (int length = 2; length <= n; length <<= 1)
            {
                double angle = -2 * Math.PI / length;
                double stepReal = Math.Cos(angle), stepImaginary = Math.Sin(angle);
                for (int start = 0; start < n; start += length)
                {
                    double turnReal = 1, turnImaginary = 0;
                    for (int k = 0; k < length / 2; k++)
                    {
                        int even = start + k, odd = start + k + length / 2;
                        double oddReal = real[odd] * turnReal - imaginary[odd] * turnImaginary;
                        double oddImaginary = real[odd] * turnImaginary + imaginary[odd] * turnReal;
                        real[odd] = real[even] - oddReal;
                        imaginary[odd] = imaginary[even] - oddImaginary;
                        real[even] += oddReal;
                        imaginary[even] += oddImaginary;
                        double nextReal = turnReal * stepReal - turnImaginary * stepImaginary;
                        turnImaginary = turnReal * stepImaginary + turnImaginary * stepReal;
                        turnReal = nextReal;
                    }
                }
            }
        }
    }
}
