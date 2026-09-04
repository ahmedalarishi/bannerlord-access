namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The portrait-lock sentry as the map travel keys see it: subscribe on any map
    /// tick (idempotent per campaign), and heal a stuck campaign time lock when a time
    /// key finds one — true when a lock was actually cleared.
    /// </summary>
    public interface IStuckLockSentry
    {
        void EnsureSubscribed();

        bool TryClearStuckLock();
    }
}
