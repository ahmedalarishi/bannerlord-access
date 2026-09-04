using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Keyboard travel keys, active only on the campaign map and quiet while any narration
    /// context (menu, dialog) is up. Brackets cycle destinations, Shift+brackets switch
    /// categories, M repeats the selection, G travels, Shift+G stops the party. All base
    /// keys verified unbound in MapHotKeyCategory. Keys, location, and the lock sentry
    /// come through seams, so the table runs under the offline tests.
    /// </summary>
    public sealed class MapTravelHotkeys
    {
        private readonly MapTravelNavigator _navigator;
        private readonly Func<bool> _narrationContextActive;
        private readonly IInputSource _input;
        private readonly IGameLocation _location;
        private readonly IStuckLockSentry _sentry;
        private bool _timeAnnouncePending;

        public MapTravelHotkeys(
            MapTravelNavigator navigator, Func<bool> narrationContextActive,
            IInputSource input, IGameLocation location, IStuckLockSentry sentry)
        {
            _navigator = navigator;
            _narrationContextActive = narrationContextActive;
            _input = input;
            _location = location;
            _sentry = sentry;
        }

        public void Tick()
        {
            if (!_location.IsOnCampaignMap)
            {
                _timeAnnouncePending = false;
                return;
            }

            if (_narrationContextActive())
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

            if (_input.IsKeyPressed(Key.Space)
                || _input.IsKeyPressed(Key.D1)
                || _input.IsKeyPressed(Key.D2)
                || _input.IsKeyPressed(Key.D3))
            {
                if (_sentry.TryClearStuckLock())
                {
                    _navigator.AnnounceStuckLockCleared();
                }

                _timeAnnouncePending = true;
            }

            bool shiftHeld = _input.IsKeyDown(Key.LeftShift) || _input.IsKeyDown(Key.RightShift);

            if (_input.IsKeyPressed(Key.CloseBraces))
            {
                if (shiftHeld)
                {
                    _navigator.CycleCategoryNext();
                }
                else
                {
                    _navigator.CycleNext();
                }
            }
            else if (_input.IsKeyPressed(Key.OpenBraces))
            {
                if (shiftHeld)
                {
                    _navigator.CycleCategoryPrevious();
                }
                else
                {
                    _navigator.CyclePrevious();
                }
            }
            else if (_input.IsKeyPressed(Key.M))
            {
                _navigator.AnnounceCurrent();
            }
            else if (_input.IsKeyPressed(Key.G))
            {
                if (shiftHeld)
                {
                    _navigator.StopParty();
                }
                else
                {
                    _navigator.TravelToSelected();
                }
            }
        }
    }
}
