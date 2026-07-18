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

        public MapTravelHotkeys(MapTravelNavigator navigator, Func<bool> narrationContextActive)
        {
            _navigator = navigator;
            _narrationContextActive = narrationContextActive;
        }

        public void Tick()
        {
            if (ScreenManager.TopScreen?.GetType().FullName != MapStatusHotkeys.MapScreenTypeFullName)
            {
                return;
            }

            if (_narrationContextActive())
            {
                return;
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
