using System;
using System.Linq;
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
    /// A sound that moves, through the real library (round 102, step 1b): a full turn in
    /// one second must not click, whatever the rate the mod updates at, and what runs every
    /// tick must take no memory. What many voices cost is timed apart, in OpenAlCostTests.
    ///
    /// The click measure: a steady tone has all its energy at its pitch. A smooth change
    /// of place keeps it there; a click, being short, puts energy far away from it. So the
    /// share of the energy far above the tone tells the two apart, and a hard switch,
    /// made here on purpose, shows the measure can fail.
    /// </summary>
    public class OpenAlMotionTests
    {
        private const double ToneHz = 500;
        private const double FarAboveHz = 3 * ToneHz;
        private const int Rate = SoundScene.Rate;

        private readonly ITestOutputHelper _output;

        public OpenAlMotionTests(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <summary>A tenth of a second of a pure tone that repeats without a seam: a whole number of its waves.</summary>
        internal static short[] SteadyTone()
        {
            var tone = new short[Rate / 10];
            for (int i = 0; i < tone.Length; i++)
            {
                tone[i] = (short)Math.Round(0.3 * short.MaxValue * Math.Sin(2 * Math.PI * ToneHz * i / Rate));
            }

            return tone;
        }

        private static RenderLayout Layout(bool binaural) => binaural ? RenderLayout.Binaural : RenderLayout.Stereo;

        /// <summary>A quarter second ahead, a full turn in one second in so many steps, a quarter second ahead.</summary>
        private static float[] FullTurn(bool binaural, int updatesPerSecond)
        {
            short[] tone = SteadyTone();
            var scene = new SoundScene(new CueCoding());
            scene.Do(run => run.Voices["tone"] = run.Device.Play(run.Buffer(tone), new SoundPlacement(0f, 0f, 1f), loop: true));
            for (int i = 1; i <= updatesPerSecond; i++)
            {
                double angle = 2 * Math.PI * i / updatesPerSecond;
                var place = new SoundPlacement((float)Math.Sin(angle), 0f, (float)Math.Cos(angle));
                scene.DoAt(0.25 + i / (double)updatesPerSecond, run => run.Device.Move(run.Voices["tone"], place));
            }

            scene.Wait(1.5);
            return scene.Render(Layout(binaural));
        }

        /// <summary>The tone held at one side for a second and a half, and, if asked, moved to another place in the middle.</summary>
        private static float[] Held(bool binaural, float right, float? thenRight = null)
        {
            short[] tone = SteadyTone();
            var scene = new SoundScene(new CueCoding());
            scene.Do(run => run.Voices["tone"] = run.Device.Play(run.Buffer(tone), new SoundPlacement(right, 0f, 0f), loop: true));
            if (thenRight.HasValue)
            {
                scene.DoAt(0.75, run => run.Device.Move(run.Voices["tone"], new SoundPlacement(thenRight.Value, 0f, 0f)));
            }

            scene.Wait(1.5);
            return scene.Render(Layout(binaural));
        }

        /// <summary>The energy far above the tone, against all of it, in decibels, over the second in the middle. The worse ear counts.</summary>
        private static double FarFromTheToneDb(float[] stereo)
        {
            double worst = double.NegativeInfinity;
            for (int channel = 0; channel < 2; channel++)
            {
                double[] power = Spectrum.Power(stereo, 2, channel, Rate / 4, Rate);
                worst = Math.Max(worst, 10 * Math.Log10(Spectrum.ShareAbove(power, FarAboveHz, Rate) + 1e-30));
            }

            return worst;
        }

        [Theory]
        [InlineData(true, 20)]
        [InlineData(true, 30)]
        [InlineData(true, 60)]
        [InlineData(false, 20)]
        [InlineData(false, 30)]
        [InlineData(false, 60)]
        public void A_full_turn_in_one_second_does_not_click(bool binaural, int updatesPerSecond)
        {
            double far = FarFromTheToneDb(FullTurn(binaural, updatesPerSecond));
            _output.WriteLine($"{Layout(binaural)}, {updatesPerSecond} updates a second: {far:F1} dB far from the tone");

            // Measured in round 102: between -61 and -70 dB. A hard switch gives about -40.
            Assert.True(far < -55, $"{far:F1} dB of the energy lies far from the tone");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_hard_switch_would_be_caught_and_the_library_never_makes_one(bool binaural)
        {
            // The switch made on purpose: the tone at the left, cut over to the tone at the
            // right from one sample to the next.
            float[] left = Held(binaural, -1f), right = Held(binaural, 1f);
            var hardSwitch = (float[])left.Clone();
            int at = Rate * 3 / 4 + 37;
            Array.Copy(right, at * 2, hardSwitch, at * 2, hardSwitch.Length - at * 2);

            // The same jump, asked of the library in one step.
            float[] moved = Held(binaural, -1f, thenRight: 1f);

            double cut = FarFromTheToneDb(hardSwitch), smoothed = FarFromTheToneDb(moved);
            _output.WriteLine($"{Layout(binaural)}: a hard switch {cut:F1} dB, the library's own jump {smoothed:F1} dB");

            Assert.True(cut > -45, $"the measure sees a hard switch: {cut:F1} dB");
            Assert.True(smoothed < cut - 12, $"the library smooths even a jump across the head: {smoothed:F1} dB against {cut:F1} dB");
        }

        [Fact]
        public void A_tone_that_does_not_move_has_nothing_far_from_its_pitch()
        {
            Assert.True(FarFromTheToneDb(Held(binaural: true, right: 0.5f)) < -85);
        }

        [Fact]
        public void Moving_a_voice_and_playing_on_a_free_one_take_no_memory()
        {
            var log = new FakeLogSink();
            using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(log), RenderLayout.Binaural))
            {
                Assert.NotNull(device.Open(out _));
                int tone = device.CreateBuffer(SteadyTone(), Rate);
                int tick = device.CreateBuffer(CueSynth.Tick(milliseconds: 20), Rate);
                int looping = device.Play(tone, new SoundPlacement(0f, 0f, 1f), loop: true);

                long moving = Allocations.During(() =>
                {
                    for (int i = 0; i < 1000; i++)
                    {
                        device.Move(looping, new SoundPlacement(i % 3 - 1f, 0f, 1f, 0.5f));
                    }
                });

                // Eight short sounds, then time for them to end, so that the measured
                // round plays on voices that exist and are free again.
                long playing = Allocations.During(() =>
                {
                    for (int i = 0; i < 8; i++)
                    {
                        Assert.NotEqual(0, device.Play(tick, new SoundPlacement(1f, 0f, 0f)));
                    }

                    device.Stop(looping);
                    device.Move(looping, new SoundPlacement(0f, 0f, 1f));
                });
                device.Render(Rate / 10);
                long playingAgain = Allocations.During(() =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        device.Play(tick, new SoundPlacement(1f, 0f, 0f));
                    }
                });

                // It failed once, and nothing told why (round 146). An error of the library takes memory for its line.
                string said = string.Join(" ", log.Entries.Select(entry => entry.Message));
                Assert.True(moving < 256, $"{moving} bytes for a thousand moves. The device's log: {said}");
                Assert.True(playingAgain < 256, $"{playingAgain} bytes for playing on free voices (the first round, which makes voices, took {playing}). The device's log: {said}");
            }
        }
    }
}
