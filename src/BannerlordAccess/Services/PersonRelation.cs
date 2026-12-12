using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// How someone stands to the player, in the game's own three relations for the people
    /// of a scene (round 106; LocationCharacter.CharacterRelations in the game's code:
    /// Neutral, Friendly, Enemy).
    /// </summary>
    public enum PersonRelation
    {
        /// <summary>On no team at all: townsfolk, guards, merchants, an arena's spectators.</summary>
        Neutral,

        /// <summary>On a team that is not an enemy's: the player's own team, or an allied one.</summary>
        Friendly,

        /// <summary>The engine's own verdict, Agent.IsEnemyOf.</summary>
        Hostile,
    }

    /// <summary>
    /// The rule behind the bracket list's three headings for people (round 106).
    ///
    /// What the game does (v1.5.7, decompiled): a scene's characters are spawned by their
    /// relation: neutral ones on no team (Team.Invalid), friendly ones on the player's
    /// allied team, enemies on the player's enemy team (MissionAgentHandler). A battle has
    /// no neutrals: everyone is on the player's team, an allied team or an enemy team. A
    /// mission changes the relations as it goes, so the engine's enemy test is asked
    /// first and afresh every time; being on a team at all then tells friend from neutral.
    /// </summary>
    public static class PersonRelationRule
    {
        /// <summary>
        /// Every category a person can have: one for each relation, and no other. A read
        /// that wants none of these needs nobody (round 144).
        /// </summary>
        public static IReadOnlyList<string> Categories { get; } = new[]
        {
            Category(PersonRelation.Neutral), Category(PersonRelation.Friendly), Category(PersonRelation.Hostile),
        };

        public static PersonRelation Classify(bool isEnemyOfPlayer, bool hasTeam)
        {
            if (isEnemyOfPlayer)
            {
                return PersonRelation.Hostile;
            }

            return hasTeam ? PersonRelation.Friendly : PersonRelation.Neutral;
        }

        public static string Category(PersonRelation relation)
        {
            switch (relation)
            {
                case PersonRelation.Hostile:
                    return NavTargetCategories.Hostile;
                case PersonRelation.Friendly:
                    return NavTargetCategories.Friendly;
                default:
                    return NavTargetCategories.Neutral;
            }
        }
    }
}
