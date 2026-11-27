using System;
using System.Collections.Generic;
using System.Threading;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>A sound device that only writes down what it was asked to do.</summary>
    public sealed class FakeAudioDevice : IAudioDevice
    {
        public AudioDeviceReport Report = new AudioDeviceReport(
            deviceName: "Test headphones",
            libraryVersion: "1.1 ALSOFT 1.25.2",
            rendering: "binaural",
            sampleRate: 48000,
            refreshHz: 93,
            openMilliseconds: 12);

        /// <summary>When set, opening fails with these words.</summary>
        public string? FailureOnOpen;

        /// <summary>When set, opening throws this.</summary>
        public Exception? ThrowOnOpen;

        /// <summary>When set, opening waits until this is signalled: a device that takes its time.</summary>
        public ManualResetEventSlim? OpenGate;

        public int OpenCalls;
        public int CloseCalls;
        public int PauseCalls;
        public int ResumeCalls;

        public readonly List<short[]> Buffers = new List<short[]>();

        /// <summary>Every sound that was started, in order, with its place.</summary>
        public readonly List<(int Buffer, float Right, float Up, float Ahead, float Gain)> Played =
            new List<(int, float, float, float, float)>();

        /// <summary>The same starts with everything they carried: brightness, pitch, and whether they loop.</summary>
        public readonly List<(int Voice, int Buffer, SoundPlacement Placement, bool Loop)> Started =
            new List<(int, int, SoundPlacement, bool)>();

        public readonly List<(int Voice, SoundPlacement Placement)> Moved = new List<(int, SoundPlacement)>();

        public readonly List<int> Stopped = new List<int>();

        public bool IsOpen { get; private set; }

        public AudioDeviceReport? Open(out string? failure)
        {
            OpenCalls++;
            OpenGate?.Wait();
            if (ThrowOnOpen != null)
            {
                throw ThrowOnOpen;
            }

            if (FailureOnOpen != null)
            {
                failure = FailureOnOpen;
                return null;
            }

            failure = null;
            IsOpen = true;
            return Report;
        }

        public void Close()
        {
            CloseCalls++;
            IsOpen = false;
        }

        public void Pause() => PauseCalls++;

        public void Resume() => ResumeCalls++;

        public int CreateBuffer(short[] monoSamples, int sampleRate)
        {
            Buffers.Add(monoSamples);
            return Buffers.Count;
        }

        public int Play(int buffer, in SoundPlacement placement, bool loop = false)
        {
            int voice = Started.Count + 1;
            Played.Add((buffer, placement.Right, placement.Up, placement.Ahead, placement.Gain));
            Started.Add((voice, buffer, placement, loop));
            return voice;
        }

        public void Move(int voice, in SoundPlacement placement) => Moved.Add((voice, placement));

        public void Stop(int voice) => Stopped.Add(voice);

        public void Dispose() => Close();
    }
}
