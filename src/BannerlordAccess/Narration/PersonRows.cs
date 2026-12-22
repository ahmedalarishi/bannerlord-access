using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The base of a window of the game's that shows people beside their portraits (round 160): an
    /// offer of marriage and the choice of an heir. Both show a person's traits, the attributes
    /// with their skills and the skills of no attribute, in parts of the same names
    /// (MarriageOfferPopupHeroVM and HeirSelectionPopupHeroVM, read from the game's code, v1.5.7).
    /// </summary>
    internal abstract class PersonRows : ScreenRows
    {
        protected PersonRows(LogService log)
            : base(log)
        {
        }

        /// <summary>A line to read, with nothing to press.</summary>
        /// <param name="text">What it says.</param>
        /// <param name="more">What the mouse shows over it, for Period. Left out, there is none.</param>
        /// <param name="page">The page that Ctrl plus Period opens. Left out, there is none.</param>
        protected static PanelRow Fact(Func<string> text, Func<string?>? more = null, Func<string?>? page = null) =>
            new PanelRow(text, refusal: () => NoActionHere, item: Details(more ?? (() => null), page));

        /// <summary>
        /// The rest of a person, below the facts: the traits, each attribute with its skills, and
        /// the skills of no attribute where the window shows them.
        /// </summary>
        protected void AddTraitsAndSkills(List<PanelRow> rows, object? person)
        {
            rows.AddRange(List(person, "Traits").ConvertAll(trait => Picture(trait, SkillsAndTraits.Trait)));
            foreach (object attribute in List(person, "Attributes"))
            {
                rows.Add(Fact(() => Text(attribute, "AttributeText")));
                rows.AddRange(Skills(attribute, "AttributeSkills"));
            }

            if (Is(person, "HasOtherSkills"))
            {
                rows.AddRange(Skills(person, "OtherSkills"));
            }
        }

        private List<PanelRow> Skills(object? owner, string listPath) =>
            List(owner, listPath).ConvertAll(skill => Picture(skill, SkillsAndTraits.Skill));

        private PanelRow Picture(object picture, Func<object, LogService, string> words) =>
            Fact(() => words(picture, Log), () => SkillsAndTraits.Hint(picture, Log));
    }
}
