using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Suppresses repeat announcements of the same text inside a short window — the defense
    /// against PropertyChanged storms re-announcing identical state. Deliberately compares only
    /// against the most recent spoken text: alternating between two items must always re-announce.
    /// </summary>
    public sealed class NarrationScheduler
    {
        private readonly IClock _clock;
        private readonly TimeSpan _dedupWindow;
        private string? _lastSpokenText;
        private DateTime _lastSpokenAtUtc;

        public NarrationScheduler(IClock clock, TimeSpan dedupWindow)
        {
            _clock = clock;
            _dedupWindow = dedupWindow;
        }

        public bool ShouldAnnounce(string text, AnnouncementPriority priority)
        {
            if ((priority == AnnouncementPriority.High || priority == AnnouncementPriority.Normal)
                && text == _lastSpokenText
                && _clock.UtcNow - _lastSpokenAtUtc < _dedupWindow)
            {
                return false; // Suppressed — and suppression must not extend the window.
            }

            _lastSpokenText = text;
            _lastSpokenAtUtc = _clock.UtcNow;
            return true;
        }

        /// <summary>Forgets the last words: what follows is no repeat of them.</summary>
        public void Reset()
        {
            _lastSpokenText = null;
        }
    }
}
