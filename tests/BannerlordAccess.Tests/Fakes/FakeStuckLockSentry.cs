using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Records sentry calls; ClearsLock scripts whether a time key finds a stuck lock to heal.</summary>
    public sealed class FakeStuckLockSentry : IStuckLockSentry
    {
        public int Subscriptions { get; private set; }

        public int ClearAttempts { get; private set; }

        public bool ClearsLock { get; set; }

        public void EnsureSubscribed() => Subscriptions++;

        public bool TryClearStuckLock()
        {
            ClearAttempts++;
            return ClearsLock;
        }
    }
}
