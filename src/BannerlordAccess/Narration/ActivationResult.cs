namespace BannerlordAccess.Narration
{
    public readonly struct ActivationResult
    {
        public ActivationResult(bool activated, string announcement)
        {
            Activated = activated;
            Announcement = announcement;
        }

        public bool Activated { get; }

        /// <summary>What to speak about the attempt (e.g. "Multiplayer, disabled" on a refused activation).</summary>
        public string Announcement { get; }
    }
}
