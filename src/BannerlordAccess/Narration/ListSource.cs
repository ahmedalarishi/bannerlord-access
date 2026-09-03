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
            Func<int, object?>? itemAt = null,
            Func<int, int, string?>? adjustAt = null,
            Func<int, string?>? disabledReasonAt = null,
            Func<int, string?>? alternateAt = null,
            Func<int, string?>? activateForResultAt = null)
        {
            Count = count;
            TextAt = textAt;
            IsDisabledAt = isDisabledAt;
            IsHiddenAt = isHiddenAt;
            ActivateAt = activateAt;
            ItemAt = itemAt;
            AdjustAt = adjustAt;
            DisabledReasonAt = disabledReasonAt;
            AlternateAt = alternateAt;
            ActivateForResultAt = activateForResultAt;
        }

        public Func<int> Count { get; }

        public Func<int, string> TextAt { get; }

        public Func<int, bool> IsDisabledAt { get; }

        public Func<int, bool> IsHiddenAt { get; }

        public Action<int> ActivateAt { get; }

        /// <summary>Live access to the underlying item object, for item-level announcements.</summary>
        public Func<int, object?>? ItemAt { get; }

        /// <summary>
        /// (index, direction) → announcement, or null when nothing happened. Custom sources
        /// use this for Left/Right semantics beyond value adjustment — drilling into and
        /// out of grouped lists (save groups → saves).
        /// </summary>
        public Func<int, int, string?>? AdjustAt { get; }

        /// <summary>
        /// WHY an item is disabled (the tooltip a sighted player would hover for), read
        /// only for disabled items; null or empty keeps the plain ", disabled" suffix.
        /// </summary>
        public Func<int, string?>? DisabledReasonAt { get; }

        /// <summary>
        /// The row's own U handling (round 66): index → announcement, or null to fall
        /// back to the descriptor's ItemAlternateAction. Rows built in a source closure
        /// can consult the HOST here (the trade screen's equipment-set mode), which a
        /// descriptor-level per-item delegate cannot.
        /// </summary>
        public Func<int, string?>? AlternateAt { get; }

        /// <summary>
        /// Space with a spoken outcome (round 68): index → what happened ("Bookmarked.",
        /// "Moved to C4."), or null to fall through to the plain ActivateAt path. The
        /// outcome is the feedback — the list may change shape underneath (a board's
        /// move list collapsing back to its pawns), which the live navigator absorbs.
        /// </summary>
        public Func<int, string?>? ActivateForResultAt { get; }
    }
}
