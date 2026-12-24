using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The people of a scene who have a list of their own among the bracket lists (round 167,
    /// the owner's word). Such a list is there only where there is somebody for it, as every
    /// list is, and whoever stands in it is no more among the hostile, friendly or neutral
    /// people. The tutorial's trainers are the first: the game keeps the five on teams of both
    /// sides and moves two of them from one to the other as their training goes (StoryMode's
    /// TrainingFieldMissionController, read from the game's code, v1.5.7), so whoever looked for
    /// a trainer had two lists to go through.
    ///
    /// The list says who they are, and not what they are to the player. For a sound they stay
    /// hostile, friendly or neutral (<see cref="NavTarget.Kind"/>), and a trainer in a bout
    /// growls as an enemy does. Their line does not say "hostile": in either bout of advanced
    /// melee the game puts both trainers on the enemy's team, the one who fights and the one who
    /// looks on, so the word would not tell which of the two it is.
    ///
    /// A declaration: another character is one more line. Another list is one more name in
    /// <see cref="NavTargetCategories"/>, and its place in the order of the lists, which
    /// <c>MissionNavigator</c> has.
    /// </summary>
    internal static class PersonGroups
    {
        /// <summary>The list of each character who has one, by the game's character id.</summary>
        private static readonly IReadOnlyDictionary<string, string> ByCharacter = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [PersonNames.MeleeTrainerId] = NavTargetCategories.Trainers,
            [PersonNames.RangedTrainerId] = NavTargetCategories.Trainers,
            [PersonNames.MountedTrainerId] = NavTargetCategories.Trainers,
            [PersonNames.RookieTrainerId] = NavTargetCategories.Trainers,
            [PersonNames.VeteranTrainerId] = NavTargetCategories.Trainers,
        };

        /// <summary>The bracket list a person stands in: their own, where they have one, else the one of their side.</summary>
        /// <param name="characterId">The game's id of their character, matched whole.</param>
        /// <param name="relation">How they stand to the player at this moment.</param>
        public static string ListOf(string? characterId, PersonRelation relation) =>
            characterId != null && ByCharacter.TryGetValue(characterId, out string own) ? own : PersonRelationRule.Category(relation);
    }
}
