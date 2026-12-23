
namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The single entry point for all narration. Feature code depends on this interface,
    /// never on the speech provider or Tolk directly.
    /// </summary>
    public interface IScreenReaderService
    {
        void Announce(string text, AnnouncementPriority priority = AnnouncementPriority.Normal);

        /// <summary>
        /// How many keys were answered so far: with a line that cut in
        /// (<see cref="AnnouncementPriority.Interrupt"/>), or with a repeat of the last one. A line that
        /// comes as a key is let go tells by it that another key has just been answered (round 162).
        /// </summary>
        int Answers { get; }

        /// <summary>Re-speak the last spoken announcement (bound to a review hotkey).</summary>
        void RepeatLast();

        /// <summary>Immediately silence any in-progress speech.</summary>
        void Stop();
    }
}
