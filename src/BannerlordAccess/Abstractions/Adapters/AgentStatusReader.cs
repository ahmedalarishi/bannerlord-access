using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// What a character is doing, and why the game refuses to talk to them (round 79;
    /// the classification moved to the pure TalkRule in round 92). The game's own verdict
    /// is Agent.CanInteractWithAgent (every mission logic's IsThereAgentAction); the rule
    /// it runs for conversations is SandBox MissionConversationLogic.IsThereAgentAction,
    /// decompile-verified v1.5.7, whose inputs are read here: whether the rule applies at
    /// all (not a battle, duel or conversation; a human, active, not an enemy), the
    /// distance, the enforce flags of their current animation (sitting, working at an
    /// animation point) and the 45-degree facing test. The focus system never reports
    /// any of this (it flags every focused person interactable), so the verdict is asked
    /// for here, at focus time and on the F press. The activity comes from the campaign
    /// agent component's navigator (SandBox, reached by name — zero SandBox references)
    /// and the sitting and object-use state of the agent. Never cached.
    /// </summary>
    public static class AgentStatusReader
    {
        /// <summary>anf_enforce_lowerbody | anf_enforce_all | anf_enforce_root_rotation — the game's talk-rule mask.</summary>
        private const ulong EnforcedAnimationMask = 0xB000000000UL;

        private const float FacingRuleDegrees = 45f;

        /// <summary>The game's own verdict for F right now, classified for the spoken explanation.</summary>
        public static TalkVerdict Judge(Agent player, Agent other, float cameraElevation, out float meters)
        {
            meters = other.Position.Distance(player.Position);
            bool ruleApplies = TalkRuleApplies(player, other);
            // The animation and facing reads only for someone the rule covers: the game
            // itself reads them only after its own active-human checks.
            return TalkRule.Classify(
                player.CanInteractWithAgent(other, cameraElevation),
                ruleApplies,
                meters,
                ruleApplies && HasEnforcedAnimation(other),
                ruleApplies && LookDirectionsDiverge(player, other));
        }

        /// <summary>The talk rule's conditions that no walking or turning changes (MissionConversationLogic.IsThereAgentAction).</summary>
        private static bool TalkRuleApplies(Agent player, Agent other)
        {
            MissionMode? mode = Mission.Current?.Mode;
            return other.IsHuman && other.IsActive() && !other.IsEnemyOf(player)
                && mode != MissionMode.Battle && mode != MissionMode.Duel && mode != MissionMode.Conversation;
        }

        /// <summary>Faster than this on the ground counts as moving (meters per second).</summary>
        private const float MovingSpeed = 0.3f;

        /// <summary>
        /// The status a navigation list or a focus announcement carries, decided by
        /// AgentActivityWords.DescribeState (round 89): a specific behavior in words
        /// ("playing a board game", "following"); for the game's generic wander behavior,
        /// the idle one and none, what the body is doing — sitting, doing something at a
        /// scene spot, walking only while moving, else nothing. The field log had read a
        /// seated game host as "walking".
        /// Round 94: what the body does at a spot is read from the game's own animation
        /// (ReadActivity) — "tending the bar", "drinking", "sitting, reading" — and "busy"
        /// stays only for an animation without words, which is logged once so its words
        /// can follow.
        /// Round 95: someone standing at a spot with no animation reads "standing" (the
        /// field log's Tavern Maid), someone taking a seat "sitting down"; characters
        /// acting together at linked spots name each other ("talking with Townswoman");
        /// a seat that is not a plain chair is named ("sitting on a log").
        /// </summary>
        public static string? DescribeStatus(Agent agent, LogService log)
        {
            bool sitting = agent.IsSitting();
            bool usingObject = agent.IsUsingGameObject;
            bool moving = agent.Velocity.AsVec2.Length > MovingSpeed;
            string? activity = sitting || usingObject ? ReadActivity(agent, sitting, log) : null;
            object? behavior = ActiveBehavior(agent, log);
            return AgentActivityWords.DescribeState(
                behavior?.GetType().Name, sitting, usingObject, moving, activity,
                sitting ? ReadSeat(agent, log) : SeatKind.Seat,
                BehaviorWords(behavior, log));
        }

        /// <summary>
        /// Words for a behavior whose target the game holds (round 96, the user's ask: a
        /// companion read "following"; whom?). FollowAgentBehavior keeps the agent it
        /// follows in the private _selectedAgent; EscortAgentBehavior exposes the agent it
        /// leads and the agent it leads them to (EscortedAgent, TargetAgent) — SandBox,
        /// decompile-verified v1.5.7, read by name. The player reads "you". Null for any
        /// other behavior: the bare word stands.
        /// </summary>
        private static string? BehaviorWords(object? behavior, LogService log)
        {
            switch (behavior?.GetType().Name)
            {
                case "FollowAgentBehavior":
                    if (!ReflectionAccess.TryReadInheritedField(behavior, "_selectedAgent", out object? followed))
                    {
                        LogOnce("FollowAgentBehavior has no _selectedAgent field: whom a follower follows is not named.", log);
                        return null;
                    }

                    return AgentActivityWords.Following(NameOf(followed as Agent));
                case "EscortAgentBehavior":
                    return AgentActivityWords.Leading(
                        NameOf(ReflectionAccess.ReadProperty<object>(behavior, "EscortedAgent", log) as Agent),
                        NameOf(ReflectionAccess.ReadProperty<object>(behavior, "TargetAgent", log) as Agent));
                default:
                    return null;
            }
        }

        /// <summary>The spoken name of a character another one acts toward: "you" for the player, null when there is none.</summary>
        private static string? NameOf(Agent? agent)
        {
            if (agent == null)
            {
                return null;
            }

            return agent.IsMainAgent ? SceneObjectWords.You : (string.IsNullOrWhiteSpace(agent.Name) ? null : agent.Name);
        }

        /// <summary>
        /// How a seated character sits: the seat's own kind where the game's Chair is not
        /// a plain chair (ChairType Log, Sofa or Ground, SandBox, read by name), else the
        /// game's action type: a seat, the floor, a throne.
        /// </summary>
        private static SeatKind ReadSeat(Agent agent, LogService log)
        {
            UsableMachine? machine = SceneObjectIdentity.MachineOf(agent.CurrentlyUsedGameObject);
            if (machine != null && SceneObjectIdentity.IsChair(machine))
            {
                switch (ReflectionAccess.ReadProperty<object>(machine, "ChairType", log)?.ToString())
                {
                    case "Log":
                        return SeatKind.Log;
                    case "Sofa":
                        return SeatKind.Sofa;
                    case "Ground":
                        return SeatKind.Ground;
                }
            }

            switch (agent.GetCurrentActionType(0))
            {
                case Agent.ActionCodeType.SitOnTheFloor:
                    return SeatKind.Floor;
                case Agent.ActionCodeType.SitOnAThrone:
                    return SeatKind.Throne;
                default:
                    return SeatKind.Seat;
            }
        }

        /// <summary>
        /// What the character is doing at a scene spot, in words, or null (round 94). The
        /// animation actually playing is asked first (Agent.GetCurrentAction(0).GetName():
        /// it is the joint animation while characters at linked spots talk or argue). Plain
        /// sitting or standing, a transition into or out of the spot, and an unknown
        /// animation ask the spot itself: the animation it is for (AnimationPoint
        /// .LoopStartAction) and the items it puts in the hands (RightHandItem,
        /// LeftHandItem) — SandBox, decompile-verified v1.5.7, reached by name. The pure
        /// AnimationActivityWords.DescribeAtSpot decides (round 95: standing at a spot with
        /// no animation, sitting down at a seat), and characters acting together at linked
        /// spots name each other (Partners). A standing character whose animation and spot
        /// both have no words is logged once.
        /// </summary>
        private static string? ReadActivity(Agent agent, bool sitting, LogService log)
        {
            try
            {
                string current = agent.GetCurrentAction(0).GetName();
                UsableMissionObject? used = agent.CurrentlyUsedGameObject;
                if (used == null || !IsAnimationPoint(used))
                {
                    return AnimationActivityWords.Describe(current);
                }

                string loop = ReflectionAccess.ReadProperty<string>(used, "LoopStartAction", log) ?? string.Empty;
                string right = ReflectionAccess.ReadProperty<string>(used, "RightHandItem", log) ?? string.Empty;
                string left = ReflectionAccess.ReadProperty<string>(used, "LeftHandItem", log) ?? string.Empty;
                string? words = AnimationActivityWords.DescribeAtSpot(
                    current, loop, right, left, sitting, seatSpot: used.GetType().Name == ChairUsePointTypeName);
                if (words == null && !sitting)
                {
                    LogOnce(
                        $"Character '{agent.Name}' has no words for what they do: playing '{current}' at a "
                        + $"{used.GetType().Name} (spot animation '{loop}', right hand '{right}', left hand '{left}').",
                        log);
                }

                return AnimationActivityWords.WithPartners(words, Partners(used, log));
            }
            catch (Exception exception)
            {
                LogOnce($"Reading a character's animation failed: {exception.GetType().Name}: {exception.Message}", log);
                return null;
            }
        }

        private const string ChairUsePointTypeName = "ChairUsePoint";

        /// <summary>The pair state in which a spot plays its joint animation (AnimationPoint.PairState.Pair).</summary>
        private const string PairStateActive = "Pair";

        /// <summary>
        /// The characters this spot's user is acting together with right now (round 95):
        /// while a spot's pair state is Pair it plays its joint animation, and the game's
        /// own GetPairEntityUsers lists who is at the linked spots (AnimationPoint,
        /// SandBox, decompile-verified v1.5.7; both private, read up the hierarchy since a
        /// chair's spot is a subclass). The player reads "you". Empty when the spot is
        /// not paired right now, or when the game's members are gone (logged once).
        /// </summary>
        private static IReadOnlyList<string> Partners(UsableMissionObject spot, LogService log)
        {
            if (!ReflectionAccess.TryReadInheritedField(spot, "_pairState", out object? state))
            {
                LogOnce("AnimationPoint has no _pairState field: partners at linked spots are not named.", log);
                return Array.Empty<string>();
            }

            if (state?.ToString() != PairStateActive)
            {
                return Array.Empty<string>();
            }

            if (!ReflectionAccess.TryInvokeInheritedFunction(spot, "GetPairEntityUsers", log, out object? users)
                || !(users is System.Collections.IEnumerable agents))
            {
                LogOnce("AnimationPoint.GetPairEntityUsers is not readable: partners at linked spots are not named.", log);
                return Array.Empty<string>();
            }

            var names = new List<string>();
            foreach (object? entry in agents)
            {
                if (entry is Agent partner)
                {
                    names.Add(partner.IsMainAgent ? SceneObjectWords.You
                        : string.IsNullOrWhiteSpace(partner.Name) ? "someone" : partner.Name);
                }
            }

            return names;
        }

        /// <summary>True for SandBox's AnimationPoint and its chair and music variants (matched by name: zero SandBox references).</summary>
        private static bool IsAnimationPoint(object used)
        {
            for (Type? type = used.GetType(); type != null; type = type.BaseType)
            {
                if (type.Name == "AnimationPoint")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The campaign agent component's active navigator behavior; null when absent.</summary>
        private static object? ActiveBehavior(Agent agent, LogService log)
        {
            try
            {
                foreach (AgentComponent component in agent.Components)
                {
                    if (component.GetType().Name != "CampaignAgentComponent")
                    {
                        continue;
                    }

                    object? navigator = ReflectionAccess.ReadProperty<object>(component, "AgentNavigator", log);
                    object? behavior = navigator == null
                        ? null
                        : ReflectionAccess.InvokeParameterlessFunction(navigator, "GetActiveBehavior", log);
                    string? name = behavior?.GetType().Name;
                    if (name != null && name != "IdleAgentBehavior" && name != "WalkingBehavior"
                        && AgentActivityWords.Describe(name) == null)
                    {
                        LogOnce($"Character '{agent.Name}' has an unworded behavior: {name}.", log);
                    }

                    return behavior;
                }

                return null;
            }
            catch (Exception exception)
            {
                log.Error("Reading a character's activity failed.", exception);
                return null;
            }
        }

        public static bool HasEnforcedAnimation(Agent agent)
        {
            return ((ulong)agent.GetCurrentAnimationFlag(0) & EnforcedAnimationMask) != 0;
        }

        /// <summary>The game's facing test: true when the two look directions differ by more than 45 degrees.</summary>
        public static bool LookDirectionsDiverge(Agent player, Agent other)
        {
            Vec2 playerLook = player.LookDirection.AsVec2;
            Vec2 otherLook = other.LookDirection.AsVec2;
            return Math.Abs(playerLook.AngleBetween(otherLook) * (180f / (float)Math.PI)) > FacingRuleDegrees;
        }

        /// <summary>
        /// Each distinct diagnostic line once per session (round 90: re-logged on every
        /// half-second status read, the "is using" line filled 26,323 of 27,732 lines of
        /// one session's log and pushed the session before it out of rotation). Capped so
        /// a long session cannot grow it without bound.
        /// </summary>
        private static readonly System.Collections.Generic.HashSet<string> LoggedLines =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        private const int LoggedLinesCap = 512;

        private static void LogOnce(string line, LogService log)
        {
            if (LoggedLines.Count >= LoggedLinesCap || !LoggedLines.Add(line))
            {
                return;
            }

            log.Debug(line);
        }
    }
}
