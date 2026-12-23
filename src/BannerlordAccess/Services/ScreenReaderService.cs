using System;
using BannerlordAccess.Abstractions;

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

        public int Answers { get; private set; }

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
                if (priority == AnnouncementPriority.Interrupt)
                {
                    Answers++;
                }

                _controller.Speak(sanitized, priority);
            }
            catch (Exception exception)
            {
                _log.Error($"Announce failed for text: \"{text}\".", exception);
            }
        }

        public void RepeatLast()
        {
            Answers++;
            _controller.RepeatLast();
        }

        /// <summary>Silences what is being said. It may not have been heard, so the same words right after are no repeat.</summary>
        public void Stop()
        {
            _scheduler.Reset();
            _controller.Stop();
        }
    }
}
