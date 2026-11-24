using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// What a character is doing, and why the game refuses to talk to them (round
    /// 79). The game's own rule (SandBox MissionConversationLogic.IsThereAgentAction,
    /// decompile-verified v1.4.8, run for the player through Agent.CanInteractWithAgent):
    /// a human, active, not an enemy, between 0.2 and 2 meters, not a dancer, and — when
    /// their current animation carries the enforce flags (sitting, working at an
    /// animation point) — only while your look direction differs from theirs by more
    /// than 45 degrees, in practice from the front. The focus system never reports any
    /// of this (it flags every focused person interactable), so the verdict is asked
    /// for here, at focus time and on the F press. The activity comes from the campaign
    /// agent component's navigator (SandBox, reached by name — zero SandBox references)
    /// and the sitting and object-use state of the agent. Never cached.
    /// </summary>
    public static class AgentStatusReader
    {
        /// <summary>anf_enforce_lowerbody | anf_enforce_all | anf_enforce_root_rotation — the game's talk-rule mask.</summary>
        private const ulong EnforcedAnimationMask = 0xB000000000UL;

        private const float FacingRuleDegrees = 45f;

        public enum TalkVerdict
        {
            /// <summary>The game will start the conversation on F.</summary>
            Possible,
            TooFar,
            /// <summary>Sitting or working, and you are not facing them from the front.</summary>
            BusyFromBehind,
            Unavailable,
        }

        /// <summary>The game's own verdict for F right now, classified for the spoken explanation.</summary>
        public static TalkVerdict Judge(Agent player, Agent other, float cameraElevation, out float meters)
        {
            meters = other.Position.Distance(player.Position);
            if (player.CanInteractWithAgent(other, cameraElevation))
            {
                return TalkVerdict.Possible;
            }

            if (meters >= AgentActivityWords.TalkRangeMeters)
            {
                return TalkVerdict.TooFar;
            }

            if (HasEnforcedAnimation(other) && !LookDirectionsDiverge(player, other))
            {
                return TalkVerdict.BusyFromBehind;
            }

            return TalkVerdict.Unavailable;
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
