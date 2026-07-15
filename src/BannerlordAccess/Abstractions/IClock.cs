using System;

namespace BannerlordAccess.Abstractions
{
    /// <summary>Injectable time source so rate-limiting logic is deterministic under test.</summary>
    public interface IClock
    {
        DateTime UtcNow { get; }
    }
}
