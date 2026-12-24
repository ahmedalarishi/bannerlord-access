using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeSpeechProvider : ISpeechProvider
    {
        public int SilenceCalls;
        public bool InitializeResult = true;
        public bool IsInitialized;
        public bool ThrowOnSpeak;

        /// <summary>Runs inside the speech call, before it ends or throws.</summary>
        public System.Action? WhileSpeaking;

        private readonly List<(string Text, bool Interrupt)> _spoken = new List<(string, bool)>();
        private readonly SpeechRecord.Page? _page;

        /// <summary>As every test makes it: what it is handed also goes into the record of this run, where it has one.</summary>
        public FakeSpeechProvider()
            : this(SpeechRecord.OfThisRun)
        {
        }

        internal FakeSpeechProvider(SpeechRecord? record)
        {
            _page = record?.PageFor(typeof(FakeSpeechProvider));
        }

        /// <summary>What was spoken. Each look of a test at it goes into the record too.</summary>
        public List<(string Text, bool Interrupt)> Spoken
        {
            get
            {
                _page?.Write(SpeechRecord.Look);
                return _spoken;
            }
        }

        public string? DetectedScreenReader => IsInitialized ? "FakeReader" : null;

        public bool Initialize()
        {
            IsInitialized = InitializeResult;
            return InitializeResult;
        }

        public void Speak(string text, bool interrupt)
        {
            _page?.Write(interrupt ? "speak, cutting in" : "speak", text);
            WhileSpeaking?.Invoke();
            if (ThrowOnSpeak)
            {
                _page?.Write("the speech fails");
                throw new System.InvalidOperationException("Simulated provider failure");
            }
            _spoken.Add((text, interrupt));
        }

        public void Silence()
        {
            _page?.Write("silence");
            SilenceCalls++;
        }

        public void Dispose()
        {
        }
    }
}
