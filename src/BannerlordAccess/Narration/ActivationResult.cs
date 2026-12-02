namespace BannerlordAccess.Narration
{
    /// <summary>What came of an attempt to activate a row: whether it was activated, and what to say about it.</summary>
    public readonly struct ActivationResult
    {
        public ActivationResult(bool activated, string announcement, bool speak = false, bool nothingToActivate = false)
        {
            Activated = activated;
            Announcement = announcement;
            Speak = speak;
            NothingToActivate = nothingToActivate;
        }

        public bool Activated { get; }

        /// <summary>What to speak about the attempt (e.g. "Multiplayer, disabled" on a refused activation).</summary>
        public string Announcement { get; }

        /// <summary>
        /// True when the source reported the activation's own outcome (ActivateForResultAt)
        /// and Announcement must be spoken as-is instead of the focused row's text.
        /// </summary>
        public bool Speak { get; }

        /// <summary>
        /// True when nothing was focused (the cursor on the screen's header): the answer
        /// must not cut off the screen's own announcement (round 89 — a map event that
        /// arrived with the Space press lost its description to "Nothing focused").
        /// </summary>
        public bool NothingToActivate { get; }
    }
}
