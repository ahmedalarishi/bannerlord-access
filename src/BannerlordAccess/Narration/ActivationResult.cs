namespace BannerlordAccess.Narration
{
    public readonly struct ActivationResult
    {
        public ActivationResult(bool activated, string announcement, bool speak = false)
        {
            Activated = activated;
            Announcement = announcement;
            Speak = speak;
        }

        public bool Activated { get; }

        /// <summary>What to speak about the attempt (e.g. "Multiplayer, disabled" on a refused activation).</summary>
        public string Announcement { get; }

        /// <summary>
        /// True when the source reported the activation's own outcome (ActivateForResultAt)
        /// and Announcement must be spoken as-is instead of the focused row's text.
        /// </summary>
        public bool Speak { get; }
    }
}
