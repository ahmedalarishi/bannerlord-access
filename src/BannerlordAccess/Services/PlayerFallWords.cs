namespace BannerlordAccess.Services
{
    /// <summary>
    /// How the player's own character left a scene, as the game's state for an agent that
    /// is removed tells it (round 129).
    /// </summary>
    public enum PlayerRemoval
    {
        /// <summary>
        /// Taken out without a fall. The game's state Routed is this: an agent that fled or
        /// left the field, and one that the game itself takes out of the scene.
        /// </summary>
        NoFall,

        /// <summary>The game's state Unconscious: knocked out, and counted as wounded.</summary>
        Unconscious,

        /// <summary>The game's state Killed.</summary>
        Killed,
    }

    /// <summary>
    /// What the player is told when their own character falls in a fight (round 129; the
    /// two sentences are older).
    ///
    /// What the game does (v1.5.7, decompiled): every agent that leaves a scene is reported
    /// with a state, and the game's own scoreboard counts Killed as killed, Unconscious as
    /// wounded and Routed as routed (BattleObserverMissionLogic). Routed is no fall. An
    /// arena's practice fight takes the player's character out at the start of every
    /// round and puts a new one in (ArenaPracticeFightMissionController.StartPractice,
    /// through Agent.FadeOut), and that removal arrives as Routed. Every state but
    /// Unconscious used to be read as a fall here, so a session's log showed "You are
    /// struck down." at each start of a round.
    /// </summary>
    public static class PlayerFallWords
    {
        /// <summary>The line to speak, or null when nothing fell.</summary>
        /// <param name="removal">How the character left.</param>
        /// <param name="by">Who did it, by the game's name for them, or null when nobody else did.</param>
        public static string? Line(PlayerRemoval removal, string? by)
        {
            string what;
            switch (removal)
            {
                case PlayerRemoval.Unconscious:
                    what = "You are knocked unconscious.";
                    break;
                case PlayerRemoval.Killed:
                    what = "You are struck down.";
                    break;
                default:
                    return null;
            }

            return string.IsNullOrWhiteSpace(by) ? what : $"{what} By {by}.";
        }
    }
}
