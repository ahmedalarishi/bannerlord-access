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
        private bool _ready;
        private string? _lastSpoken;

        public SpeechController(ISpeechProvider provider, LogService log)
        {
            _provider = provider;
            _log = log;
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
                _provider.Speak(text, priority == AnnouncementPriority.Interrupt);
                _lastSpoken = text;
            }
            catch (Exception exception)
            {
                _log.Error($"Speech provider failed to speak: \"{text}\".", exception);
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
