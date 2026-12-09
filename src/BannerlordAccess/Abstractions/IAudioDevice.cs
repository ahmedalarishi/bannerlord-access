using System;
using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What an opened sound device says about itself. Every value is read back from the
    /// device after it opened, never taken from what was asked for.
    ///
    /// The device's name is not among them (round 127, the owner's word). A headset's
    /// name can hold a person's, and this goes into the log, which a player may send.
    /// What tells one output from another for the mod is how it renders.
    /// </summary>
    public sealed class AudioDeviceReport
    {
        public AudioDeviceReport(
            string libraryVersion,
            string rendering,
            int sampleRate,
            int refreshHz,
            int openMilliseconds,
            IReadOnlyList<string>? notes = null,
            IReadOnlyList<string>? warnings = null,
            string? openSteps = null)
        {
            LibraryVersion = libraryVersion;
            Rendering = rendering;
            SampleRate = sampleRate;
            RefreshHz = refreshHz;
            OpenMilliseconds = openMilliseconds;
            OpenSteps = openSteps;
            Notes = notes ?? new string[0];
            Warnings = warnings ?? new string[0];
        }

        /// <summary>The mixing library's own answer to "which version are you".</summary>
        public string LibraryVersion { get; }

        /// <summary>How sound is laid out for the ears, in a word fit to be spoken: "binaural", "stereo", "7.1".</summary>
        public string Rendering { get; }

        public int SampleRate { get; }

        /// <summary>How many times a second the mixer produces a block of sound.</summary>
        public int RefreshHz { get; }

        /// <summary>How long opening took. It runs on the calling thread.</summary>
        public int OpenMilliseconds { get; }

        /// <summary>
        /// What each step of the opening took, in the log's words, or null where the device
        /// does not tell them apart. The whole time alone names no cause.
        /// </summary>
        public string? OpenSteps { get; }

        /// <summary>Whatever else is worth knowing: the ear data in use, settings found on this machine.</summary>
        public IReadOnlyList<string> Notes { get; }

        /// <summary>
        /// Reasons the sound may not be what the mod asked for, each fit to be spoken after
        /// "Warning: ". Empty when the device read back as asked.
        /// </summary>
        public IReadOnlyList<string> Warnings { get; }

        /// <summary>Everything in one line, for the log.</summary>
        public string Describe()
        {
            string line = $"library '{LibraryVersion}', {Rendering}, {SampleRate} Hz, "
                + $"{RefreshHz} mixing blocks a second, opened in {OpenMilliseconds} ms";
            if (!string.IsNullOrEmpty(OpenSteps))
            {
                line += " (" + OpenSteps + ")";
            }

            if (Notes.Count > 0)
            {
                line += "; " + string.Join("; ", Notes);
            }

            foreach (string warning in Warnings)
            {
                line += "; WARNING: " + warning;
            }

            return line + ".";
        }
    }

    /// <summary>
    /// Where a sound is and how strong, as the device needs it (round 101, step 1b). The
    /// place is given from the listener, in meters: to the right, up, and ahead.
    ///
    /// Nothing else is the device's business. What a sound tells by its own shape (darker
    /// behind, a glide for height) is made when the sound is made, in <c>Audio/CueSynth</c>,
    /// so it is the same through every output and can be tested as numbers.
    /// </summary>
    public readonly struct SoundPlacement
    {
        public SoundPlacement(float right, float up, float ahead, float gain = 1f)
        {
            Right = right;
            Up = up;
            Ahead = ahead;
            Gain = gain;
        }

        public float Right { get; }

        public float Up { get; }

        public float Ahead { get; }

        /// <summary>The sound's strength, 0 to 1.</summary>
        public float Gain { get; }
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
        /// <remarks>
        /// Opening loads the library and starts the sound card's stream: most of a second.
        /// The game's thread does not call this itself; <c>Audio/DeviceOpening</c> does it
        /// on a thread of its own and hands the outcome to a later tick.
        /// </remarks>
        AudioDeviceReport? Open(out string? failure);

        void Close();

        /// <summary>Silences the output without losing anything; <see cref="Resume"/> carries on.</summary>
        void Pause();

        void Resume();

        /// <summary>Stores a mono sound. The number that comes back names it for <see cref="PlayOnce"/>.</summary>
        int CreateBuffer(short[] monoSamples, int sampleRate);

        /// <summary>
        /// Starts a stored sound at a place, once or as a loop. The number that comes back
        /// names the voice for <see cref="Move"/> and <see cref="Stop"/>; 0 means it could
        /// not be played.
        /// </summary>
        int Play(int buffer, in SoundPlacement placement, bool loop = false);

        /// <summary>Gives a playing voice a new place and strength. The device smooths the change.</summary>
        void Move(int voice, in SoundPlacement placement);

        /// <summary>Stops a voice. Stopping one that already ended is harmless.</summary>
        void Stop(int voice);
    }
}
