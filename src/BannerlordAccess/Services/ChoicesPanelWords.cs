using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The line of character creation's panel that adds up the choices (round 150), which F1
    /// and F4 read there: the attributes in the game's words, "Social: 6", then each skill that
    /// has focus points, as many as the screen shows marks under its icon. A skill without
    /// any is left out: its marks are empty frames.
    /// </summary>
    internal static class ChoicesPanelWords
    {
        /// <summary>The game's word for the marks, "Focus Point", as its choices name them.</summary>
        internal const string FocusPoints = "Focus points";

        /// <summary>The line; null where the panel has nothing to say.</summary>
        internal static string? Compose(IReadOnlyList<string> attributes, IReadOnlyList<(string Skill, int Points)> focus)
        {
            string values = string.Join(", ", attributes.Select(attribute => attribute.Trim()).Where(attribute => attribute.Length > 0));
            string points = string.Join(", ", focus
                .Where(skill => skill.Points > 0 && skill.Skill.Trim().Length > 0)
                .Select(skill => $"{skill.Skill.Trim()} {skill.Points}"));
            string line = Sentences.Join(new[] { values, points.Length == 0 ? string.Empty : LabelValue.Join(FocusPoints, points) });
            return line.Length == 0 ? null : Sentences.Finish(line);
        }
    }
}
