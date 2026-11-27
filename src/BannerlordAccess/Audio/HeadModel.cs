using System;

namespace BannerlordAccess.Audio
{
    /// <summary>What one ear gets from one direction, by the head model.</summary>
    internal readonly struct EarResponse
    {
        public EarResponse(double gain, double delaySeconds, double shadowDb)
        {
            Gain = gain;
            DelaySeconds = delaySeconds;
            ShadowDb = shadowDb;
        }

        /// <summary>How strong the sound is at this ear.</summary>
        public double Gain { get; }

        /// <summary>How much later the sound reaches this ear than the other.</summary>
        public double DelaySeconds { get; }

        /// <summary>How much of its high tones the head takes away on the way to this ear, in decibels.</summary>
        public double ShadowDb { get; }
    }

    /// <summary>
    /// A head model of the mod's own (round 102; the plan's third rendering). Pure: numbers
    /// in, numbers out. <see cref="EarDataFile"/> turns it into ear data the sound library
    /// renders with.
    ///
    /// The model is the one the players of darkvision-wotr tuned by ear on headphones, read
    /// in that mod's source and built anew here. It is deliberately not a measured head:
    ///  - a level difference between the ears, capped (a sound hard to one side is not
    ///    silent in the other ear: that reads as "inside one ear", not as "out there");
    ///  - a time difference, by the round-head formula;
    ///  - a shadow on the far ear: it loses some of its high tones;
    ///  - a side fraction made a little steeper near the middle, so that lining up on a
    ///    sound by ear has a sharp centre.
    ///
    /// It says nothing about ahead against behind or about height: the cues carry those
    /// by their own shape (<see cref="CueCoding"/>).
    /// </summary>
    internal sealed class HeadModel
    {
        /// <summary>Hard to one side, the far ear is this much quieter than the near one.</summary>
        public double MaxIldDb { get; set; } = 12;

        /// <summary>Hard to one side, the far ear hears this much later.</summary>
        public double MaxItdMilliseconds { get; set; } = 0.66;

        /// <summary>The far ear's shadow sets in around this frequency.</summary>
        public double ShadowCornerHz { get; set; } = 1500;

        /// <summary>Hard to one side, the far ear has lost this much of its high tones.</summary>
        public double ShadowMaxDb { get; set; } = 8;

        /// <summary>Below one: a small step to the side counts for more than its angle alone.</summary>
        public double PanExponent { get; set; } = 0.82;

        /// <summary>
        /// How far to the side a direction lies for the ears: -1 hard left, 0 in the middle
        /// (ahead, behind, above, below), +1 hard right. The azimuth runs clockwise from
        /// straight ahead, in degrees; the elevation upward from level.
        /// </summary>
        public double Side(double azimuthDegrees, double elevationDegrees)
        {
            double plain = Math.Sin(azimuthDegrees * Math.PI / 180.0) * Math.Cos(elevationDegrees * Math.PI / 180.0);
            return Math.Sign(plain) * Math.Pow(Math.Abs(plain), PanExponent);
        }

        /// <summary>What the left ear gets from a direction. The right ear gets the same from the mirrored direction.</summary>
        public EarResponse LeftEar(double azimuthDegrees, double elevationDegrees)
        {
            double side = Side(azimuthDegrees, elevationDegrees);
            double amount = Math.Min(1.0, Math.Abs(side));

            // The two ears together carry the same power wherever the sound is.
            double farOverNear = Math.Pow(10, -MaxIldDb * amount / 20.0);
            double near = 1.0 / Math.Sqrt(1.0 + farOverNear * farOverNear);
            if (side <= 0)
            {
                // The sound is on the left ear's own side, or in the middle.
                return new EarResponse(near, 0, 0);
            }

            // The round-head formula: the path around the head grows with the angle and its sine.
            double delay = MaxItdMilliseconds / 1000.0 * (Math.Asin(amount) + amount) / (Math.PI / 2 + 1);
            return new EarResponse(near * farOverNear, delay, ShadowMaxDb * amount);
        }
    }
}
