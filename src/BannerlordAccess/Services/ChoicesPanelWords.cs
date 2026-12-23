using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The line of the panel that adds up the choices, which F1 reads: in character creation
    /// (round 150, F4 as well) and in a child's education (round 160). The attributes in the
    /// game's words, "Social: 6", then the skills by what they have: points of their own, and
    /// focus points, as many as the screen shows marks under the icon. A skill without any is left
    /// out: its marks are empty frames, and its number is 0. Last the traits, for which the steps of
    /// character creation show pictures (round 164).
    /// </summary>
    internal static class ChoicesPanelWords
    {
        /// <summary>The game's word for the marks, "Focus Point", as its choices name them.</summary>
        internal const string FocusPoints = "Focus points";

        /// <summary>Its word for the number under a skill's icon: a choice "gains 15 Skill Points".</summary>
        internal const string SkillPoints = "Skill points";

        /// <summary>Its word for the pictures of the traits, over the same ones on a person's page.</summary>
        internal const string Traits = "Traits";

        /// <summary>Its word for what the screen marks with an arrow: "Social is increased by 1."</summary>
        internal const string Increased = "increased";

        /// <summary>The line; null where the panel has nothing to say.</summary>
        /// <param name="attributes">Each attribute's text, and whether the screen marks it as increased.</param>
        /// <param name="values">Each skill's own number; none where the panel shows no such numbers.</param>
        /// <param name="focus">How many marks each skill has for its focus points.</param>
        /// <param name="traits">Each trait by its name with its level; none where the screen shows no such pictures.</param>
        internal static string? Compose(
            IReadOnlyList<(string Text, bool IsIncreased)> attributes,
            IReadOnlyList<(string Skill, int Points, bool IsIncreased)> values,
            IReadOnlyList<(string Skill, int Points, bool IsIncreased)> focus,
            IReadOnlyList<string> traits)
        {
            string line = Sentences.Join(new[]
            {
                Listed(attributes),
                Points(SkillPoints, values),
                Points(FocusPoints, focus),
                Labelled(Traits, Listed(traits.Select(trait => (trait, false)))),
            });
            return line.Length == 0 ? null : Sentences.Finish(line);
        }

        private static string Points(string kind, IReadOnlyList<(string Skill, int Points, bool IsIncreased)> skills) => Labelled(kind, Listed(skills
            .Where(skill => skill.Points > 0 && skill.Skill.Trim().Length > 0)
            .Select(skill => ($"{skill.Skill.Trim()} {skill.Points}", skill.IsIncreased))));

        private static string Labelled(string label, string listed) => listed.Length == 0 ? string.Empty : LabelValue.Join(label, listed);

        private static string Listed(IEnumerable<(string Text, bool IsIncreased)> parts) => string.Join(", ", parts
            .Where(part => part.Text.Trim().Length > 0)
            .Select(part => part.IsIncreased ? $"{part.Text.Trim()} {Increased}" : part.Text.Trim()));
    }
}
