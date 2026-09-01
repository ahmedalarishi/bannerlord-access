using System;
using BannerlordAccess.Narration;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Keyboard travel keys, active only on the campaign map and quiet while any narration
    /// context (menu, dialog) is up. Brackets cycle destinations, Shift+brackets switch
    /// categories, M repeats the selection, G travels, Shift+G stops the party. All base
    /// keys verified unbound in MapHotKeyCategory.
    /// </summary>
    public sealed class MapTravelHotkeys
    {
        private readonly MapTravelNavigator _navigator;
        private readonly Func<bool> _narrationContextActive;
        private readonly Services.LogService _log;
        private bool _timeAnnouncePending;

        public MapTravelHotkeys(
            MapTravelNavigator navigator, Func<bool> narrationContextActive, Services.LogService log)
        {
            _navigator = navigator;
            _narrationContextActive = narrationContextActive;
            _log = log;
        }

        public void Tick()
        {
            if (ScreenManager.TopScreen?.GetType().FullName != MapStatusHotkeys.MapScreenTypeFullName)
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
            Hooks.PortraitLockSentry.EnsureSubscribed(_log);

            // The game's own time keys: announce the RESULTING state one tick later —
            // including the honest "locked" reason when the game refuses the change
            // (TimeControlMode's setter is gated by TimeControlModeLock).
            if (_timeAnnouncePending)
            {
                _timeAnnouncePending = false;
                _navigator.AnnounceTimeState();
            }

            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Space)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.D1)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.D2)
                || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.D3))
            {
                if (Hooks.PortraitLockSentry.TryClearStuckLock())
                {
                    _navigator.AnnounceStuckLockCleared();
                }

                _timeAnnouncePending = true;
            }

            bool shiftHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftShift)
                || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightShift);

            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.CloseBraces))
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.OpenBraces))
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.M))
            {
                _navigator.AnnounceCurrent();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.G))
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
