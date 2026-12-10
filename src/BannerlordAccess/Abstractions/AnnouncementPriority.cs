namespace BannerlordAccess.Abstractions
{
    /// <summary>How urgent a spoken line is: whether it cuts off speech, waits its turn, or may be dropped.</summary>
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
