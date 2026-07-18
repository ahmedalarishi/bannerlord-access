using System;
using HarmonyLib;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Keyboard combat, the user's layout: J = left swing, L = right swing, I = overhead,
    /// K = thrust, H = block (the game's own current/auto defend direction). Hold an attack
    /// key to keep attacking; with a ranged weapon, holding draws and releasing fires.
    ///
    /// The controller clears and rebuilds Agent.MovementFlags from mouse/key input every
    /// tick inside its OnPreMissionTick (ControlTick — decompile-verified), and that input
    /// path has no event or MVVM surface, so a narrowly scoped postfix OR is the one
    /// reliable injection point (per the project's Harmony rules).
    /// </summary>
    [HarmonyPatch(typeof(MissionMainAgentController), nameof(MissionMainAgentController.OnPreMissionTick))]
    internal static class CombatInputPatches
    {
        private static bool _failureLogged;

        private static void Postfix()
        {
            try
            {
                Agent? agent = Agent.Main;
                if (agent == null || !agent.IsActive())
                {
                    return;
                }

                // Menus, dialogs, and conversations own the keyboard while a narration
                // context is up; combat keys stay quiet there.
                if (SubModule.Coordinator?.HasActiveNavigation == true)
                {
                    return;
                }

                Agent.MovementControlFlag flags = Agent.MovementControlFlag.None;
                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.J))
                {
                    flags |= Agent.MovementControlFlag.AttackLeft;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.L))
                {
                    flags |= Agent.MovementControlFlag.AttackRight;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.I))
                {
                    flags |= Agent.MovementControlFlag.AttackUp;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.K))
                {
                    flags |= Agent.MovementControlFlag.AttackDown;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.H))
                {
                    flags |= agent.GetDefendMovementFlag();
                }

                if (flags != Agent.MovementControlFlag.None)
                {
                    agent.MovementFlags |= flags;
                }
            }
            catch (Exception exception)
            {
                if (!_failureLogged)
                {
                    _failureLogged = true; // runs every frame; log once
                    SubModule.Log.Error("Combat key injection failed (further failures suppressed).", exception);
                }
            }
        }
    }
}
