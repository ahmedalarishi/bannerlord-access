using System;
using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What an opened sound device says about itself. Every value is read back from the
    /// device after it opened, never taken from what was asked for.
    /// </summary>
    public sealed class AudioDeviceReport
    {
        public AudioDeviceReport(
            string deviceName,
            string libraryVersion,
            string rendering,
            int sampleRate,
            int refreshHz,
            int openMilliseconds,
            IReadOnlyList<string>? notes = null)
        {
            DeviceName = deviceName;
            LibraryVersion = libraryVersion;
            Rendering = rendering;
            SampleRate = sampleRate;
            RefreshHz = refreshHz;
            OpenMilliseconds = openMilliseconds;
            Notes = notes ?? new string[0];
        }

        /// <summary>The sound output's name as the system gives it.</summary>
        public string DeviceName { get; }

        /// <summary>The mixing library's own answer to "which version are you".</summary>
        public string LibraryVersion { get; }

        /// <summary>How sound is laid out for the ears, in a word fit to be spoken: "binaural", "stereo", "7.1".</summary>
        public string Rendering { get; }

        public int SampleRate { get; }

        /// <summary>How many times a second the mixer produces a block of sound.</summary>
        public int RefreshHz { get; }

        /// <summary>How long opening took. It runs on the calling thread.</summary>
        public int OpenMilliseconds { get; }

        /// <summary>Whatever else is worth knowing: the ear data in use, settings found on this machine.</summary>
        public IReadOnlyList<string> Notes { get; }

        /// <summary>Everything in one line, for the log.</summary>
        public string Describe()
        {
            string line = $"device '{DeviceName}', library '{LibraryVersion}', {Rendering}, {SampleRate} Hz, "
                + $"{RefreshHz} mixing blocks a second, opened in {OpenMilliseconds} ms";
            return Notes.Count == 0 ? line + "." : line + "; " + string.Join("; ", Notes) + ".";
        }
    }

    /// <summary>
    /// The sound output under the mod's cues (round 100, step 1a of the sound engine): a
    /// device that opens, plays stored sounds at places around the listener, pauses and
    /// closes. The game adapter is <c>Adapters/OpenAlDevice</c>; tests use a fake.
    ///
    /// Places are given from the listener, in meters: to the right, up, and ahead. The
    /// engine turns the game's positions into these itself, so the device never knows
    /// about the game's camera or its axes.
    /// </summary>
    public interface IAudioDevice : IDisposable
    {
        bool IsOpen { get; }

        /// <summary>
        /// Opens the default sound output. Null when it cannot, and then
        /// <paramref name="failure"/> says why in words fit to be spoken after
        /// "Sound cues are not available: ".
        /// </summary>
        AudioDeviceReport? Open(out string? failure);

        void Close();

        /// <summary>Silences the output without losing anything; <see cref="Resume"/> carries on.</summary>
        void Pause();

        void Resume();

        /// <summary>Stores a mono sound. The number that comes back names it for <see cref="PlayOnce"/>.</summary>
        int CreateBuffer(short[] monoSamples, int sampleRate);

        /// <summary>Plays a stored sound once, at a place given from the listener in meters.</summary>
        void PlayOnce(int buffer, float right, float up, float ahead, float gain);
    }
}
