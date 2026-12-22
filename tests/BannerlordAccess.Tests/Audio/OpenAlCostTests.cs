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

        [Theory]
        [InlineData(16)]
        [InlineData(64)]
        [InlineData(128)]
        [InlineData(256)]
        public void What_many_sounding_voices_cost(int voices)
        {
            foreach (RenderLayout layout in new[] { RenderLayout.Binaural, RenderLayout.BinauralHeadModel, RenderLayout.Stereo })
            {
                double share = ShareOfACore(layout, voices);
                _output.WriteLine($"{voices} voices, {layout}: {share:P1} of one processor core ({share * 10:F2} ms for each 10 ms of sound)");

                // Measured in round 102 on the development machine: a sounding voice takes
                // about 0.4 percent of a core with the library's ear data, about 0.25 with
                // the mod's own (its filters are half as long), and next to nothing in
                // plain stereo. The bound is two and a half times the largest figure, so a
                // busy machine does not fail the suite and a real change of cost does.
                Assert.True(share < voices * 0.01, $"{voices} voices in {layout} take {share:P0} of a core");
            }
        }

        /// <summary>How much of one processor core the library needs to keep so many voices sounding, as a share of real time.</summary>
        private static double ShareOfACore(RenderLayout layout, int voices)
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
                const int block = Rate / 100, blocks = 150;
                device.Render(block * 20);
                double best = double.MaxValue;
                for (int i = 0; i < blocks; i++)
                {
                    var clock = Stopwatch.StartNew();
                    device.Render(block);
                    clock.Stop();
                    best = Math.Min(best, clock.Elapsed.TotalSeconds);
                }

                return best / (block / (double)Rate);
            }
        }
    }
}
