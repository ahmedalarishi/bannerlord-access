using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Live accessors over a navigable list. Every read goes through these delegates at call
    /// time — game state is never cached, because stale speech is worse than no speech.
    /// </summary>
    public sealed class ListSource
    {
        public ListSource(
            Func<int> count,
            Func<int, string> textAt,
            Func<int, bool> isDisabledAt,
            Func<int, bool> isHiddenAt,
            Action<int> activateAt,
            Func<int, object?>? itemAt = null)
        {
            Count = count;
            TextAt = textAt;
            IsDisabledAt = isDisabledAt;
            IsHiddenAt = isHiddenAt;
            ActivateAt = activateAt;
            ItemAt = itemAt;
        }

        public Func<int> Count { get; }

        public Func<int, string> TextAt { get; }

        public Func<int, bool> IsDisabledAt { get; }

        public Func<int, bool> IsHiddenAt { get; }

        public Action<int> ActivateAt { get; }

        /// <summary>Live access to the underlying item object, for item-level announcements.</summary>
        public Func<int, object?>? ItemAt { get; }
    }
}
