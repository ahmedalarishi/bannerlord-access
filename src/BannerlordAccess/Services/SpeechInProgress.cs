using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the screen reader is likely still saying (round 158), so that a warning can cut off the
    /// game's message log and never the answer to a key. A screen reader does not tell when a line is
    /// over, so the end is reckoned from the length at a slow voice. Reckoned too late, a warning
    /// only waits its turn, and there is mostly nothing before it by then. Too early, it would cut
    /// an answer off.
    /// </summary>
    internal sealed class SpeechInProgress
    {
        /// <summary>About a hundred English words a minute. Nearly every voice is faster.</summary>
        internal const double SlowCharactersPerSecond = 10;

        private readonly IClock _clock;

        /// <summary>When the last line handed over is said, with all that waited before it.</summary>
        private DateTime _everythingSaidAt;

        /// <summary>The same for the last line that nothing but a key may cut off: every one that is not the message log's.</summary>
        private DateTime _protectedSaidAt;

        public SpeechInProgress(IClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>Whether a line of this priority, handed over now, cuts off what is being said.</summary>
        public bool CutsIn(AnnouncementPriority priority) =>
            priority == AnnouncementPriority.Interrupt
            || (priority == AnnouncementPriority.Warning && _clock.UtcNow >= _protectedSaidAt);

        /// <summary>A line was handed over, and cut in or joined the queue.</summary>
        public void HandedOver(string text, AnnouncementPriority priority, bool cutIn)
        {
            DateTime now = _clock.UtcNow;
            DateTime begins = cutIn || _everythingSaidAt < now ? now : _everythingSaidAt;
            _everythingSaidAt = begins.AddSeconds(text.Length / SlowCharactersPerSecond);
            if (priority != AnnouncementPriority.Normal)
            {
                _protectedSaidAt = _everythingSaidAt;
            }
        }

        /// <summary>The screen reader was told to be quiet.</summary>
        public void Silenced()
        {
            _everythingSaidAt = DateTime.MinValue;
            _protectedSaidAt = DateTime.MinValue;
        }
    }
}
