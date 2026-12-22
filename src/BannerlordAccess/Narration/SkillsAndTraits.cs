using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A skill and a trait where the game shows them as small pictures with a number: on the
    /// clan's member panel, the character sheet, the encyclopedia's pages, and the two windows
    /// about a person, an offer of marriage and the choice of an heir (round 160). The picture
    /// has no words, so the mod says what the game calls it. The id that picks the picture is
    /// another thing: smithing's is "Crafting" (DefaultSkills, read from the game's code,
    /// v1.5.7), and an id is English in every language. Nothing read is kept.
    /// </summary>
    internal static class SkillsAndTraits
    {
        /// <summary>"Riding 40" (EncyclopediaSkillVM).</summary>
        internal static string Skill(object skill, LogService log) => WithItsNumber(skill, "_skill.Name", "SkillId", "SkillValue", log);

        /// <summary>"Mercy 1", or "Mercy -1" for the opposite (EncyclopediaTraitItemVM).</summary>
        internal static string Trait(object trait, LogService log) => WithItsNumber(trait, "_traitObj.Name", "TraitId", "Value", log);

        /// <summary>The trait with what the mouse shows over it behind it, for a screen on which no key reads that.</summary>
        internal static string TraitInFull(object trait, LogService log)
        {
            string? hint = Hint(trait, log);
            return string.IsNullOrWhiteSpace(hint) ? Trait(trait, log) : $"{Trait(trait, log)}. {hint}";
        }

        /// <summary>
        /// What the mouse shows over either: a skill's name and what it is good for; a trait's
        /// level by its own name, what the trait means, and its effects
        /// (CampaignUIHelper.GetTraitEffectTooltip, read from the game's code, v1.5.7).
        /// </summary>
        internal static string? Hint(object picture, LogService log) =>
            TooltipReader.ReadBasicTooltip(ReflectionAccess.ReadProperty<object>(picture, "Hint", log), log);

        /// <summary>The game's name; the id in words where the name cannot be read.</summary>
        private static string WithItsNumber(object picture, string namePath, string idPath, string numberPath, LogService log)
        {
            string? name = ReflectionAccess.ReadPropertyAsText(picture, namePath, log);
            if (string.IsNullOrWhiteSpace(name))
            {
                name = CamelCase.Split(ReflectionAccess.ReadProperty<string>(picture, idPath, log) ?? string.Empty);
            }

            return $"{name} {ReflectionAccess.ReadProperty<int>(picture, numberPath, log)}".Trim();
        }
    }
}
