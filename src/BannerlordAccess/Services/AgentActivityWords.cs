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
        /// <summary>The focus line's note for a person the talk rule refuses right now (round 79, kept in round 92).</summary>
        public const string Busy = "busy";

        /// <summary>What to do about the facing rule: the ring's reason (round 92) and the F explanation's advice.</summary>
        public const string ComeAround = "come around to face them";

        /// <summary>The interactables ring's reason for a person busy from behind: "busy, come around to face them".</summary>
        public static string BusyReason => $"{Busy}, {ComeAround}";

        /// <summary>
        /// What someone hostile shows at a glance that matters for a fight (round 105):
        /// that they ride, that they are running away. Both are the game's own states
        /// (a mount under the agent; the retreat the game's morale sends a fighter on).
        /// Null when neither holds: in a fight the line stays short.
        /// </summary>
        public static string? DescribeHostile(bool mounted, bool fleeing)
        {
            if (mounted)
            {
                return fleeing ? "mounted, fleeing" : "mounted";
            }

            return fleeing ? "fleeing" : null;
        }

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
                    return Leading(null, null);
                case "FollowAgentBehavior":
                    return Following(null);
                default:
                    // IdleAgentBehavior included: an idle character is simply available.
                    return null;
            }
        }

        /// <summary>
        /// What a character is doing, the way the sighted player sees it (round 89). The
        /// game's WalkingBehavior is its generic "wander between spots and use them"
        /// behavior (SandBox, decompile-verified v1.5.7) and stays active while the
        /// character sits or works at a spot — the field log read a game host sitting at
        /// his board as "walking". For it, for the idle behavior and for none, the body
        /// decides: sitting, doing something at a spot, walking only while actually
        /// moving, else nothing (standing, available). Any other behavior keeps its own
        /// words; an unworded one falls back to the body as well.
        /// Round 94 (the user's go-ahead): what the body does at the spot comes from the
        /// game's animation (AnimationActivityWords): "tending the bar", "drinking",
        /// "playing the oud". A seated character keeps "sitting" first ("sitting,
        /// reading"), on the floor or the throne where the game's action type says so;
        /// "busy" stays only where the animation has no words.
        /// </summary>
        public static string? DescribeState(
            string? behaviorTypeName, bool sitting, bool usingObject, bool moving,
            string? activity = null, SeatKind seat = SeatKind.Seat, string? behaviorWords = null)
        {
            bool wanderOrIdle = behaviorTypeName == null
                || behaviorTypeName == "WalkingBehavior"
                || behaviorTypeName == "IdleAgentBehavior";
            if (!wanderOrIdle)
            {
                // The reader's own words for this behavior (round 96: "following you",
                // with whom the game's follow behavior follows) win over the bare word.
                string? words = string.IsNullOrWhiteSpace(behaviorWords) ? Describe(behaviorTypeName) : behaviorWords;
                if (words != null)
                {
                    return words;
                }
            }

            if (sitting)
            {
                return Sitting(seat, activity);
            }

            if (usingObject)
            {
                return string.IsNullOrWhiteSpace(activity) ? Busy : activity;
            }

            return moving && behaviorTypeName == "WalkingBehavior" ? Describe(behaviorTypeName) : null;
        }

        /// <summary>"sitting", "sitting on the floor", "sitting, reading" — the posture first, then the activity.</summary>
        private static string Sitting(SeatKind seat, string? activity)
        {
            string posture = SittingOn(seat);
            if (string.IsNullOrWhiteSpace(activity) || activity == AnimationActivityWords.Standing)
            {
                return posture;
            }

            // An activity that is itself a way of sitting ("sitting on a fence") stands alone.
            return activity!.StartsWith("sitting", StringComparison.OrdinalIgnoreCase)
                ? activity
                : $"{posture}, {activity}";
        }

        /// <summary>
        /// "following you", "following Townsman" (round 96, the user's ask): the game's
        /// follow behavior holds the agent it follows. Without a name, the bare word.
        /// </summary>
        public static string Following(string? whom)
        {
            return string.IsNullOrWhiteSpace(whom) ? "following" : $"following {whom!.Trim()}";
        }

        /// <summary>
        /// "leading you to Headman": the game's escort behavior walks ahead of the agent
        /// it escorts toward its target, waiting when they fall behind (SandBox
        /// EscortAgentBehavior, decompile-verified v1.5.7). Round 79 had read it as
        /// "following", which is the other way around.
        /// </summary>
        public static string Leading(string? whom, string? toWhom)
        {
            string lead = string.IsNullOrWhiteSpace(whom) ? "leading the way" : $"leading {whom!.Trim()}";
            return string.IsNullOrWhiteSpace(toWhom) ? lead : $"{lead} to {toWhom!.Trim()}";
        }

        /// <summary>The posture by the game's action type, or by the seat's own kind where it is not a plain chair (round 95).</summary>
        private static string SittingOn(SeatKind seat)
        {
            switch (seat)
            {
                case SeatKind.Floor:
                    return "sitting on the floor";
                case SeatKind.Throne:
                    return "sitting on the throne";
                case SeatKind.Log:
                    return "sitting on a log";
                case SeatKind.Sofa:
                    return "sitting on a sofa";
                case SeatKind.Ground:
                    return "sitting on the ground";
                default:
                    return "sitting";
            }
        }

        /// <summary>
        /// "Sarkan is busy, playing a board game." — or just "is busy" when the activity has
        /// no words, or when the activity itself is "busy" (round 92, from the field log:
        /// "Tavern Keeper is busy, busy.").
        /// </summary>
        public static string DescribeBusy(string name, string? activity)
        {
            return string.IsNullOrWhiteSpace(activity) || IsBusy(activity)
                ? $"{name} is busy."
                : $"{name} is busy, {activity}.";
        }

        /// <summary>
        /// The Apostrophe list's status beside what F does (round 92, the user's choice): the
        /// status "busy" (working at something) clashed with the talk note "busy" (not now),
        /// so a person F can talk to drops it — "Tavern Keeper, Talk". Any other status stays,
        /// and a person F cannot talk to keeps "busy".
        /// </summary>
        public static string? StatusBesideAction(string? status, bool talkable)
        {
            return talkable && IsBusy(status) ? null : status;
        }

        private static bool IsBusy(string? words) => string.Equals(words?.Trim(), Busy, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// The game only talks within two meters; the prompt vanishes beyond. Close by
        /// the tenth decides (round 89: "too far, 2 meters" with a two-meter limit), so
        /// it is spoken below ten meters, dropped when it is zero, rounded away beyond.
        /// </summary>
        public static string TooFar(string name, float meters)
        {
            return $"{name} is too far to talk to, {CloseMeters(meters)}.";
        }

        /// <summary>
        /// The game mounts a horse within 1.75 meters of its middle
        /// (Agent.GetInteractionDistanceToUsable, decompile-verified v1.5.7), and the
        /// horse's own body keeps a player who walks straight at its head 1.77 meters
        /// away (monsters.xml: its capsule reaches 1.4 meters forward, a person's is
        /// 0.37 wide). So the sentence says where to stand, too (round 97).
        /// </summary>
        public static string TooFarToMount(string name, float meters)
        {
            return $"{name} is too far to mount, {CloseMeters(meters)}. Come to its side.";
        }

        /// <summary>The same reason as it follows the horse's name in the nearby list.</summary>
        public const string TooFarToMountNote = "too far to mount, come to its side";

        /// <summary>A short distance with its tenth while the tenth matters: below ten meters.</summary>
        private static string CloseMeters(float meters)
        {
            double shown = meters < 10f ? Math.Round(meters, 1) : Math.Round(meters);
            string unit = shown == 1.0 ? "meter" : "meters";
            string number = shown.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return $"{number} {unit}";
        }

        /// <summary>
        /// The enforced-animation rule: a sitting or working character answers only
        /// when you face them from a direction that differs from theirs.
        /// </summary>
        public static string BusyFromBehind(string name, string? activity)
        {
            string busy = DescribeBusy(name, activity).TrimEnd('.');
            return $"{busy}. {char.ToUpperInvariant(ComeAround[0])}{ComeAround.Substring(1)}.";
        }

        /// <summary>Every other refusal (a dancer, a mission that forbids talk).</summary>
        public static string Unavailable(string name) => $"{name} cannot be talked to right now.";

        /// <summary>The person a talk refusal is about: by the game's name, else "This person".</summary>
        public static string Who(string? name) => string.IsNullOrWhiteSpace(name) ? "This person" : name!;
    }
}
