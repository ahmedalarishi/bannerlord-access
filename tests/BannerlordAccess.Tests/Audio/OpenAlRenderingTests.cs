using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Sound rendered through the real library into memory, with no sound card, and then
    /// measured. These pin the mod's own conventions through the code that plays: "right"
    /// in the mod's terms reaches the right ear. They cannot prove the device path or what
    /// a person perceives; the sound check in the game and the quiz are for that.
    /// </summary>
    public class OpenAlRenderingTests
    {
        private const int Frames = 9600; // a fifth of a second at 48 kHz: longer than a tick

        private static OpenAlDevice Open(bool binaural, out AudioDeviceReport report)
        {
            OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(new FakeLogSink()), binaural);
            AudioDeviceReport? opened = device.Open(out string? failure);
            Assert.True(opened != null, "The library could not open a device that renders into memory: " + failure);
            report = opened!;
            return device;
        }

        private static (double Left, double Right) Energy(float[] interleavedStereo)
        {
            double left = 0, right = 0;
            for (int i = 0; i + 1 < interleavedStereo.Length; i += 2)
            {
                left += interleavedStereo[i] * (double)interleavedStereo[i];
                right += interleavedStereo[i + 1] * (double)interleavedStereo[i + 1];
            }

            return (left, right);
        }

        private static (double Left, double Right) RenderTickAt(bool binaural, float right, float up, float ahead)
        {
            using (OpenAlDevice device = Open(binaural, out _))
            {
                int tick = device.CreateBuffer(CueSynth.Tick(), CueSynth.SampleRate);
                device.Play(tick, new SoundPlacement(right, up, ahead));
                return Energy(device.Render(Frames));
            }
        }

        [Fact]
        public void The_library_says_which_version_it_is()
        {
            using (Open(binaural: false, out AudioDeviceReport report))
            {
                Assert.Contains("ALSOFT 1.25", report.LibraryVersion);
                Assert.Equal(48000, report.SampleRate);
            }
        }

        [Theory]
        [InlineData(false, "stereo")]
        [InlineData(true, "binaural")]
        public void It_renders_in_the_mode_that_was_asked_for(bool binaural, string expected)
        {
            using (Open(binaural, out AudioDeviceReport report))
            {
                Assert.Equal(expected, report.Rendering);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_tick_on_the_left_is_louder_in_the_left_ear(bool binaural)
        {
            (double left, double right) = RenderTickAt(binaural, right: -1f, up: 0f, ahead: 0f);

            Assert.True(left > 0, "something was rendered");
            Assert.True(left > 2 * right, $"left {left:G4}, right {right:G4}");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_tick_on_the_right_is_louder_in_the_right_ear(bool binaural)
        {
            (double left, double right) = RenderTickAt(binaural, right: 1f, up: 0f, ahead: 0f);

            Assert.True(right > 0, "something was rendered");
            Assert.True(right > 2 * left, $"left {left:G4}, right {right:G4}");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_tick_straight_ahead_reaches_both_ears_alike(bool binaural)
        {
            (double left, double right) = RenderTickAt(binaural, right: 0f, up: 0f, ahead: 1f);

            Assert.True(left > 0 && right > 0, "something was rendered");
            Assert.InRange(left / right, 0.8, 1.25);
        }

        [Fact]
        public void Nothing_playing_is_silence()
        {
            using (OpenAlDevice device = Open(binaural: true, out _))
            {
                (double left, double right) = Energy(device.Render(Frames));

                Assert.Equal(0d, left);
                Assert.Equal(0d, right);
            }
        }

        [Fact]
        public void A_tick_never_reaches_full_scale()
        {
            using (OpenAlDevice device = Open(binaural: true, out _))
            {
                int tick = device.CreateBuffer(CueSynth.Tick(), CueSynth.SampleRate);
                device.Play(tick, new SoundPlacement(1f, 0f, 0f));

                float loudest = 0f;
                foreach (float sample in device.Render(Frames))
                {
                    loudest = Math.Max(loudest, Math.Abs(sample));
                }

                Assert.InRange(loudest, 0.01f, 0.99f);
            }
        }

        [Fact]
        public void Closing_twice_is_harmless_and_a_closed_device_plays_nothing()
        {
            OpenAlDevice device = Open(binaural: false, out _);
            int tick = device.CreateBuffer(CueSynth.Tick(), CueSynth.SampleRate);

            device.Close();
            device.Close();
            Assert.Equal(0, device.Play(tick, new SoundPlacement(1f, 0f, 0f)));

            Assert.False(device.IsOpen);
        }

        [Fact]
        public void A_folder_without_the_library_fails_in_words_and_opens_nothing()
        {
            string empty = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "bannerlord-access-no-library-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(empty);
            try
            {
                var device = OpenAlDevice.CreateForRenderingIntoMemory(empty, new LogService(new FakeLogSink()), binaural: false);

                AudioDeviceReport? report = device.Open(out string? failure);

                Assert.Null(report);
                Assert.Equal("the sound library file is missing", failure);
                Assert.False(device.IsOpen);
            }
            finally
            {
                System.IO.Directory.Delete(empty);
            }
        }
    }
}
