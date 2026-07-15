using System;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// Low-level speech backend (Tolk in production, fakes in tests).
    /// Feature code never talks to this directly — only through ScreenReaderService.
    /// </summary>
    public interface ISpeechProvider : IDisposable
    {
        /// <summary>Load the backend and detect an active screen reader. False means no speech is possible.</summary>
        bool Initialize();

        /// <summary>Name of the detected screen reader, or null when uninitialized/undetected.</summary>
        string? DetectedScreenReader { get; }

        void Speak(string text, bool interrupt);

        void Silence();
    }
}
