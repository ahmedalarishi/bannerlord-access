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
    /// text and one more line. Each word is a text of the mod's own (round 137, the
    /// translation's fourth family), said in the language of the game's texts where a
    /// translation has it, and in English everywhere else. They have a home of their own,
    /// beside the character each one names, since they are names of people, read wherever
    /// a person is: no word a row is built from.
    /// </summary>
    internal static class PersonNames
    {
        internal const string MeleeTrainerId = "tutorial_npc_basic_melee";

        internal const string RangedTrainerId = "tutorial_npc_ranged";

        internal const string MountedTrainerId = "tutorial_npc_mounted_ai";

        internal const string RookieTrainerId = "tutorial_npc_advanced_melee_easy";

        internal const string VeteranTrainerId = "tutorial_npc_advanced_melee_normal";

        internal static readonly ModText MeleeTrainerText = new ModText("BannerlordAccess.Person.MeleeTrainer", "Melee trainer");

        internal static readonly ModText RangedTrainerText = new ModText("BannerlordAccess.Person.RangedTrainer", "Ranged trainer");

        internal static readonly ModText MountedTrainerText = new ModText("BannerlordAccess.Person.MountedTrainer", "Mounted trainer");

        internal static readonly ModText RookieTrainerText = new ModText("BannerlordAccess.Person.RookieTrainer", "Rookie trainer");

        internal static readonly ModText VeteranTrainerText = new ModText("BannerlordAccess.Person.VeteranTrainer", "Veteran trainer");

        /// <summary>The mod's word for each character the game names alike, by the game's character id.</summary>
        private static readonly IReadOnlyDictionary<string, ModText> ByCharacter = new Dictionary<string, ModText>(StringComparer.Ordinal)
        {
            [MeleeTrainerId] = MeleeTrainerText,
            [RangedTrainerId] = RangedTrainerText,
            [MountedTrainerId] = MountedTrainerText,
            [RookieTrainerId] = RookieTrainerText,
            [VeteranTrainerId] = VeteranTrainerText,
        };

        /// <summary>
        /// The mod's word for the character where it has one, else the game's name, else the
        /// word for a person without one, "Character" in English.
        /// </summary>
        public static string Of(string? characterId, string? gamesName)
        {
            if (characterId != null && ByCharacter.TryGetValue(characterId, out ModText word))
            {
                return Words.Say(word);
            }

            return string.IsNullOrWhiteSpace(gamesName) ? FallbackNames.Person() : gamesName!;
        }
    }
}
