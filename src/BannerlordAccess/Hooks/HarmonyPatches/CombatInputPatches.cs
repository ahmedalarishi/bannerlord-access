using System;
using HarmonyLib;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Keyboard combat, the user's layout, two equivalent clusters: letters J = left
    /// swing, L = right swing, I = overhead, K = thrust, H = block — and the numpad
    /// mirror Numpad7/9/8/5 with Numpad0 = block (spatially: left key left of the
    /// overhead key, right key right of it, thrust below center, block under the
    /// thumb). Numpad1-4 stay the game's own weapon-slot keys and NumpadPlus/Minus its
    /// camera zoom (decompile-verified: CombatHotKeyCategory), which is why the attack
    /// row sits on 7/8/9 — Numpad4 as "swing left" would also switch weapons. The
    /// numpad requires NumLock ON; with it off, NVDA's own hook consumes those keys.
    /// Hold an attack key to keep attacking; with a ranged weapon, holding draws and
    /// releasing fires.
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
                // context is up; combat keys stay quiet there, and a horse's turn ends.
                if (SubModule.Coordinator?.HasFocusedNavigation == true)
                {
                    RiderSteering.Reset();
                    return;
                }

                // The path key's turn of a ridden horse (round 107): held here, after the
                // game has built the rider's input for this frame.
                RiderSteering.Apply(agent);

                Agent.MovementControlFlag flags = Agent.MovementControlFlag.None;
                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.J)
                    || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Numpad7))
                {
                    flags |= Agent.MovementControlFlag.AttackLeft;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.L)
                    || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Numpad9))
                {
                    flags |= Agent.MovementControlFlag.AttackRight;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.I)
                    || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Numpad8))
                {
                    flags |= Agent.MovementControlFlag.AttackUp;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.K)
                    || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Numpad5))
                {
                    flags |= Agent.MovementControlFlag.AttackDown;
                }

                if (TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.H)
                    || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.Numpad0))
                {
                    flags |= ComputeDefendFlag(agent);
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

        /// <summary>
        /// Exact mirror of the controller's own defend branch: with the game's
        /// "Control Block Direction" option set to Auto (config value 2), the auto-block
        /// model picks the direction matching the incoming attack (and, like the game,
        /// no direction means no block); any other setting uses the agent's current
        /// defend direction. Numeric mapping is verbatim from the decompiled controller.
        /// </summary>
        private static Agent.MovementControlFlag ComputeDefendFlag(Agent agent)
        {
            try
            {
                if (ManagedOptions.GetConfig((ManagedOptions.ManagedOptionsType)2) == 2f
                    && MissionGameModels.Current?.AutoBlockModel != null
                    && Mission.Current != null)
                {
                    var blockDirection = MissionGameModels.Current.AutoBlockModel.GetBlockDirection(Mission.Current);
                    switch ((int)blockDirection)
                    {
                        case 2: return Agent.MovementControlFlag.DefendRight;
                        case 3: return Agent.MovementControlFlag.DefendLeft;
                        case 0: return Agent.MovementControlFlag.DefendUp;
                        case 1: return Agent.MovementControlFlag.DefendDown;
                        default: return Agent.MovementControlFlag.None;
                    }
                }

                return agent.GetDefendMovementFlag();
            }
            catch (Exception exception)
            {
                if (!_failureLogged)
                {
                    _failureLogged = true; // runs every frame; log once
                    SubModule.Log.Error("Auto-block computation failed (further failures suppressed).", exception);
                }

                return Agent.MovementControlFlag.None;
            }
        }
    }
}
