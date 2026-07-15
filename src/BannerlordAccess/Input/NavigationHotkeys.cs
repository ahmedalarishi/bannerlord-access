using BannerlordAccess.Narration;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Frame-polled keyboard navigation: Up/Down move through the active screen's items,
    /// Enter activates. Bannerlord's own menus are mouse-first, so these keys are free at
    /// the screens we narrate; collisions get documented here as they are discovered.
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Enter)
                     || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.NumpadEnter))
            {
                _coordinator.Activate();
            }
        }
    }
}
