using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Keyboard travel keys, active only on the campaign map and quiet while any narration
    /// context (menu, dialog) is up, except a wait with nothing to choose (round 152,
    /// captivity), where the time keys and the reading keys answer: the destinations, their
    /// categories, the choice read again, and the travel there. The click where the camera looks shares a key with the
    /// travel and is the map lookup's (round 86). Keys, location, and the lock sentry come
    /// through seams, so the table runs under the offline tests.
    /// </summary>
    internal sealed class MapTravelHotkeys
    {
        private readonly MapTravelNavigator _navigator;
        private readonly Func<MapKeysReach> _reach;
        private readonly KeyReader _keys;
        private readonly IGameLocation _location;
        private readonly IStuckLockSentry _sentry;
        private readonly FirstPressed _travel;
        private bool _timeAnnouncePending;

        internal MapTravelHotkeys(
            MapTravelNavigator navigator, Func<MapKeysReach> reach,
            KeyReader keys, IGameLocation location, IStuckLockSentry sentry)
        {
            _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            _reach = reach ?? throw new ArgumentNullException(nameof(reach));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _sentry = sentry ?? throw new ArgumentNullException(nameof(sentry));
            _travel = new FirstPressed(keys)
            {
                { MapActions.NextDestination, navigator.CycleNext },
                { MapActions.NextCategory, navigator.CycleCategoryNext },
                { MapActions.PreviousDestination, navigator.CyclePrevious },
                { MapActions.PreviousCategory, navigator.CycleCategoryPrevious },
                { MapActions.RepeatDestination, navigator.AnnounceCurrent },
                { MapActions.Travel, Travel },
            };
        }

        public void Tick()
        {
            if (!_location.IsOnCampaignMap)
            {
                _timeAnnouncePending = false;
                return;
            }

            if (_reach() == MapKeysReach.Nothing)
            {
                // A focused menu owns the keyboard; Space there is not a time command.
                _timeAnnouncePending = false;
                return;
            }

            // The sentry tracks the portrait popup events — the only writers of the
            // campaign time lock — and heals a leaked lock through the game's own
            // Closed event the moment a time key finds it stuck.
            _sentry.EnsureSubscribed();

            // The game's own time keys: announce the RESULTING state one tick later —
            // including the honest "locked" reason when the game refuses the change
            // (TimeControlMode's setter is gated by TimeControlModeLock).
            if (_timeAnnouncePending)
            {
                _timeAnnouncePending = false;
                _navigator.AnnounceTimeState();
            }

            if (_keys.WentDown(MapActions.Time))
            {
                if (_sentry.TryClearStuckLock())
                {
                    _navigator.AnnounceStuckLockCleared();
                }

                _timeAnnouncePending = true;
            }

            _travel.Act();
        }

        /// <summary>
        /// G travels where the map is the player's. Under a wait the game moves nobody, and G
        /// says its own reason (round 152: a prisoner's).
        /// </summary>
        private void Travel()
        {
            if (_reach() == MapKeysReach.Everything)
            {
                _navigator.TravelToSelected();
            }
            else
            {
                _navigator.SayMapActionRefusal();
            }
        }
    }
}
