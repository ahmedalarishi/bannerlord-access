using System;
using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// What the F key could act on right now (round 87, user design): people within
    /// the game's own talking distance (the busy-from-behind ones included, since
    /// facing them makes them talkable; the too-far ones left out), and every usable
    /// machine — seats, doors, anything with standing points — whose point the game
    /// itself would let the player take this instant (UsableMachine's own vacant-and-
    /// reachable lookup, then the interaction component's gates ObjectHasVacantPosition
    /// and CanUseObject — decompile-verified v1.4.8). Each entry says what F does with
    /// it, from the game's own prompt ("Talk", "Sit"), or why it cannot yet ("busy,
    /// come around to face them"; round 92, the user's ask). Nearest first. Items stay
    /// on P.
    /// </summary>
    internal static class NearbyInteractableSource
    {
        public const float ScanMeters = 3f;

        public static List<NearbyInteractable> Gather(Agent player, Mission mission, float cameraElevation, LogService log)
        {
            var found = new List<NearbyInteractable>();
            string? interactKey = FocusPromptReader.InteractKeyIcon(log);
            GatherPeople(player, mission, cameraElevation, interactKey, log, found);
            GatherMachines(player, mission, interactKey, log, found);
            found.Sort((a, b) => a.Meters.CompareTo(b.Meters));
            return found;
        }

        private static void GatherPeople(
            Agent player, Mission mission, float cameraElevation, string? interactKey, LogService log, List<NearbyInteractable> found)
        {
            foreach (Agent agent in mission.Agents)
            {
                if (agent == null || agent == player || !agent.IsHuman || !agent.IsActive() || agent.IsMount)
                {
                    continue;
                }

                try
                {
                    TalkVerdict verdict = AgentStatusReader.Judge(player, agent, cameraElevation, out float meters);
                    if (verdict != TalkVerdict.Possible && verdict != TalkVerdict.BusyFromBehind)
                    {
                        continue;
                    }

                    string name = string.IsNullOrWhiteSpace(agent.Name) ? "Someone" : agent.Name;
                    bool talkable = verdict == TalkVerdict.Possible;
                    string? action = talkable
                        ? PromptAction(player, agent, interactKey, name, log)
                        : AgentActivityWords.BusyReason;
                    found.Add(new NearbyInteractable(
                        $"agent:{agent.Index}",
                        name,
                        meters,
                        agent,
                        status: AgentActivityWords.StatusBesideAction(AgentStatusReader.DescribeStatus(agent, log), talkable),
                        action: action,
                        isPerson: true,
                        x: agent.Position.x,
                        y: agent.Position.y,
                        z: agent.Position.z));
                }
                catch (Exception exception)
                {
                    log.Error("Judging a person for the interactables ring failed.", exception);
                }
            }
        }

        private static void GatherMachines(
            Agent player, Mission mission, string? interactKey, LogService log, List<NearbyInteractable> found)
        {
            if (mission.Scene == null || !mission.IsMainAgentObjectInteractionEnabled
                || player.IsUsingGameObject || !player.IsAbleToUseMachine())
            {
                return;
            }

            var entities = new List<GameEntity>();
            mission.Scene.GetEntities(ref entities);
            foreach (GameEntity entity in entities)
            {
                UsableMachine? machine = entity.GetFirstScriptOfType<UsableMachine>();
                if (machine == null || machine.IsDisabled)
                {
                    continue;
                }

                Vec3 origin = entity.GetGlobalFrame().origin;
                float meters = origin.Distance(player.Position);
                if (meters > ScanMeters)
                {
                    continue;
                }

                try
                {
                    WeakGameEntity pointEntity = machine.GetValidVacantReachableStandingPointForAgent(player);
                    if (!pointEntity.IsValid)
                    {
                        continue;
                    }

                    UsableMissionObject? point = pointEntity.GetFirstScriptOfType<UsableMissionObject>();
                    if (point == null || !player.ObjectHasVacantPosition(point) || !player.CanUseObject(point))
                    {
                        continue;
                    }

                    // The prompt the game shows for this very point once the crosshair
                    // finds it (the focus picks the vacant reachable point the same way).
                    FocusPromptReader.TryRead(player, point, isInteractable: true, log, out string? identity, out string? action);
                    string name = SceneObjectIdentity.Describe(machine, player, log)
                        ?? FocusPromptComposer.Speech(identity)
                        ?? FocusPromptComposer.Speech(FocusPromptReader.OwnName(machine, player))
                        ?? CamelCase.Split(machine.GetType().Name);
                    found.Add(new NearbyInteractable(
                        $"object:{origin.x:F1}:{origin.y:F1}:{origin.z:F1}",
                        name,
                        meters,
                        point,
                        machine,
                        action: FocusPromptComposer.Action(action, interactKey, name),
                        x: origin.x,
                        y: origin.y,
                        z: origin.z));
                }
                catch (Exception exception)
                {
                    log.Error("Reading a usable object for the interactables ring failed.", exception);
                }
            }
        }

        /// <summary>The game's prompt action for a person ("Talk"); null when it shows none.</summary>
        private static string? PromptAction(Agent player, Agent agent, string? interactKey, string name, LogService log)
        {
            return FocusPromptReader.TryRead(player, agent, isInteractable: true, log, out _, out string? action)
                ? FocusPromptComposer.Action(action, interactKey, name)
                : null;
        }
    }
}
