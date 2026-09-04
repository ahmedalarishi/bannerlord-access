using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words for what a character is doing and why the game refuses to talk (round 78;
    /// reworked in round 79 after the field showed the focus flag never says "busy"
    /// for people). The game's own agent behavior classes (SandBox.Missions
    /// .AgentBehaviors, decompile-verified v1.4.8) name the activity the sighted
    /// player sees — a host bent over a board, a patrolling guard, two townsfolk
    /// talking. Unknown behaviors get no words: never a guess. The refusals mirror
    /// MissionConversationLogic.IsThereAgentAction: within two meters, and while the
    /// character is in an enforced animation (sitting, working at something) only
    /// from a direction that differs from theirs by more than 45 degrees — in
    /// practice, from the front.
    /// </summary>
    public static class AgentActivityWords
    {
        /// <summary>The distance rule of the game's talk check, in meters.</summary>
        public const float TalkRangeMeters = 2f;

        public static string? Describe(string? behaviorTypeName)
        {
            switch (behaviorTypeName)
            {
                case "BoardGameAgentBehavior":
                    return "playing a board game";
                case "TalkBehavior":
                    return "talking";
                case "WalkingBehavior":
                    return "walking";
                case "ChangeLocationBehavior":
                    return "leaving";
                case "PatrolAgentBehavior":
                case "PatrollingGuardBehavior":
                    return "patrolling";
                case "StandGuardBehavior":
                    return "standing guard";
                case "FightBehavior":
                    return "fighting";
                case "FleeBehavior":
                    return "fleeing";
                case "CautiousBehavior":
                    return "keeping a wary distance";
                case "EscortAgentBehavior":
                case "FollowAgentBehavior":
                    return "following";
                default:
                    // IdleAgentBehavior included: an idle character is simply available.
                    return null;
            }
        }

        /// <summary>"Sarkan is busy, playing a board game." — or just "is busy" when the activity has no words.</summary>
        public static string DescribeBusy(string name, string? activity)
        {
            return string.IsNullOrWhiteSpace(activity) ? $"{name} is busy." : $"{name} is busy, {activity}.";
        }

        /// <summary>The game only talks within two meters; the prompt vanishes beyond.</summary>
        public static string TooFar(string name, float meters)
        {
            int rounded = Math.Max(1, (int)Math.Round(meters));
            string unit = rounded == 1 ? "meter" : "meters";
            return $"{name} is too far to talk to, {rounded} {unit}.";
        }

        /// <summary>
        /// The enforced-animation rule: a sitting or working character answers only
        /// when you face them from a direction that differs from theirs.
        /// </summary>
        public static string BusyFromBehind(string name, string? activity)
        {
            string busy = DescribeBusy(name, activity).TrimEnd('.');
            return $"{busy}. Come around to face them.";
        }

        /// <summary>Every other refusal (a dancer, a mission that forbids talk).</summary>
        public static string Unavailable(string name) => $"{name} cannot be talked to right now.";

        /// <summary>The status suffix for a character in the navigation list: ", sitting", ", busy".</summary>
        public static string WithStatus(string name, string? status)
        {
            return string.IsNullOrWhiteSpace(status) ? name : $"{name}, {status}";
        }
    }
}
