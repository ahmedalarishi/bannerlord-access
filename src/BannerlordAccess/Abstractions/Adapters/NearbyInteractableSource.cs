using System;
using System.Collections.Generic;
using System.Linq;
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
    /// and CanUseObject — decompile-verified v1.4.8), and the things to use that belong to
    /// no machine (LoneUsePoints). Each entry says what F does with
    /// it, from the game's own prompt ("Talk", "Sit"), or why it cannot yet ("busy,
    /// come around to face them"; round 92, the user's ask). Nearest first. Items stay
    /// on P.
    /// Round 95 (the user's ask): while the player uses something, the thing itself
    /// leads the list with the game's own word for leaving it (a seat's "Get Up");
    /// a riderless horse within the game's reach is offered with "Mount" (or the game's
    /// reason, "Riding Skill Not Adequate To Mount"), and the player's own horse with
    /// "Dismount" once it stands still, the game's own condition.
    /// </summary>
    internal static class NearbyInteractableSource
    {
        public const float ScanMeters = 3f;

        /// <summary>The words for a horse that must stand still before its rider can get off.</summary>
        public const string StopToDismount = "stop to dismount";

        /// <summary>
        /// A riderless horse this close is "nearby" even while the game's reach of 1.75
        /// meters from its middle is not met; it is listed with the reason (round 97).
        /// </summary>
        public const float MountNearMissMeters = 3f;

        /// <summary>
        /// The camera elevation the game's own prompt passes when it judges an agent
        /// (MissionFocusableObjectInformationProvider.CanInteractWithAgent): low enough to
        /// pass the look-down test a rider's dismount has, which the list's choice stands
        /// in for.
        /// </summary>
        private const float AnyCameraElevation = -1000f;

        public static List<NearbyInteractable> Gather(Agent player, Mission mission, float cameraElevation, LogService log)
        {
            var found = new List<NearbyInteractable>();
            string? interactKey = FocusPromptReader.InteractKeyIcon(log);
            GatherPeople(player, mission, cameraElevation, interactKey, log, found);
            GatherMounts(player, mission, cameraElevation, interactKey, log, found);
            GatherCurrentUse(player, interactKey, log, found);
            if (CanUseThings(player, mission))
            {
                GatherMachines(player, mission, interactKey, log, found);
                found.AddRange(LoneUsePoints.Gather(player, mission, log).Where(thing => thing.Meters <= ScanMeters));
            }

            found.Sort((a, b) => a.Meters.CompareTo(b.Meters));
            return found;
        }

        /// <summary>
        /// Whether the game lets the player use any thing at all at this moment, before it looks at
        /// the one in focus (MissionMainAgentInteractionComponent.FocusTick, v1.5.7).
        /// </summary>
        private static bool CanUseThings(Agent player, Mission mission)
        {
            return mission.IsMainAgentObjectInteractionEnabled && !player.IsUsingGameObject && player.IsAbleToUseMachine();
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
                        AgentId.Of(agent.Index),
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
            if (mission.Scene == null)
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
                        ?? FocusPromptComposer.Speech(FocusPromptReader.OwnName(machine, player, log))
                        ?? CamelCase.Split(machine.GetType().Name);
                    found.Add(new NearbyInteractable(
                        SceneObjectIdentity.IdOf("object", machine, origin),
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

        /// <summary>
        /// The thing the player is using right now, with the game's own word for leaving
        /// it: a seat reads "Get Up" once the player is fully seated (Chair
        /// .GetActionTextForStandingPoint, decompile-verified v1.5.7; before that it still
        /// reads "Sit", so the entry waits). F with it chosen is the game's own stand-up
        /// (FocusStateCheckTick stops the use whenever the focus is not a person). A thing
        /// the game gives no leaving word for is not listed.
        /// </summary>
        private static void GatherCurrentUse(Agent player, string? interactKey, LogService log, List<NearbyInteractable> found)
        {
            UsableMissionObject? used = player.CurrentlyUsedGameObject;
            if (used == null || used is SpawnedItemEntity)
            {
                return;
            }

            try
            {
                UsableMachine? machine = SceneObjectIdentity.MachineOf(used);
                if (machine != null && SceneObjectIdentity.IsChair(machine) && !player.IsSitting())
                {
                    return;
                }

                FocusPromptReader.TryRead(player, used, isInteractable: true, log, out string? identity, out string? action);
                string name = (machine == null ? null : SceneObjectIdentity.Describe(machine, player, log, withOccupancy: false))
                    ?? FocusPromptComposer.Speech(identity)
                    ?? FocusPromptComposer.Speech(FocusPromptReader.OwnName(used, player, log))
                    ?? CamelCase.Split(used.GetType().Name);
                string? leave = FocusPromptComposer.Action(action, interactKey, name);
                if (leave == null)
                {
                    return;
                }

                Vec3 origin = used.GameEntity.GetGlobalFrame().origin;
                found.Add(new NearbyInteractable(
                    NearbyInteractable.CurrentUseId,
                    name,
                    0f,
                    used,
                    machine,
                    action: leave,
                    x: origin.x,
                    y: origin.y,
                    z: origin.z,
                    isCurrentUse: true));
            }
            catch (Exception exception)
            {
                log.Error("Reading the object in use for the interactables ring failed.", exception);
            }
        }

        /// <summary>
        /// Horses (round 95; mounting had never been addressed). On foot: every riderless
        /// mount the game itself would let the player mount this instant
        /// (Agent.CanInteractWithAgent: within 1.75 meters, the player not in the middle
        /// of an action, the mount not rearing), with the game's prompt: "Mount", or its
        /// reason when the rider's skill is too low, which F then repeats instead of
        /// acting. Mounted: the player's own mount, with "Dismount" when the game would
        /// let them (standing still; the look-down the crosshair needs is what the
        /// list's choice replaces), else "stop to dismount". F acts through the game's
        /// own handler (Agent.OnUse to Mission.OnAgentInteraction to Agent.Mount, which
        /// mounts or dismounts; decompile-verified v1.5.7).
        /// </summary>
        private static void GatherMounts(
            Agent player, Mission mission, float cameraElevation, string? interactKey, LogService log, List<NearbyInteractable> found)
        {
            try
            {
                Agent? ownMount = player.MountAgent;
                if (ownMount != null)
                {
                    string ownName = MountName(ownMount);
                    bool canDismount = player.CanInteractWithAgent(ownMount, AnyCameraElevation);
                    found.Add(new NearbyInteractable(
                        AgentId.Of(ownMount.Index),
                        ownName,
                        0f,
                        ownMount,
                        action: canDismount ? PromptAction(player, ownMount, interactKey, ownName, log) : StopToDismount,
                        x: ownMount.Position.x,
                        y: ownMount.Position.y,
                        z: ownMount.Position.z,
                        refusal: canDismount ? null : $"{char.ToUpperInvariant(StopToDismount[0])}{StopToDismount.Substring(1)}."));
                    return;
                }

                foreach (Agent agent in mission.Agents)
                {
                    if (agent == null || !agent.IsMount || !agent.IsActive() || agent.RiderAgent != null)
                    {
                        continue;
                    }

                    string name = MountName(agent);
                    if (!player.CanInteractWithAgent(agent, cameraElevation))
                    {
                        // Close, and still out of the game's reach of 1.75 meters from its
                        // middle: a player can stand against a horse's head and be there
                        // (round 97, from the field: beside a Rouncey, the list was empty
                        // and F said nothing useful). It is named with the reason, which
                        // F repeats in full, and it mounts from the same choice once the
                        // player has stepped to its side.
                        float away = agent.Position.Distance(player.Position);
                        if (away <= MountNearMissMeters && !player.CanReachAgent(agent))
                        {
                            found.Add(new NearbyInteractable(
                                AgentId.Of(agent.Index),
                                name,
                                away,
                                agent,
                                action: AgentActivityWords.TooFarToMountNote,
                                x: agent.Position.x,
                                y: agent.Position.y,
                                z: agent.Position.z,
                                refusal: AgentActivityWords.TooFarToMount(name, away)));
                        }

                        continue;
                    }

                    FocusPromptReader.TryRead(player, agent, isInteractable: true, log, out _, out string? action);
                    bool offered = FocusPromptComposer.OffersAction(action, interactKey);
                    found.Add(new NearbyInteractable(
                        AgentId.Of(agent.Index),
                        name,
                        agent.Position.Distance(player.Position),
                        agent,
                        action: FocusPromptComposer.Action(action, interactKey, name),
                        x: agent.Position.x,
                        y: agent.Position.y,
                        z: agent.Position.z,
                        refusal: offered ? null : FocusPromptComposer.Refusal(name, action, interactKey)));
                }
            }
            catch (Exception exception)
            {
                log.Error("Reading the mounts for the interactables ring failed.", exception);
            }
        }

        private static string MountName(Agent mount) => string.IsNullOrWhiteSpace(mount.Name) ? "Mount" : mount.Name;

        /// <summary>The game's prompt action for a person ("Talk"); null when it shows none.</summary>
        private static string? PromptAction(Agent player, Agent agent, string? interactKey, string name, LogService log)
        {
            return FocusPromptReader.TryRead(player, agent, isInteractable: true, log, out _, out string? action)
                ? FocusPromptComposer.Action(action, interactKey, name)
                : null;
        }
    }
}
