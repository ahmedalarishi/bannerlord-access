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
    /// The mod's "right, up, ahead" pinned on all three axes through the real library.
    ///
    /// The device renders into a four-channel format that keeps every direction apart
    /// (first-order ambisonics): the whole sound, then its share to the left, upward, and
    /// ahead. For a sound straight from one direction, the share on that axis is the whole
    /// sound with a plus or minus sign. That convention is the format's own, not this
    /// mod's, so a sign the mod got wrong shows here. (Round 48 taught it: a direction
    /// convention is verified against something outside one's own code, or not at all.)
    /// </summary>
    public class OpenAlDirectionTests
    {
        private const int Frames = 9600;

        private static OpenAlDevice Open(RenderLayout layout)
        {
            OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(new FakeLogSink()), layout);
            AudioDeviceReport? report = device.Open(out string? failure);
            Assert.True(report != null, "The library could not open a device that renders into memory: " + failure);
            return device;
        }

        /// <summary>How much of a tick from this place lies to the left, upward and ahead: each between minus one and one.</summary>
        private static (double Left, double Up, double Ahead) DirectionOf(float right, float up, float ahead)
        {
            using (OpenAlDevice device = Open(RenderLayout.AllDirections))
            {
                Assert.Equal(4, device.Channels);
                int tick = device.CreateBuffer(CueSynth.Tick(), CueSynth.SampleRate);
                Assert.NotEqual(0, device.Play(tick, new SoundPlacement(right, up, ahead)));

                float[] samples = device.Render(Frames);
                double whole = 0, left = 0, upward = 0, forward = 0;
                for (int i = 0; i + 3 < samples.Length; i += 4)
                {
                    whole += samples[i] * (double)samples[i];
                    left += samples[i] * (double)samples[i + 1];
                    upward += samples[i] * (double)samples[i + 2];
                    forward += samples[i] * (double)samples[i + 3];
                }

                Assert.True(whole > 0, "something was rendered");
                return (left / whole, upward / whole, forward / whole);
            }
        }

        [Fact]
        public void Ahead_is_ahead()
        {
            (double left, double up, double ahead) = DirectionOf(right: 0f, up: 0f, ahead: 1f);

            Assert.True(ahead > 0.5, $"ahead {ahead:F2}");
            Assert.InRange(left, -0.2, 0.2);
            Assert.InRange(up, -0.2, 0.2);
        }

        [Fact]
        public void Behind_is_behind()
        {
            (double left, double up, double ahead) = DirectionOf(right: 0f, up: 0f, ahead: -1f);

            Assert.True(ahead < -0.5, $"ahead {ahead:F2}");
            Assert.InRange(left, -0.2, 0.2);
            Assert.InRange(up, -0.2, 0.2);
        }

        [Fact]
        public void Left_is_left_and_right_is_right()
        {
            Assert.True(DirectionOf(right: -1f, up: 0f, ahead: 0f).Left > 0.5);
            Assert.True(DirectionOf(right: 1f, up: 0f, ahead: 0f).Left < -0.5);
        }

        [Fact]
        public void Above_is_above_and_below_is_below()
        {
            Assert.True(DirectionOf(right: 0f, up: 1f, ahead: 0f).Up > 0.5);
            Assert.True(DirectionOf(right: 0f, up: -1f, ahead: 0f).Up < -0.5);
        }

        [Fact]
        public void A_place_between_the_axes_shares_itself_between_them()
        {
            (double left, double up, double ahead) = DirectionOf(right: 1f, up: 0f, ahead: 1f);

            Assert.True(ahead > 0.3 && left < -0.3, $"ahead {ahead:F2}, left {left:F2}");
            Assert.InRange(up, -0.2, 0.2);
        }

        [Fact]
        public void A_looping_voice_follows_its_new_place()
        {
            using (OpenAlDevice device = Open(RenderLayout.Stereo))
            {
                int tone = device.CreateBuffer(CueSynth.Tick(frequencyHz: 1000, milliseconds: 200), CueSynth.SampleRate);
                int voice = device.Play(tone, new SoundPlacement(-1f, 0f, 0f), loop: true);
                Assert.NotEqual(0, voice);

                (double leftBefore, double rightBefore) = Sides(device.Render(Frames));
                device.Move(voice, new SoundPlacement(1f, 0f, 0f));
                device.Render(Frames); // the change is smoothed in; let it settle
                (double leftAfter, double rightAfter) = Sides(device.Render(Frames));

                Assert.True(leftBefore > 2 * rightBefore, $"before: left {leftBefore:G4}, right {rightBefore:G4}");
                Assert.True(rightAfter > 2 * leftAfter, $"after: left {leftAfter:G4}, right {rightAfter:G4}");
            }
        }

        [Fact]
        public void A_stopped_voice_falls_silent_and_its_place_can_be_used_again()
        {
            using (OpenAlDevice device = Open(RenderLayout.Stereo))
            {
                int tone = device.CreateBuffer(CueSynth.Tick(frequencyHz: 1000, milliseconds: 200), CueSynth.SampleRate);
                int voice = device.Play(tone, new SoundPlacement(0f, 0f, 1f), loop: true);
                device.Render(Frames);

                device.Stop(voice);
                device.Render(Frames); // whatever fade the library applies
                (double left, double right) = Sides(device.Render(Frames));

                Assert.Equal(0d, left + right);
                Assert.Equal(voice, device.Play(tone, new SoundPlacement(0f, 0f, 1f)));
            }
        }

        [Fact]
        public void More_voices_than_the_device_has_are_refused_not_stolen()
        {
            using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(new FakeLogSink()), RenderLayout.Stereo, maxVoices: 2))
            {
                Assert.NotNull(device.Open(out _));
                int tone = device.CreateBuffer(CueSynth.Tick(milliseconds: 200), CueSynth.SampleRate);

                Assert.Equal(1, device.Play(tone, new SoundPlacement(0f, 0f, 1f), loop: true));
                Assert.Equal(2, device.Play(tone, new SoundPlacement(0f, 0f, 1f), loop: true));
                Assert.Equal(0, device.Play(tone, new SoundPlacement(0f, 0f, 1f), loop: true));
            }
        }

        private static (double Left, double Right) Sides(float[] interleavedStereo)
        {
            double left = 0, right = 0;
            for (int i = 0; i + 1 < interleavedStereo.Length; i += 2)
            {
                left += interleavedStereo[i] * (double)interleavedStereo[i];
                right += interleavedStereo[i + 1] * (double)interleavedStereo[i + 1];
            }

            return (left, right);
        }
    }
}
