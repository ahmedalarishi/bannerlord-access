using System;
using BannerlordAccess.Input;
using HarmonyLib;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Keyboard combat: the fight's keys, read by their table (Input/CombatHotkeys, round
    /// 135), handed to the game as the moves of the player's character. Hold an attack key
    /// to keep attacking; with a ranged weapon, holding draws and releasing fires.
    ///
    /// The controller clears and rebuilds Agent.MovementFlags from mouse/key input every
    /// tick inside its OnPreMissionTick (ControlTick — decompile-verified), and that input
    /// path has no event or MVVM surface, so a narrowly scoped postfix OR is the one
    /// reliable injection point (per the project's Harmony rules).
    /// </summary>
    [HarmonyPatch(typeof(MissionMainAgentController), nameof(MissionMainAgentController.OnPreMissionTick))]
    internal static class CombatInputPatches
    {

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
                RiderSteering? steering = Mission.Current?.GetMissionBehavior<AccessMissionBehavior>()?.Steering;
                if (PatchContext.Coordinator?.HasFocusedNavigation == true)
                {
                    steering?.Reset();
                    return;
                }

                // The path key's turn of a ridden horse (round 107): held here, after the
                // game has built the rider's input for this frame.
                steering?.Apply(agent);

                CombatKeys held = CombatHotkeys.Held(PatchContext.Input);
                Agent.MovementControlFlag flags = Agent.MovementControlFlag.None;
                if ((held & CombatKeys.SwingLeft) != 0)
                {
                    flags |= Agent.MovementControlFlag.AttackLeft;
                }

                if ((held & CombatKeys.SwingRight) != 0)
                {
                    flags |= Agent.MovementControlFlag.AttackRight;
                }

                if ((held & CombatKeys.Overhead) != 0)
                {
                    flags |= Agent.MovementControlFlag.AttackUp;
                }

                if ((held & CombatKeys.Thrust) != 0)
                {
                    flags |= Agent.MovementControlFlag.AttackDown;
                }

                if ((held & CombatKeys.Block) != 0)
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
                // This runs every frame.
                PatchContext.Log.ErrorOnce("Combat key injection failed (further failures suppressed).", exception);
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
                // This runs every frame.
                PatchContext.Log.ErrorOnce("Auto-block computation failed (further failures suppressed).", exception);

                return Agent.MovementControlFlag.None;
            }
        }
    }
}
