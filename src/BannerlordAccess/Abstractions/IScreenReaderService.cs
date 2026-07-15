using BannerlordAccess.Services;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The single entry point for all narration. Feature code depends on this interface,
    /// never on the speech provider or Tolk directly.
    /// </summary>
    public interface IScreenReaderService
    {
        void Announce(string text, AnnouncementPriority priority = AnnouncementPriority.Normal);

        /// <summary>Re-speak the last spoken announcement (bound to a review hotkey).</summary>
        void RepeatLast();

        /// <summary>Immediately silence any in-progress speech.</summary>
        void Stop();
    }
}
