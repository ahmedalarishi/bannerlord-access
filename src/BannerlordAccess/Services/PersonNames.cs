using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The name a person is read by in the bracket lists, and so in "Reached" and the
    /// walking guidance (round 134). It is the game's own name, except for people the game
    /// names alike, where a word of the mod's own tells them apart. The tutorial's five
    /// trainers all carry the game's one name, Training Master, and a player could not
    /// find the trainer of the training they wanted. The owner chose a word for each, by
    /// the game's character id (StoryMode's TrainingFieldMissionController, v1.5.7); the
    /// two trainers of advanced melee carry the game's own words from its objectives,
    /// rookie and veteran. A declaration: another person the game names alike is one more
    /// line. The words are English only, until their family of the translation.
    /// </summary>
    internal static class PersonNames
    {
        /// <summary>For someone the game gives no name.</summary>
        public const string Fallback = "Character";

        private static readonly IReadOnlyDictionary<string, string> Words = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["tutorial_npc_basic_melee"] = "Melee trainer",
            ["tutorial_npc_ranged"] = "Ranged trainer",
            ["tutorial_npc_mounted_ai"] = "Mounted trainer",
            ["tutorial_npc_advanced_melee_easy"] = "Rookie trainer",
            ["tutorial_npc_advanced_melee_normal"] = "Veteran trainer",
        };

        /// <summary>The mod's word for the character where it has one, else the game's name, else "Character".</summary>
        public static string Of(string? characterId, string? gamesName)
        {
            if (characterId != null && Words.TryGetValue(characterId, out string word))
            {
                return word;
            }

            return string.IsNullOrWhiteSpace(gamesName) ? Fallback : gamesName!;
        }
    }
}
