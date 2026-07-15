namespace BannerlordAccess.Services
{
    public enum AnnouncementPriority
    {
        /// <summary>Cuts off in-progress speech and bypasses dedup (e.g. explicit user navigation).</summary>
        Interrupt,

        /// <summary>Queued behind current speech but never suppressed.</summary>
        High,

        /// <summary>Default: queued, subject to dedup and rate rules.</summary>
        Normal,

        /// <summary>Ambient information; first to be suppressed under load.</summary>
        Low,
    }
}
