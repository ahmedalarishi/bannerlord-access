namespace BannerlordAccess.Services
{
    /// <summary>Why the game will or will not talk to a person right now.</summary>
    public enum TalkVerdict
    {
        /// <summary>The game will start the conversation on F.</summary>
        Possible,

        /// <summary>Farther than the game's two meters.</summary>
        TooFar,

        /// <summary>Sitting or working, and you are not facing them from the front.</summary>
        BusyFromBehind,

        /// <summary>Within reach, and the game refuses for another reason (a dancer, a mission that forbids talk).</summary>
        Unavailable,

        /// <summary>The talk rule never covers them: an enemy, a battle or a duel, a body.</summary>
        NotApplicable,
    }

    /// <summary>
    /// The game's talk rule, classified for the spoken explanation (rounds 79 and 92).
    /// The rule itself is SandBox MissionConversationLogic.IsThereAgentAction
    /// (decompile-verified v1.5.7), run for the player through Agent.CanInteractWithAgent:
    /// not in a battle, duel or conversation; a human, active, not an enemy; between 0.2
    /// and 2 meters; not a dancer; and while their current animation carries the
    /// enforce flags (sitting, working at an animation point) only when the two look
    /// directions differ by more than 45 degrees, in practice from the front. The game's
    /// own yes always wins (other mission logics answer too: the board game's seated
    /// host, the bodies to search); the classification only says why a no is a no.
    /// </summary>
    public static class TalkRule
    {
        /// <summary>The distance rule of the game's talk check, in meters.</summary>
        public const float RangeMeters = 2f;

        public static TalkVerdict Classify(
            bool gameWillTalk, bool ruleApplies, float meters, bool enforcedAnimation, bool lookDirectionsDiverge)
        {
            if (gameWillTalk)
            {
                return TalkVerdict.Possible;
            }

            if (!ruleApplies)
            {
                return TalkVerdict.NotApplicable;
            }

            if (meters >= RangeMeters)
            {
                return TalkVerdict.TooFar;
            }

            return enforcedAnimation && !lookDirectionsDiverge ? TalkVerdict.BusyFromBehind : TalkVerdict.Unavailable;
        }

        /// <summary>
        /// The focus line's ", busy" (round 79, kept by the user in round 92): a person you
        /// could talk to, but not right now. The distance is not judged at focus time (the
        /// crosshair reaches far beyond talking range), and nobody the rule never covers
        /// reads busy.
        /// </summary>
        public static bool ReadsBusy(TalkVerdict verdict)
        {
            return verdict == TalkVerdict.BusyFromBehind || verdict == TalkVerdict.Unavailable;
        }

        /// <summary>
        /// What "Reached" means for a person in the bracket list (round 98, from the field:
        /// "Reached Horse Trader." at two meters, then "too far to talk to, 2.3 meters"):
        /// the game would talk, or only the facing is missing. Too far is not reached.
        /// Null where the talk rule says nothing about distance (an enemy, a battle, a
        /// dancer): there arrival stays the plain distance.
        /// </summary>
        public static bool? InReach(TalkVerdict verdict)
        {
            switch (verdict)
            {
                case TalkVerdict.Possible:
                case TalkVerdict.BusyFromBehind:
                    return true;
                case TalkVerdict.TooFar:
                    return false;
                default:
                    return null;
            }
        }
    }
}
