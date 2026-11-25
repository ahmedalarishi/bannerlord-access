using System;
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
        /// the idle one and none, what the body is doing — sitting, busy at a scene object
        /// (cooking, sweeping — the game gives the point no words; the animation and held
        /// items are logged so wording can follow the field), walking only while moving,
        /// else nothing. The field log had read a seated game host as "walking".
        /// </summary>
        public static string? DescribeStatus(Agent agent, LogService log)
        {
            bool sitting = agent.IsSitting();
            bool usingObject = agent.IsUsingGameObject;
            bool moving = agent.Velocity.AsVec2.Length > MovingSpeed;
            string? state = AgentActivityWords.DescribeState(ActiveBehaviorName(agent, log), sitting, usingObject, moving);
            if (state == "busy" && !sitting && usingObject)
            {
                LogUsedObject(agent, log);
            }

            return state;
        }

        /// <summary>The type name of the campaign agent component's active navigator behavior; null when absent.</summary>
        private static string? ActiveBehaviorName(Agent agent, LogService log)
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
                        log.Debug($"Character '{agent.Name}' has an unworded behavior: {name}.");
                    }

                    return name;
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
        /// Each distinct "is using" line once per session (round 90: re-logged on every
        /// half-second status read, it filled 26,323 of 27,732 lines of one session's log
        /// and pushed the session before it out of rotation). Capped so a long session
        /// cannot grow it without bound.
        /// </summary>
        private static readonly System.Collections.Generic.HashSet<string> LoggedUses =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        private const int LoggedUsesCap = 512;

        private static void LogUsedObject(Agent agent, LogService log)
        {
            UsableMissionObject? used = agent.CurrentlyUsedGameObject;
            if (used == null)
            {
                return;
            }

            string kind = used.GetType().Name;
            string loop = ReflectionAccess.ReadProperty<string>(used, "LoopStartAction", log) ?? string.Empty;
            string right = ReflectionAccess.ReadProperty<string>(used, "RightHandItem", log) ?? string.Empty;
            string left = ReflectionAccess.ReadProperty<string>(used, "LeftHandItem", log) ?? string.Empty;
            string line = $"Character '{agent.Name}' is using {kind} (animation '{loop}', right hand '{right}', left hand '{left}').";
            if (LoggedUses.Count >= LoggedUsesCap || !LoggedUses.Add(line))
            {
                return;
            }

            log.Debug(line);
        }
    }
}
