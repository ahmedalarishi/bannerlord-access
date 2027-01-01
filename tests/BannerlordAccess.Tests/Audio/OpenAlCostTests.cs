using System;
using System.Diagnostics;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using Xunit.Abstractions;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// What many sounding voices cost, through the real library (round 102, step 1b): the
    /// number of sounds that may play at once comes from that cost. It is timed by the clock,
    /// so it runs alone, after the other tests (round 116).
    /// </summary>
    [Collection(TimedAloneCollection.Name)]
    public class OpenAlCostTests
    {
        private const int Rate = SoundScene.Rate;

        private readonly ITestOutputHelper _output;

        public OpenAlCostTests(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <summary>
        /// As many voices as the device opens with, and a quarter of them: there the bound is the
        /// nearer one, as what the rendering costs without a voice is shared by fewer.
        /// </summary>
        [Theory]
        [InlineData(OpenAlDevice.DefaultVoices / 4)]
        [InlineData(OpenAlDevice.DefaultVoices)]
        public void What_many_sounding_voices_cost(int voices)
        {
            double bound = voices * 0.01;
            foreach (RenderLayout layout in new[] { RenderLayout.Binaural, RenderLayout.BinauralHeadModel, RenderLayout.Stereo })
            {
                double share = ShareOfACore(layout, voices, bound);
                _output.WriteLine($"{voices} voices, {layout}: {share:P1} of one processor core ({share * 10:F2} ms for each 10 ms of sound)");

                // Measured in round 178 on the development machine, the best block of many with
                // the fewer voices: a voice takes 0.29 percent of a core with the library's ear
                // data, 0.19 with the mod's own (its filters are half as long), and next to
                // nothing in plain stereo. With the bound at about three and a half times the
                // largest figure, a busy machine does not fail the suite, and a voice that costs
                // four times as much does.
                Assert.True(share < bound, $"{voices} voices in {layout} take {share:P0} of a core");
            }
        }

        /// <summary>
        /// The best block is held to the bound, and a later block can only make the best one
        /// better. So the timing ends where one is within the bound, after ten at the least for a
        /// number worth writing out. Where none is, all are timed.
        /// </summary>
        [Theory]
        [InlineData(3, 10)]
        [InlineData(100, 100)]
        [InlineData(150, 150)]
        [InlineData(151, 150)]
        public void The_timing_ends_at_a_block_within_the_bound_and_after_ten_at_the_least(int firstWithin, int timed)
        {
            int blocks = 0;

            double best = Best(() => ++blocks == firstWithin ? 0.4 : 0.6, 0.5);

            Assert.Equal((timed, firstWithin <= 150 ? 0.4 : 0.6), (blocks, best));
        }

        /// <summary>The best of up to 150 blocks, each timed by itself: fewer where one of them is within the bound.</summary>
        private static double Best(Func<double> timeOfABlock, double bound)
        {
            double best = double.MaxValue;
            for (int i = 0; i < 150 && (i < 10 || best >= bound); i++)
            {
                best = Math.Min(best, timeOfABlock());
            }

            return best;
        }

        /// <summary>
        /// How much of one processor core the library needs to keep so many voices sounding, as
        /// a share of real time. Where that is within the bound the timing goes no further, so
        /// the library may need a little less still.
        /// </summary>
        private static double ShareOfACore(RenderLayout layout, int voices, double bound)
        {
            using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(new FakeLogSink()), layout, maxVoices: voices))
            {
                Assert.NotNull(device.Open(out _));
                int tone = device.CreateBuffer(OpenAlMotionTests.SteadyTone(), Rate);
                for (int i = 0; i < voices; i++)
                {
                    double angle = 2 * Math.PI * i / voices;
                    var place = new SoundPlacement((float)Math.Sin(angle), (float)Math.Sin(3 * angle) * 0.5f, (float)Math.Cos(angle), 1f / voices);
                    Assert.NotEqual(0, device.Play(tone, place, loop: true));
                }

                // Blocks of ten milliseconds, as a sound card asks for them. Every block mixes the
                // same voices, so one differs from another only by what else the machine was doing:
                // each is timed by itself, and the best counts (round 158). Half a second timed as
                // a whole always held some of that on a busy machine, and failed there.
                const int block = Rate / 100;
                const double length = block / (double)Rate;
                device.Render(block * 5); // the first blocks, in which the voices start, are not timed
                return Best(
                    () =>
                    {
                        var clock = Stopwatch.StartNew();
                        device.Render(block);
                        clock.Stop();
                        return clock.Elapsed.TotalSeconds / length;
                    },
                    bound);
            }
        }
    }
}
