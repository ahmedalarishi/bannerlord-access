using BannerlordAccess.Narration;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Frame-polled keyboard navigation: Up/Down move through the active screen's items,
    /// Enter activates, Left/Right adjust the focused option's value, and Tab/Shift+Tab
    /// switch option categories (mirrors Civ V Access, per user preference). Bannerlord's
    /// own menus are mouse-first, so these keys are free at the screens we narrate;
    /// collisions get documented here as they are discovered.
    /// </summary>
    public sealed class NavigationHotkeys
    {
        private readonly NarrationCoordinator _coordinator;

        public NavigationHotkeys(NarrationCoordinator coordinator)
        {
            _coordinator = coordinator;
        }

        public void Tick()
        {
            if (!_coordinator.HasActiveNavigation)
            {
                return;
            }

            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Down))
            {
                _coordinator.MoveNext();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Up))
            {
                _coordinator.MovePrevious();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Left))
            {
                _coordinator.AdjustCurrent(-1);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Right))
            {
                _coordinator.AdjustCurrent(+1);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Tab))
            {
                bool shiftHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftShift)
                                 || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightShift);
                if (shiftHeld)
                {
                    _coordinator.PreviousTab();
                }
                else
                {
                    _coordinator.NextTab();
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Space))
            {
                _coordinator.ActivateCurrentItem();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Enter)
                     || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.NumpadEnter))
            {
                _coordinator.Activate();
            }
        }
    }
}
