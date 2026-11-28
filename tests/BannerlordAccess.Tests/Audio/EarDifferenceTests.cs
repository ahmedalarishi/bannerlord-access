using System;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The two differences between the ears, read back from sound that was made with known
    /// ones: a cue laid into both channels, one of them weaker and later by a set amount.
    /// </summary>
    public class EarDifferenceTests
    {
        private const int Rate = CueSynth.SampleRate;

        /// <summary>A ping in both ears: the left as it is, the right scaled and shifted.</summary>
        private static float[] Stereo(double rightGain, int rightLaterBySamples)
        {
            short[] cue = CueSynth.Cue(CueSounds.Ping);
            const int lead = 200;
            var stereo = new float[2 * (cue.Length + 2 * lead)];
            for (int i = 0; i < cue.Length; i++)
            {
                float sample = cue[i] / (float)short.MaxValue;
                stereo[2 * (lead + i)] = sample;
                stereo[2 * (lead + i + rightLaterBySamples) + 1] = (float)(sample * rightGain);
            }

            return stereo;
        }

        [Theory]
        [InlineData(1.0, 0.0)]
        [InlineData(0.5, -6.02)]
        [InlineData(2.0, 6.02)]
        [InlineData(0.25, -12.04)]
        public void The_level_difference_is_read_back(double rightGain, double expectedDb)
        {
            float[] stereo = Stereo(rightGain, 0);

            Assert.Equal(expectedDb, EarDifference.LevelDb(stereo, 0, stereo.Length / 2), 2);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10)]
        [InlineData(-10)]
        [InlineData(31)]
        [InlineData(-31)]
        public void The_time_difference_is_read_back(int rightLaterBySamples)
        {
            // The right ear later by ten samples: the left leads, so the right's lead is
            // minus ten samples, minus 208 millionths of a second.
            float[] stereo = Stereo(0.5, rightLaterBySamples);

            double lead = EarDifference.LeadMicroseconds(stereo, 0, stereo.Length / 2, Rate);

            Assert.InRange(lead, -rightLaterBySamples * 1e6 / Rate - 3, -rightLaterBySamples * 1e6 / Rate + 3);
        }

        [Fact]
        public void A_shift_between_two_samples_is_read_to_a_part_of_a_sample()
        {
            // A plain tone shifted by half a sample in the right ear.
            const double hertz = 700, shift = 0.5;
            var stereo = new float[2 * 4800];
            for (int i = 0; i < 4800; i++)
            {
                double fade = 0.5 * (1 - Math.Cos(2 * Math.PI * i / 4799.0));
                stereo[2 * i] = (float)(fade * Math.Sin(2 * Math.PI * hertz * i / Rate));
                stereo[2 * i + 1] = (float)(fade * Math.Sin(2 * Math.PI * hertz * (i - shift) / Rate));
            }

            double lead = EarDifference.LeadMicroseconds(stereo, 0, 4800, Rate);

            Assert.InRange(lead, -shift * 1e6 / Rate - 2, -shift * 1e6 / Rate + 2);
        }
    }
}
