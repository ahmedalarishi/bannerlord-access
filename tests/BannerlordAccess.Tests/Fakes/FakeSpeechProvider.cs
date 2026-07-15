using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeSpeechProvider : ISpeechProvider
    {
        public readonly List<(string Text, bool Interrupt)> Spoken = new List<(string, bool)>();
        public int SilenceCalls;
        public bool InitializeResult = true;
        public bool IsInitialized;
        public bool ThrowOnSpeak;

        public string? DetectedScreenReader => IsInitialized ? "FakeReader" : null;

        public bool Initialize()
        {
            IsInitialized = InitializeResult;
            return InitializeResult;
        }

        public void Speak(string text, bool interrupt)
        {
            if (ThrowOnSpeak)
            {
                throw new System.InvalidOperationException("Simulated provider failure");
            }
            Spoken.Add((text, interrupt));
        }

        public void Silence()
        {
            SilenceCalls++;
        }

        public void Dispose()
        {
        }
    }
}
