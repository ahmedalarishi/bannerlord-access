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
    /// and CanUseObject — decompile-verified v1.4.8). Nearest first. Items stay on P.
    /// </summary>
    internal static class NearbyInteractableSource
    {
        public const float ScanMeters = 3f;

        private const string ChairTypeName = "Chair";
        private const string PassageTypeName = "Passage";
        private const string BoardGamePlayerSeatTag = "gambler_player";

        public static List<NearbyInteractable> Gather(Agent player, Mission mission, float cameraElevation, LogService log)
        {
            var found = new List<NearbyInteractable>();
            GatherPeople(player, mission, cameraElevation, log, found);
            GatherMachines(player, mission, log, found);
            found.Sort((a, b) => a.Meters.CompareTo(b.Meters));
            return found;
        }

        private static void GatherPeople(Agent player, Mission mission, float cameraElevation, LogService log, List<NearbyInteractable> found)
        {
            foreach (Agent agent in mission.Agents)
            {
                if (agent == null || agent == player || !agent.IsHuman || !agent.IsActive() || agent.IsMount)
                {
                    continue;
                }

                try
                {
                    AgentStatusReader.TalkVerdict verdict = AgentStatusReader.Judge(player, agent, cameraElevation, out float meters);
                    if (verdict == AgentStatusReader.TalkVerdict.TooFar || verdict == AgentStatusReader.TalkVerdict.Unavailable)
                    {
                        continue;
                    }

                    string name = string.IsNullOrWhiteSpace(agent.Name) ? "Someone" : agent.Name;
                    string? status = AgentStatusReader.DescribeStatus(agent, log);
                    found.Add(new NearbyInteractable(
                        $"agent:{agent.Index}",
                        name,
                        meters,
                        agent,
                        status: status));
                }
                catch (Exception exception)
                {
                    log.Error("Judging a person for the interactables ring failed.", exception);
                }
            }
        }

        private static void GatherMachines(Agent player, Mission mission, LogService log, List<NearbyInteractable> found)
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

                    found.Add(new NearbyInteractable(
                        $"object:{origin.x:F1}:{origin.y:F1}:{origin.z:F1}",
                        DescribeMachine(machine, entity, player, log),
                        meters,
                        point,
                        machine));
                }
                catch (Exception exception)
                {
                    log.Error("Reading a usable object for the interactables ring failed.", exception);
                }
            }
        }

        /// <summary>Seats by the round-77 wording, doors by their destination, anything else by its own description.</summary>
        private static string DescribeMachine(UsableMachine machine, GameEntity entity, Agent player, LogService log)
        {
            string typeName = machine.GetType().Name;
            if (typeName == ChairTypeName)
            {
                return SceneObjectWords.DescribeChair(
                    machine.GetDescriptionText(default, player)?.ToString(),
                    ChairNavTargetSource.HasTagInAncestry(entity, BoardGamePlayerSeatTag),
                    occupiedBy: null,
                    reserved: ChairNavTargetSource.IsReserved(machine));
            }

            if (typeName == PassageTypeName)
            {
                string? door = PassageNavTargetSource.DescribePassage(machine, player, log);
                if (!string.IsNullOrWhiteSpace(door))
                {
                    return door!;
                }
            }

            string? description = machine.GetDescriptionText(default, player)?.ToString();
            return string.IsNullOrWhiteSpace(description) ? CamelCase.Split(typeName) : description!;
        }
    }
}
