using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The one narration pipeline: sanitize, dedup/rate-limit, speak.
    /// All feature code announces through this service and nothing else.
    /// </summary>
    public sealed class ScreenReaderService : IScreenReaderService
    {
        private readonly SpeechController _controller;
        private readonly NarrationScheduler _scheduler;
        private readonly LogService _log;

        public ScreenReaderService(SpeechController controller, NarrationScheduler scheduler, LogService log)
        {
            _controller = controller;
            _scheduler = scheduler;
            _log = log;
        }

        public void Announce(string text, AnnouncementPriority priority = AnnouncementPriority.Normal)
        {
            try
            {
                string sanitized = TextSanitizer.Sanitize(text);
                if (sanitized.Length == 0)
                {
                    return;
                }

                if (!_scheduler.ShouldAnnounce(sanitized, priority))
                {
                    return;
                }

                // Every spoken line goes to the log: field reports of "it said X" (or
                // said nothing) become checkable evidence instead of recollection.
                _log.Debug($"Spoke [{priority}]: {sanitized}");
                _controller.Speak(sanitized, priority);
            }
            catch (Exception exception)
            {
                _log.Error($"Announce failed for text: \"{text}\".", exception);
            }
        }

        public void RepeatLast() => _controller.RepeatLast();

        public void Stop() => _controller.Stop();
    }
}
