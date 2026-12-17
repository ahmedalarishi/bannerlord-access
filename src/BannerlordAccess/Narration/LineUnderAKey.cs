namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What a held key did to a line that came by itself (round 149). The screen reader breaks
    /// off what it says at each repeat of that key (Services/RepeatingKey), so the line is due
    /// again once the key is up. A key that comes up before its first repeat has cut off nothing.
    /// </summary>
    internal sealed class LineUnderAKey
    {
        /// <summary>The shortest of the four waits before the first repeat that Windows offers.</summary>
        internal const float FirstRepeatSeconds = 0.25f;

        private bool _isCutOff;

        /// <summary>Whether a line was said and may still be cut off, or is already: no frame without a key has passed since.</summary>
        internal bool IsOpen { get; private set; }

        /// <summary>The line was said just now.</summary>
        internal void Said() => IsOpen = true;

        /// <summary>Asked once a frame. True once: the line was cut off, and no key is down any more.</summary>
        /// <param name="heldFor">How long the key that repeats has been down, in seconds; null while none is.</param>
        internal bool IsDueAgain(float? heldFor)
        {
            if (heldFor != null)
            {
                _isCutOff |= IsOpen && heldFor >= FirstRepeatSeconds;
                return false;
            }

            bool due = _isCutOff;
            IsOpen = false;
            _isCutOff = false;
            return due;
        }
    }
}
