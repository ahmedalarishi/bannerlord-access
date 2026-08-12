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
            // Ctrl+O: review objectives/hints on demand — works everywhere, including
            // missions where no navigation context exists (modifier combo per keybind
            // convention; O is unbound with Ctrl held in the game's key categories).
            bool ctrlHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftControl)
                            || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightControl);
            if (ctrlHeld && TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.O))
            {
                _coordinator.AnnounceOverlays();
                return;
            }

            // Full-screen story notifications are modal and sit above everything, but never
            // own a context (their host loads once at boot) — a showing one gets Enter
            // first, regardless of what else is on the stack (the game wants a mouse click).
            if ((TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Enter)
                    || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.NumpadEnter))
                && _coordinator.TryActivateModalOverlay())
            {
                return;
            }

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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Home))
            {
                // Jump to the screen's text above the first item (re-listen to the
                // title/question/article); Down from there enters the list at item one.
                _coordinator.FocusHeader();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.End))
            {
                _coordinator.FocusLast();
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
                // Conversations reserve Space as the game's continue key.
                if (!_coordinator.BareSpaceActivationSuppressed)
                {
                    _coordinator.ActivateCurrentItem();
                }
            }
            else if (TryGetPressedDigit(out int digit))
            {
                _coordinator.ActivateItemAtPosition(digit);
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Enter)
                     || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.NumpadEnter))
            {
                _coordinator.Activate();
            }
        }

        private static bool TryGetPressedDigit(out int digit)
        {
            InputKey[] digitKeys =
            {
                InputKey.D1, InputKey.D2, InputKey.D3, InputKey.D4, InputKey.D5,
                InputKey.D6, InputKey.D7, InputKey.D8, InputKey.D9,
            };
            for (int i = 0; i < digitKeys.Length; i++)
            {
                if (TaleWorlds.InputSystem.Input.IsKeyPressed(digitKeys[i]))
                {
                    digit = i + 1;
                    return true;
                }
            }

            digit = 0;
            return false;
        }
    }
}
