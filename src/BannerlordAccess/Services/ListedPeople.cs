namespace BannerlordAccess.Services
{
    /// <summary>
    /// Who of a scene's people is listed at all (round 145): in the bracket lists, in a
    /// sweep and in pulses, which all read the same people.
    ///
    /// An arena's spectators are not, by the owner's word. In round 145's session an
    /// arena had 254 of them, all listed as neutral people: in a sweep they took six of
    /// the twelve places, and one of four opponents was not played. A spectator sits in
    /// the stands, outside the arena's floor, and cannot be talked to; the game's own
    /// crowd noise says that an audience is there.
    ///
    /// What the game does (v1.5.7, decompiled, MissionAudienceHandler.SpawnAudienceAgents):
    /// a spectator is made on no team, is then controlled by nobody, and is put into an
    /// action that nothing else in the game's code uses. Their character does not tell
    /// them apart: it is a townsman's, a merchant's, a musician's.
    /// </summary>
    public static class ListedPeople
    {
        /// <summary>
        /// Whether someone is a spectator: all three of the game's marks have to hold.
        /// Hiding someone a player could walk to is the worse mistake, so one mark alone
        /// hides nobody.
        /// </summary>
        /// <param name="hasTeam">On a team at all. A spectator is on none.</param>
        /// <param name="isControlled">The game's AI or a player controls them. Nobody controls a spectator.</param>
        /// <param name="inSpectatorsAction">In the action the game gives a spectator, as it is now.</param>
        public static bool IsSpectator(bool hasTeam, bool isControlled, bool inSpectatorsAction)
        {
            return !hasTeam && !isControlled && inSpectatorsAction;
        }

        /// <summary>Whether a living person who is not the player is listed.</summary>
        public static bool Lists(bool isSpectator)
        {
            return !isSpectator;
        }
    }
}
