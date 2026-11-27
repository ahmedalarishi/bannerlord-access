using System.Collections.Generic;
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

        public int OpenCalls;
        public int CloseCalls;
        public int PauseCalls;
        public int ResumeCalls;

        public readonly List<short[]> Buffers = new List<short[]>();

        public readonly List<(int Buffer, float Right, float Up, float Ahead, float Gain)> Played =
            new List<(int, float, float, float, float)>();

        public bool IsOpen { get; private set; }

        public AudioDeviceReport? Open(out string? failure)
        {
            OpenCalls++;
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

        public void PlayOnce(int buffer, float right, float up, float ahead, float gain)
        {
            Played.Add((buffer, right, up, ahead, gain));
        }

        public void Dispose() => Close();
    }
}
