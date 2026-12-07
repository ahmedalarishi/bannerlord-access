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

        /// <summary>Runs inside the speech call, before it ends or throws.</summary>
        public System.Action? WhileSpeaking;

        public string? DetectedScreenReader => IsInitialized ? "FakeReader" : null;

        public bool Initialize()
        {
            IsInitialized = InitializeResult;
            return InitializeResult;
        }

        public void Speak(string text, bool interrupt)
        {
            WhileSpeaking?.Invoke();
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
