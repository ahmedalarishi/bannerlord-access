using System;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The character-portrait popup events are the ONLY writers of the campaign's
    /// TimeControlModeLock (decompile-verified), and the field rounds keep finding
    /// leaked locks — an Opened without its Closed freezes the map forever with
    /// nothing visible to dismiss. The sentry counts opens against closes (logging
    /// each with its character, so the next leak names its exact source) and, when
    /// the lock is stuck with an unmatched open, fires the game's OWN Closed event —
    /// the popup's normal unlock path, not a forced write.
    /// </summary>
    internal static class PortraitLockSentry
    {
        private static readonly object Owner = new object();
        private static LogService? _log;
        private static Campaign? _campaign;
        private static int _openBalance;

        /// <summary>Idempotent per campaign; call from any map-side tick.</summary>
        internal static void EnsureSubscribed(LogService log)
        {
            _log = log;
            Campaign? campaign = Campaign.Current;
            if (campaign == null || ReferenceEquals(campaign, _campaign))
            {
                return;
            }

            _campaign = campaign;
            _openBalance = 0;
            CampaignEvents.CharacterPortraitPopUpOpenedEvent.AddNonSerializedListener(
                Owner, character =>
                {
                    _openBalance++;
                    _log?.Debug($"Portrait popup opened ({character?.Name?.ToString() ?? "unknown"}), open balance {_openBalance}.");
                });
            CampaignEvents.CharacterPortraitPopUpClosedEvent.AddNonSerializedListener(
                Owner, () =>
                {
                    _openBalance = Math.Max(0, _openBalance - 1);
                    _log?.Debug($"Portrait popup closed, open balance {_openBalance}.");
                });
            log.Info("Portrait lock sentry subscribed.");
        }

        /// <summary>
        /// True when a stuck lock was cleared. Acts only when the campaign's time lock
        /// is up AND an unmatched popup-open is on record — a real modal (which sets
        /// the same lock legitimately) keeps its balance matched by its own close.
        /// </summary>
        internal static bool TryClearStuckLock()
        {
            Campaign? campaign = Campaign.Current;
            if (campaign == null || !campaign.TimeControlModeLock || _openBalance <= 0)
            {
                return false;
            }

            _log?.Info($"Clearing a stuck portrait time lock (open balance {_openBalance}).");
            CampaignEventDispatcher.Instance.OnCharacterPortraitPopUpClosed();
            return !campaign.TimeControlModeLock;
        }
    }
}
