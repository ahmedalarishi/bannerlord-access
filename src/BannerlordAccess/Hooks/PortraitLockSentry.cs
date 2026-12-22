using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// A portrait's popup holds the campaign's time with TimeControlModeLock, and the
    /// field rounds kept finding leaked locks: an Opened without its Closed freezes the map
    /// forever with nothing visible to dismiss. Army management, a map event, an offer of
    /// marriage, the choice of an heir, the cheats' window and the camera on its way to a
    /// point hold it too, each with an end of its own that lets it go (read from the game's
    /// code, v1.5.7). The sentry counts opens against closes (logging
    /// each with its character, so the next leak names its exact source) and, when
    /// the lock is stuck with an unmatched open, fires the game's OWN Closed event —
    /// the popup's normal unlock path, not a forced write. It stands behind the
    /// IStuckLockSentry seam, so the travel keys run under the tests with a fake. The start
    /// makes one (round 132: its count was static before, behind a gate).
    /// </summary>
    internal sealed class PortraitLockSentry : IStuckLockSentry
    {
        private readonly object _owner = new object();
        private readonly LogService _log;
        private Campaign? _campaign;
        private int _openBalance;

        public PortraitLockSentry(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Idempotent per campaign; call from any map-side tick.</summary>
        public void EnsureSubscribed()
        {
            Campaign? campaign = Campaign.Current;
            if (campaign == null || ReferenceEquals(campaign, _campaign))
            {
                return;
            }

            _campaign = campaign;
            _openBalance = 0;
            CampaignEvents.CharacterPortraitPopUpOpenedEvent.AddNonSerializedListener(
                _owner, character =>
                {
                    _openBalance++;
                    _log.Debug($"Portrait popup opened ({character?.Name?.ToString() ?? "unknown"}), open balance {_openBalance}.");
                });
            CampaignEvents.CharacterPortraitPopUpClosedEvent.AddNonSerializedListener(
                _owner, () =>
                {
                    _openBalance = Math.Max(0, _openBalance - 1);
                    _log.Debug($"Portrait popup closed, open balance {_openBalance}.");
                });
            _log.Info("Portrait lock sentry subscribed.");
        }

        /// <summary>
        /// True when a stuck lock was cleared. Acts only when the campaign's time lock
        /// is up AND an unmatched popup-open is on record — a real modal (which sets
        /// the same lock legitimately) keeps its balance matched by its own close.
        /// </summary>
        public bool TryClearStuckLock()
        {
            Campaign? campaign = Campaign.Current;
            if (campaign == null || !campaign.TimeControlModeLock || _openBalance <= 0)
            {
                return false;
            }

            _log.Info($"Clearing a stuck portrait time lock (open balance {_openBalance}).");
            CampaignEventDispatcher.Instance.OnCharacterPortraitPopUpClosed();
            return !campaign.TimeControlModeLock;
        }
    }
}
