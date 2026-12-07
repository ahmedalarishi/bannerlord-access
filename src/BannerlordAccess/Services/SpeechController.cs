using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Owns the speech provider: initialization state, interrupt mapping, last-utterance repeat.
    /// A provider failure is logged and contained — narration errors must never crash the game.
    /// </summary>
    public sealed class SpeechController
    {
        private readonly ISpeechProvider _provider;
        private readonly LogService _log;
        private readonly OutputCost _cost;
        private bool _ready;
        private string? _lastSpoken;

        public SpeechController(ISpeechProvider provider, LogService log, OutputCost? cost = null)
        {
            _provider = provider;
            _log = log;
            _cost = cost ?? new OutputCost();
        }

        public bool IsReady => _ready;

        public void Initialize()
        {
            try
            {
                _ready = _provider.Initialize();
                if (_ready)
                {
                    _log.Info($"Speech provider initialized. Detected screen reader: {_provider.DetectedScreenReader ?? "unknown"}.");
                }
                else
                {
                    _log.Error("Speech provider failed to initialize. No narration will be spoken.");
                }
            }
            catch (Exception exception)
            {
                _ready = false;
                _log.Error("Speech provider initialization threw.", exception);
            }
        }

        public void Speak(string text, AnnouncementPriority priority)
        {
            if (!_ready)
            {
                return; // Failure already logged once at Initialize; per-call spam helps no one.
            }

            try
            {
                SpeakTimed(text, priority == AnnouncementPriority.Interrupt);
                _lastSpoken = text;
            }
            catch (Exception exception)
            {
                _log.Error($"Speech provider failed to speak: \"{text}\".", exception);
            }
        }

        /// <summary>The call into the screen reader. A slow one is a line in the log, also when it fails (round 121).</summary>
        private void SpeakTimed(string text, bool interrupt)
        {
            ClockReading begun = _cost.Now();
            try
            {
                _provider.Speak(text, interrupt);
            }
            finally
            {
                string? slow = _cost.Spoken(begun, _cost.Now());
                if (slow != null)
                {
                    _log.Info(slow);
                }
            }
        }

        public void RepeatLast()
        {
            if (_lastSpoken != null)
            {
                Speak(_lastSpoken, AnnouncementPriority.Interrupt);
            }
        }

        public void Stop()
        {
            if (!_ready)
            {
                return;
            }

            try
            {
                _provider.Silence();
            }
            catch (Exception exception)
            {
                _log.Error("Speech provider failed to silence.", exception);
            }
        }
    }
}
