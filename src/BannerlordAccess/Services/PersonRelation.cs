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
        /// <summary>
        /// Neither of the others: on no team at all (townsfolk, guards, merchants), or on a
        /// team that is no enemy's and not of the player's side (an arena's practice
        /// fighters before the player joins them).
        /// </summary>
        Neutral,

        /// <summary>On the player's own team, or on a team of the player's side: an allied one.</summary>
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
    /// first and afresh every time.
    ///
    /// Until round 145 being on a team at all then told friend from neutral. An arena's
    /// practice showed that it does not (ArenaPracticeFightMissionController): the
    /// fighters are on attackers' teams and the player on the defenders', and the game
    /// sets those teams to be no enemies until the player joins the fight. So the
    /// fighters were listed as friendly and chimed as friends. The game's own word for an
    /// ally is a team of the player's side (Team.IsPlayerAlly), and that is the rule now,
    /// by the owner's word: friendly is the player's own side only.
    ///
    /// A side that is none is nobody's side. An archery round puts every archer on a team
    /// of no side, the player too (TournamentArcheryMissionController), and by the side
    /// alone they would all be allies.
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

        /// <param name="isEnemyOfPlayer">The engine's own verdict, asked afresh.</param>
        /// <param name="isPlayersTeam">On the very team the player is on.</param>
        /// <param name="side">The side of the battle their team is of. Null: on no team, or on a team of no side.</param>
        /// <param name="playersSide">The same of the player's team.</param>
        public static PersonRelation Classify(bool isEnemyOfPlayer, bool isPlayersTeam, int? side, int? playersSide)
        {
            if (isEnemyOfPlayer)
            {
                return PersonRelation.Hostile;
            }

            bool ofPlayersSide = side.HasValue && playersSide.HasValue && side.Value == playersSide.Value;
            return isPlayersTeam || ofPlayersSide ? PersonRelation.Friendly : PersonRelation.Neutral;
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
