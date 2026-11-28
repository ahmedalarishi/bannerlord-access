using System;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// How sharp a sound is to an ear, as a number (round 103). A listener asked for the
    /// cue sounds to be a little less sharp; this is what turns that into a measured
    /// change, and what keeps a later change from making them sharper again unnoticed.
    ///
    /// Sharpness is the psychoacoustic name for it, and its unit is the acum: a narrow
    /// noise around 1 kHz is 1 acum by definition. The measure asks where a sound's
    /// loudness lies along the ear's own frequency scale (the critical bands, in Bark),
    /// and counts what lies high up for more: the weighting of the German standard
    /// DIN 45692.
    ///
    /// What this is and is not. It is that weighting over a loudness taken band by band.
    /// It leaves out two things the full loudness model has: how a sound spreads into the
    /// neighbouring bands, and the ear's own frequency response. So a plain 1 kHz tone
    /// reads 0.94 here and not 1, and the numbers are for comparing sounds of one kind
    /// with each other (a cue before and after a change, one cue against another), not
    /// for quoting as standard values. What is too weak to be heard beside the rest of a
    /// sound, sixty decibels under its strongest band, does not count.
    /// </summary>
    internal static class Sharpness
    {
        private const double Step = 0.1;              // Bark, between two points of the scale
        private const double HalfBand = 0.5;          // a critical band is one Bark wide
        private const double Compression = 0.23;      // loudness grows with the 0.23rd power of energy
        private const double AudibleRangeDb = 60;
        private const double LowestHertz = 20;

        /// <summary>Where a frequency lies on the ear's scale of critical bands (Zwicker and Terhardt's formula).</summary>
        public static double Bark(double hertz)
        {
            double part = hertz / 7500.0;
            return 13 * Math.Atan(0.00076 * hertz) + 3.5 * Math.Atan(part * part);
        }

        public static double Acum(short[] samples, int sampleRate)
        {
            var asNumbers = new double[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                asNumbers[i] = samples[i] / (double)short.MaxValue;
            }

            return Acum(asNumbers, sampleRate);
        }

        /// <summary>The sharpness of a whole sound, in acum. A sound with nothing in it has none.</summary>
        public static double Acum(double[] samples, int sampleRate)
        {
            double[] power = Spectrum.Power(samples);
            double binHertz = sampleRate / (2.0 * power.Length);

            // The energy of each critical band: everything within half a Bark of its middle.
            // The bins come in rising frequency, so both edges of the band only move up.
            int first = Math.Max(1, (int)Math.Ceiling(LowestHertz / binHertz));
            double top = Bark((power.Length - 1) * binHertz);
            int points = (int)Math.Floor((top - HalfBand) / Step) - (int)Math.Ceiling(HalfBand / Step) + 1;
            if (points <= 0)
            {
                return 0;
            }

            var middles = new double[points];
            var energies = new double[points];
            int low = first, high = first;
            double inBand = 0, strongest = 0;
            for (int point = 0; point < points; point++)
            {
                double middle = HalfBand + point * Step;
                while (high < power.Length && Bark(high * binHertz) <= middle + HalfBand)
                {
                    inBand += power[high++];
                }

                while (low < high && Bark(low * binHertz) < middle - HalfBand)
                {
                    inBand -= power[low++];
                }

                middles[point] = middle;
                energies[point] = Math.Max(0, inBand);
                strongest = Math.Max(strongest, energies[point]);
            }

            if (strongest <= 0)
            {
                return 0;
            }

            double unheard = Math.Pow(strongest * Math.Pow(10, -AudibleRangeDb / 10.0), Compression);
            double loudness = 0, weighted = 0;
            for (int point = 0; point < points; point++)
            {
                double specific = Math.Max(0, Math.Pow(energies[point], Compression) - unheard);
                loudness += specific;
                weighted += specific * Weight(middles[point]) * middles[point];
            }

            return loudness > 0 ? 0.11 * weighted / loudness : 0;
        }

        /// <summary>The standard's weighting: one up to 15.8 Bark (about 3 kHz), rising steeply above.</summary>
        private static double Weight(double bark)
        {
            return bark <= 15.8 ? 1 : 0.15 * Math.Exp(0.42 * (bark - 15.8)) + 0.85;
        }
    }
}
