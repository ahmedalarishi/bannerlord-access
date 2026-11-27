using System;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The mod's own head model (round 102), and the ear-data file made from it. The model
    /// is the one the players of darkvision-wotr tuned by ear: a level difference between
    /// the ears that is capped, a time difference, and a shadow on the far ear. The file is
    /// the sound library's own format for ear data, so the library renders with it.
    /// </summary>
    public class HeadModelTests
    {
        private static readonly HeadModel Model = new HeadModel();

        private static double Decibels(double ratio) => 20 * Math.Log10(ratio);

        // ---- the model ---------------------------------------------------------------------

        [Theory]
        [InlineData(0, 0, 0.0)]       // ahead
        [InlineData(90, 0, 1.0)]      // right
        [InlineData(270, 0, -1.0)]    // left
        [InlineData(180, 0, 0.0)]     // behind
        [InlineData(0, 90, 0.0)]      // above
        [InlineData(30, 0, 0.5664)]   // a little right counts for more than its sine: 0.5 to the power 0.82
        [InlineData(90, 60, 0.5664)]  // to the right and high up is less to the side
        public void How_far_to_the_side_a_direction_lies(double azimuth, double elevation, double side)
        {
            Assert.Equal(side, Model.Side(azimuth, elevation), 3);
        }

        [Fact]
        public void Straight_ahead_both_ears_get_the_same_at_once()
        {
            EarResponse left = Model.LeftEar(0, 0), right = Model.LeftEar(360 - 0, 0);

            Assert.Equal(Math.Sqrt(0.5), left.Gain, 4);
            Assert.Equal(left.Gain, right.Gain, 6);
            Assert.Equal(0, left.DelaySeconds, 9);
            Assert.Equal(0, left.ShadowDb, 9);
        }

        [Fact]
        public void A_sound_at_the_right_reaches_the_left_ear_weaker_later_and_duller()
        {
            EarResponse far = Model.LeftEar(90, 0);   // the left ear, sound at the right
            EarResponse near = Model.LeftEar(270, 0); // the left ear, sound at the left

            Assert.Equal(-Model.MaxIldDb, Decibels(far.Gain / near.Gain), 3);
            Assert.Equal(1.0, far.Gain * far.Gain + near.Gain * near.Gain, 6); // the two ears together carry the same power everywhere
            Assert.Equal(Model.MaxItdMilliseconds / 1000.0, far.DelaySeconds, 9);
            Assert.Equal(Model.ShadowMaxDb, far.ShadowDb, 6);
            Assert.Equal(0, near.DelaySeconds, 9);
            Assert.Equal(0, near.ShadowDb, 9);
        }

        [Fact]
        public void The_time_difference_follows_the_round_head_formula()
        {
            // Thirty degrees to the right: the side fraction is 0.5664 after the expansion,
            // its angle 0.6021 radians, and the delay (angle + fraction) / (pi/2 + 1) of the largest.
            double expected = Model.MaxItdMilliseconds / 1000.0 * (0.6021 + 0.5664) / (Math.PI / 2 + 1);

            Assert.Equal(expected, Model.LeftEar(30, 0).DelaySeconds, 6);
        }

        [Fact]
        public void The_model_is_the_same_on_both_sides()
        {
            foreach (double azimuth in new[] { 10.0, 45, 90, 135, 170 })
            {
                EarResponse leftEarSoundRight = Model.LeftEar(azimuth, 20), leftEarSoundLeft = Model.LeftEar(360 - azimuth, 20);
                Assert.True(leftEarSoundRight.Gain < leftEarSoundLeft.Gain);
                Assert.True(leftEarSoundRight.DelaySeconds > leftEarSoundLeft.DelaySeconds);
            }
        }

        // ---- the file ------------------------------------------------------------------------

        private static readonly byte[] File = EarDataFile.Compose(Model);

        private static int HeaderLength => 8 + 4 + 1 + 1 + 1 + 2 + 1 + EarDataFile.Elevations;

        private static int Filters()
        {
            int count = 0;
            for (int elevation = 0; elevation < EarDataFile.Elevations; elevation++)
            {
                count += File[18 + elevation];
            }

            return count;
        }

        /// <summary>The filter for one direction: its taps on a scale where one is full scale, and its delay in samples.</summary>
        private static (double[] Taps, double Delay) Filter(int elevationIndex, int azimuthIndex)
        {
            int before = 0;
            for (int elevation = 0; elevation < elevationIndex; elevation++)
            {
                before += File[18 + elevation];
            }

            int index = before + azimuthIndex;
            var taps = new double[EarDataFile.FilterLength];
            int at = HeaderLength + index * EarDataFile.FilterLength * 3;
            for (int i = 0; i < taps.Length; i++)
            {
                int value = File[at + 3 * i] | File[at + 3 * i + 1] << 8 | (sbyte)File[at + 3 * i + 2] << 16;
                taps[i] = value / 8388608.0;
            }

            int delays = HeaderLength + Filters() * EarDataFile.FilterLength * 3;
            return (taps, File[delays + index] / 4.0);
        }

        private static double Sum(double[] taps, bool alternating)
        {
            double sum = 0;
            for (int i = 0; i < taps.Length; i++)
            {
                sum += alternating && i % 2 == 1 ? -taps[i] : taps[i];
            }

            return Math.Abs(sum);
        }

        [Fact]
        public void The_file_starts_as_the_library_describes_its_ear_data()
        {
            Assert.Equal("MinPHR03", System.Text.Encoding.ASCII.GetString(File, 0, 8));
            Assert.Equal(48000, BitConverter.ToInt32(File, 8));
            Assert.Equal(0, File[12]);                                  // one ear's data; the other is its mirror
            Assert.Equal(EarDataFile.FilterLength, File[13]);
            Assert.Equal(0, EarDataFile.FilterLength % 8);
            Assert.Equal(1, File[14]);                                  // one distance
            Assert.InRange(BitConverter.ToUInt16(File, 15), 50, 2500);  // in millimeters
            Assert.Equal(EarDataFile.Elevations, File[17]);
            Assert.InRange(EarDataFile.Elevations, 5, 128);
        }

        [Fact]
        public void The_grid_has_one_filter_at_each_pole_and_the_most_around_the_horizon()
        {
            int horizon = EarDataFile.Elevations / 2;

            Assert.Equal(1, File[18]);
            Assert.Equal(1, File[18 + EarDataFile.Elevations - 1]);
            Assert.Equal(EarDataFile.AzimuthsAtTheHorizon, File[18 + horizon]);
            for (int elevation = 0; elevation < EarDataFile.Elevations; elevation++)
            {
                Assert.InRange(File[18 + elevation], 1, 128);
            }
        }

        [Fact]
        public void The_file_is_exactly_as_long_as_its_header_says()
        {
            Assert.Equal(HeaderLength + Filters() * EarDataFile.FilterLength * 3 + Filters(), File.Length);
        }

        [Fact]
        public void Ahead_the_filter_is_one_tap_and_no_delay()
        {
            (double[] taps, double delay) = Filter(EarDataFile.Elevations / 2, 0);

            Assert.Equal(Math.Sqrt(0.5) * EarDataFile.Level, taps[0], 4);
            Assert.Equal(0, delay);
            for (int i = 1; i < taps.Length; i++)
            {
                Assert.Equal(0, taps[i], 6);
            }
        }

        [Fact]
        public void At_the_right_the_left_ears_filter_is_weaker_later_and_duller()
        {
            int horizon = EarDataFile.Elevations / 2, quarter = EarDataFile.AzimuthsAtTheHorizon / 4;
            (double[] far, double farDelay) = Filter(horizon, quarter);          // azimuths run clockwise from the front
            (double[] near, double nearDelay) = Filter(horizon, 3 * quarter);

            // Low tones: the capped level difference. High tones: the shadow on top of it.
            Assert.InRange(Decibels(Sum(far, alternating: false) / Sum(near, alternating: false)), -Model.MaxIldDb - 0.3, -Model.MaxIldDb + 0.3);
            Assert.InRange(Decibels(Sum(far, alternating: true) / Sum(near, alternating: true)), -Model.MaxIldDb - Model.ShadowMaxDb - 0.3, -Model.MaxIldDb - Model.ShadowMaxDb + 0.3);

            Assert.Equal(0, nearDelay);
            Assert.Equal(Model.MaxItdMilliseconds / 1000.0 * 48000, farDelay, 0);
        }

        [Fact]
        public void Every_delay_fits_the_files_range()
        {
            int delays = HeaderLength + Filters() * EarDataFile.FilterLength * 3;
            for (int i = delays; i < File.Length; i++)
            {
                Assert.InRange(File[i] / 4.0, 0, 63);
            }
        }

        [Fact]
        public void The_same_model_gives_the_same_file()
        {
            Assert.Equal(File, EarDataFile.Compose(new HeadModel()));
        }
    }
}
