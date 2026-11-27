using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// How loud a sound is, by the broadcast standard's measure (ITU-R BS.1770; round 102,
    /// step 1b of the sound engine). A plain level misjudges cues: a high tone sounds
    /// louder than a low one of the same level. The standard weights a sound the way an ear
    /// does before it measures, and the cue bank uses that to bring every cue to one
    /// loudness. Pure: no device, no game.
    ///
    /// Two numbers:
    ///  - <see cref="Lkfs(short[], int)"/>, the standard's own: the whole sound, ungated.
    ///    The standard gives the figure to check it against: a full-scale tone of 997 Hz
    ///    reads -3.01.
    ///  - <see cref="Momentary(short[], int)"/>, for cues: the loudest stretch of 400
    ///    milliseconds, the standard's "momentary" window, with silence around the sound.
    ///    A cue is shorter than that, so the number follows its energy: of two short cues
    ///    at the same level the longer counts as louder, as it does to an ear, and beyond
    ///    the window a longer sound is no louder.
    /// </summary>
    internal static class Loudness
    {
        /// <summary>The only rate the standard's filter numbers below are for.</summary>
        public const int SampleRate = 48000;

        private const int WindowSamples = SampleRate * 400 / 1000;

        // The filters ring on a little after a sound ends; this much silence is fed after it.
        private const int RingOutSamples = SampleRate / 10;

        // The standard's two filters at 48,000 samples a second (BS.1770-4, tables 1 and 2):
        // a shelf that lifts what lies above about 1.5 kHz (the head's effect), then a
        // high-pass that takes away the very low.
        private static readonly double[] ShelfB = { 1.53512485958697, -2.69169618940638, 1.19839281085285 };
        private static readonly double[] ShelfA = { -1.69065929318241, 0.73248077421585 };
        private static readonly double[] HighPassB = { 1.0, -2.0, 1.0 };
        private static readonly double[] HighPassA = { -1.99004745483398, 0.99007225036621 };

        /// <summary>The loudness of a whole sound, ungated, in LKFS. Silence reads negative infinity.</summary>
        public static double Lkfs(short[] samples, int sampleRate) => Lkfs(ToFullScale(samples), sampleRate);

        /// <summary>As <see cref="Lkfs(short[], int)"/>, for samples on a scale where one is full scale.</summary>
        public static double Lkfs(double[] samples, int sampleRate)
        {
            CheckRate(sampleRate);
            if (samples.Length == 0)
            {
                return double.NegativeInfinity;
            }

            double[] weighted = Weight(samples, ringOut: 0);
            double sum = 0;
            foreach (double value in weighted)
            {
                sum += value * value;
            }

            return FromMeanSquare(sum / samples.Length);
        }

        /// <summary>The loudness of a cue: its loudest 400 milliseconds, in LKFS. Silence reads negative infinity.</summary>
        public static double Momentary(short[] samples, int sampleRate) => Momentary(ToFullScale(samples), sampleRate);

        /// <summary>As <see cref="Momentary(short[], int)"/>, for samples on a scale where one is full scale.</summary>
        public static double Momentary(double[] samples, int sampleRate)
        {
            CheckRate(sampleRate);
            double[] weighted = Weight(samples, RingOutSamples);

            double window = 0, loudest = 0;
            for (int i = 0; i < weighted.Length; i++)
            {
                window += weighted[i] * weighted[i];
                if (i >= WindowSamples)
                {
                    window -= weighted[i - WindowSamples] * weighted[i - WindowSamples];
                }

                loudest = Math.Max(loudest, window);
            }

            return FromMeanSquare(loudest / WindowSamples);
        }

        /// <summary>The factor that brings a sound of one loudness to another.</summary>
        public static double GainToReach(double currentLkfs, double targetLkfs)
        {
            return Math.Pow(10, (targetLkfs - currentLkfs) / 20.0);
        }

        private static double FromMeanSquare(double meanSquare)
        {
            return meanSquare > 0 ? -0.691 + 10 * Math.Log10(meanSquare) : double.NegativeInfinity;
        }

        private static void CheckRate(int sampleRate)
        {
            if (sampleRate != SampleRate)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRate), "The loudness measure's filters are the standard's numbers for 48,000 samples a second.");
            }
        }

        private static double[] ToFullScale(short[] samples)
        {
            var scaled = new double[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                scaled[i] = samples[i] / (double)short.MaxValue;
            }

            return scaled;
        }

        /// <summary>The sound as the standard's two filters leave it, followed by their ringing out.</summary>
        private static double[] Weight(double[] samples, int ringOut)
        {
            var weighted = new double[samples.Length + ringOut];
            double x1 = 0, x2 = 0, s1 = 0, s2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < weighted.Length; i++)
            {
                double x = i < samples.Length ? samples[i] : 0;
                double shelf = ShelfB[0] * x + ShelfB[1] * x1 + ShelfB[2] * x2 - ShelfA[0] * s1 - ShelfA[1] * s2;
                double y = HighPassB[0] * shelf + HighPassB[1] * s1 + HighPassB[2] * s2 - HighPassA[0] * y1 - HighPassA[1] * y2;
                x2 = x1;
                x1 = x;
                s2 = s1;
                s1 = shelf;
                y2 = y1;
                y1 = y;
                weighted[i] = y;
            }

            return weighted;
        }
    }
}
