using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Hooks
{
    /// <summary>The static sentry behind the IStuckLockSentry seam, so the travel keys run under the tests with a fake.</summary>
    internal sealed class PortraitLockSentryGate : IStuckLockSentry
    {
        private readonly LogService _log;

        public PortraitLockSentryGate(LogService log)
        {
            _log = log;
        }

        public void EnsureSubscribed() => PortraitLockSentry.EnsureSubscribed(_log);

        public bool TryClearStuckLock() => PortraitLockSentry.TryClearStuckLock();
    }
}
