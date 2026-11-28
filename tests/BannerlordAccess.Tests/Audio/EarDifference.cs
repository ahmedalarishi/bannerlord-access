using System;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// What tells an ear left from right, read off a stretch of rendered sound (round 103):
    /// how much louder the sound is in one ear, and how much earlier it reaches it. These
    /// are the two differences a listener places a sound by; the auditions' measurements
    /// list them for each direction and each rendering, so that two renderings can be
    /// compared by numbers before a listener is asked.
    ///
    /// For orientation, from the literature on hearing: near the middle a listener notices
    /// about one decibel of level difference and about 10 to 20 millionths of a second;
    /// toward the sides the same listener needs several times that.
    /// </summary>
    internal static class EarDifference
    {
        /// <summary>How much louder the right ear's sound is than the left's over a stretch, in decibels. Negative: the left is louder.</summary>
        public static double LevelDb(float[] stereo, int fromFrame, int toFrame)
        {
            double left = 0, right = 0;
            for (int frame = fromFrame; frame < toFrame; frame++)
            {
                left += stereo[2 * frame] * (double)stereo[2 * frame];
                right += stereo[2 * frame + 1] * (double)stereo[2 * frame + 1];
            }

            return 10 * Math.Log10(right / left);
        }

        /// <summary>
        /// How much earlier the sound reaches the right ear than the left over a stretch,
        /// in millionths of a second. Negative: the left ear is first. It is the shift at
        /// which the two ears' sounds agree best, looked for within one thousandth of a
        /// second either way (a head is never wider than that), and read between two
        /// samples by the curve through the best three.
        /// </summary>
        public static double LeadMicroseconds(float[] stereo, int fromFrame, int toFrame, int sampleRate)
        {
            int reach = sampleRate / 1000;
            double best = double.MinValue;
            int bestLag = 0;
            var agreement = new double[2 * reach + 1];
            for (int lag = -reach; lag <= reach; lag++)
            {
                // A positive lag: the left ear's sound is the right ear's, that many frames later.
                double sum = 0;
                for (int frame = fromFrame + reach; frame < toFrame - reach; frame++)
                {
                    sum += stereo[2 * (frame + lag)] * (double)stereo[2 * frame + 1];
                }

                agreement[lag + reach] = sum;
                if (sum > best)
                {
                    best = sum;
                    bestLag = lag;
                }
            }

            double between = 0;
            if (bestLag > -reach && bestLag < reach)
            {
                double before = agreement[bestLag + reach - 1], after = agreement[bestLag + reach + 1];
                double curve = before - 2 * best + after;
                if (curve < 0)
                {
                    between = 0.5 * (before - after) / curve;
                }
            }

            return (bestLag + between) * 1e6 / sampleRate;
        }
    }
}
