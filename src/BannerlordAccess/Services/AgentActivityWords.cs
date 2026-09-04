namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words for what a busy character is doing (round 78, the user's ask: an NPC that
    /// cannot be talked to gave no clue why). The game's own agent behavior classes
    /// (SandBox.Missions.AgentBehaviors, decompile-verified v1.4.8) name the activity
    /// the sighted player sees — a host bent over a board, a patrolling guard, two
    /// townsfolk talking. Unknown behaviors get no words and the refusal stays a
    /// plain "busy": never a guess.
    /// </summary>
    public static class AgentActivityWords
    {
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
                case "IdleAgentBehavior":
                    return "idle";
                case "EscortAgentBehavior":
                case "FollowAgentBehavior":
                    return "following someone";
                default:
                    return null;
            }
        }

        /// <summary>"Sarkan is busy, playing a board game." — or just "is busy" when the activity has no words.</summary>
        public static string DescribeBusy(string name, string? activity)
        {
            return string.IsNullOrWhiteSpace(activity) ? $"{name} is busy." : $"{name} is busy, {activity}.";
        }
    }
}
