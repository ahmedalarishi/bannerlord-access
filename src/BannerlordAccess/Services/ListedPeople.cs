namespace BannerlordAccess.Services
{
    /// <summary>
    /// Who of a scene's people is listed at all (round 145), and how far away (round 156):
    /// in the bracket lists, in a sweep and in pulses, which all read the same people.
    /// Pulses keep a reach of their own.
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

        /// <summary>How far away someone is listed whom the game does not name.</summary>
        public const float NearMeters = 75f;

        /// <summary>
        /// Whether someone is near enough to be listed (round 156, the owner's word): whoever
        /// the game's name markers name, the names a sighted player sees when they hold Alt,
        /// at any distance, as those names have none; everyone else within 75 meters, as
        /// before. Read from the game's code and files (v1.5.7): the game seats a prisoner lord
        /// only at a prisoners' spot, and Poros's dungeon has eleven, 85 to 202 meters from
        /// its door. The brackets there found only guards.
        /// </summary>
        /// <param name="distanceSquared">How far they are, in meters, squared.</param>
        /// <param name="namedByTheGame">Whether the game's name markers name them.</param>
        public static bool InReach(double distanceSquared, bool namedByTheGame)
        {
            return namedByTheGame || distanceSquared <= NearMeters * NearMeters;
        }
    }
}
