using System;
using System.IO;
using System.Text;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The mod's head model as an ear-data file for the sound library (round 102; the
    /// plan's third rendering). Pure: a model in, the file's bytes out.
    ///
    /// The format is the library's own, described in its documents (docs/hrtf.txt of
    /// OpenAL Soft 1.25.2, "MinPHR03"): a grid of directions, and for each a short filter
    /// and a delay for one ear. The library does the rest: it picks the filters around a
    /// sound's direction, blends them, and plays the sound through them for each ear.
    ///
    /// What goes into each direction's filter here: the ear's strength as one number, and
    /// for the far ear the shadow, a gentle shelf that takes high tones away. The time
    /// difference is the file's own delay field. Such a filter is what the format asks
    /// for, "minimum phase": it has no delay of its own hidden in it.
    /// </summary>
    internal static class EarDataFile
    {
        /// <summary>The file's name. The library lists ear data by its file name without the ending.</summary>
        public const string FileName = Name + ".mhr";

        /// <summary>The name the library lists this ear data under.</summary>
        public const string Name = "BannerlordAccess-HeadModel";

        /// <summary>The folder for it, inside the folder the mod may write into.</summary>
        public const string FolderName = "EarData";

        /// <summary>Taps of each filter. The format takes 8 to 128 in steps of 8; the library's own data has 64.</summary>
        public const int FilterLength = 32;

        /// <summary>From straight down to straight up in steps of ten degrees.</summary>
        public const int Elevations = 19;

        /// <summary>Every five degrees around at the horizon, fewer toward the poles.</summary>
        public const int AzimuthsAtTheHorizon = 72;

        /// <summary>
        /// One strength for the whole data set, so that the mod's rendering is as loud as
        /// the library's own and a listener compares the renderings, not their loudness.
        /// Measured in round 102: at full strength the head model came out 1.8 dB louder
        /// than the library's ear data, on average over both cues and four directions
        /// (ahead, to the right, behind, ahead and to the right).
        /// </summary>
        public const double Level = 0.81;

        private const int SampleRate = 48000;
        private const ushort DistanceMillimeters = 1000;

        public static byte[] Compose(HeadModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.ASCII))
            {
                writer.Write(Encoding.ASCII.GetBytes("MinPHR03"));
                writer.Write(SampleRate);
                writer.Write((byte)0);                // one ear's data: the left; the right is its mirror
                writer.Write((byte)FilterLength);
                writer.Write((byte)1);                // one distance
                writer.Write(DistanceMillimeters);
                writer.Write((byte)Elevations);
                for (int elevation = 0; elevation < Elevations; elevation++)
                {
                    writer.Write((byte)AzimuthsAt(elevation));
                }

                // The filters, from straight down upward, each elevation clockwise from the front.
                var delays = new MemoryStream();
                var taps = new double[FilterLength];
                for (int elevation = 0; elevation < Elevations; elevation++)
                {
                    double elevationDegrees = -90.0 + 180.0 * elevation / (Elevations - 1);
                    int azimuths = AzimuthsAt(elevation);
                    for (int azimuth = 0; azimuth < azimuths; azimuth++)
                    {
                        EarResponse ear = model.LeftEar(360.0 * azimuth / azimuths, elevationDegrees);
                        Filter(taps, ear.Gain * Level, ear.ShadowDb, model.ShadowCornerHz);
                        foreach (double tap in taps)
                        {
                            int value = (int)Math.Round(Math.Max(-1.0, Math.Min(tap, 8388607.0 / 8388608.0)) * 8388608.0);
                            writer.Write((byte)(value & 0xFF));
                            writer.Write((byte)((value >> 8) & 0xFF));
                            writer.Write((byte)((value >> 16) & 0xFF));
                        }

                        // A delay in quarter samples, 0 to 63 samples.
                        delays.WriteByte((byte)Math.Min(252, Math.Round(ear.DelaySeconds * SampleRate * 4)));
                    }
                }

                writer.Write(delays.ToArray());
                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>How many directions around an elevation has: the horizon the most, each pole one.</summary>
        private static int AzimuthsAt(int elevation)
        {
            double elevationRadians = (-90.0 + 180.0 * elevation / (Elevations - 1)) * Math.PI / 180.0;
            return Math.Max(1, (int)Math.Round(AzimuthsAtTheHorizon * Math.Cos(elevationRadians)));
        }

        /// <summary>
        /// One ear's filter: its strength, and a shelf that lowers what lies above the
        /// corner by so many decibels. Without a shadow it is a single tap.
        /// </summary>
        private static void Filter(double[] taps, double gain, double shadowDb, double cornerHz)
        {
            Array.Clear(taps, 0, taps.Length);
            if (!(shadowDb > 0))
            {
                taps[0] = gain;
                return;
            }

            // A shelf of the first order: one at low tones, the cut at high tones, half the
            // cut (in decibels) at the corner. Its pole and its zero both lie inside the
            // unit circle, which is what makes it minimum phase.
            double root = Math.Pow(10, -shadowDb / 40.0);
            double k = Math.Tan(Math.PI * cornerHz / SampleRate);
            double b0 = (k + root) / (k + 1 / root);
            double b1 = (k - root) / (k + 1 / root);
            double a1 = (k - 1 / root) / (k + 1 / root);

            taps[0] = b0;
            taps[1] = b1 - a1 * b0;
            for (int i = 2; i < taps.Length; i++)
            {
                taps[i] = -a1 * taps[i - 1];
            }

            // The shelf rings on beyond the filter's length. Cut off, it would be a little
            // too quiet at low tones: the taps are scaled so that low tones pass at one.
            double sum = 0;
            foreach (double tap in taps)
            {
                sum += tap;
            }

            for (int i = 0; i < taps.Length; i++)
            {
                taps[i] *= gain / sum;
            }
        }
    }
}
