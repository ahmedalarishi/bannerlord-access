using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The speech of an unattended tour (round 131). By the owner's word a tour speaks
    /// nothing: no screen reader is asked for anything. Every line still goes through the one
    /// speech pipeline, and the screen reader service writes it into the log as spoken. The
    /// mod chooses this in place of the screen reader only when the check start asks for a
    /// tour.
    /// </summary>
    public sealed class SilentSpeechProvider : ISpeechProvider
    {
        /// <summary>What the log names in place of a screen reader.</summary>
        public const string Name = "none, an unattended tour speaks into the log only";

        private bool _started;

        public string? DetectedScreenReader => _started ? Name : null;

        public bool Initialize()
        {
            _started = true;
            return true;
        }

        public void Speak(string text, bool interrupt)
        {
            // Nothing is spoken: the line is in the log already.
        }

        public void Silence()
        {
            // Nothing speaks, so nothing is stopped.
        }

        public void Dispose()
        {
            _started = false;
        }
    }
}
