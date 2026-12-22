using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The panel that adds up what the choices gave, which F1 reads: in character creation on the
    /// steps of the story and on the review (round 150, F4 as well), and in a child's education
    /// (round 160). Read from the game's code, v1.5.7 (CharacterCreationGainedPropertiesVM and
    /// EducationGainedPropertiesVM, their items and their prefabs): the two are built alike. An
    /// attribute's text is the game's own, its name and its sum. A skill shows one mark under its
    /// icon for each focus point. The skills of no attribute stand after the others. The child's
    /// panel has the skill's number under the icon as well. An arrow stands beside what the choice
    /// of the step or the page gives; the two panels name the one for the focus points differently.
    /// </summary>
    internal sealed class ChoicesPanel : ScreenRows
    {
        private readonly object _stage;
        private readonly bool _isTheChilds;

        private ChoicesPanel(object stage, bool isTheChilds, LogService log)
            : base(log)
        {
            _stage = stage;
            _isTheChilds = isTheChilds;
        }

        /// <summary>
        /// The hero's, in character creation, with what the step's choice has raised (round 161, the
        /// owner's answer to Q106). The game marks anew at a choice alone: a step without one still
        /// shows the arrows of the step before, and the review those of the last step.
        /// </summary>
        internal static string? OfTheHero(object stage, LogService log) => new ChoicesPanel(stage, isTheChilds: false, log).Read();

        /// <summary>The child's, with what the page's choice has raised; on the summary, what all of them have.</summary>
        internal static string? OfTheChild(object education, LogService log) => new ChoicesPanel(education, isTheChilds: true, log).Read();

        private string? Read()
        {
            object? panel = Read(_stage, "GainedPropertiesController");
            if (panel == null)
            {
                return null;
            }

            List<object> groups = List(panel, "GainGroups");
            List<object> skills = groups.SelectMany(group => List(group, "Skills")).Concat(List(panel, "OtherSkills")).ToList();
            return ChoicesPanelWords.Compose(
                groups.ConvertAll(group => (Text(group, "Attribute.NameText"), Is(group, "Attribute.HasIncreasedInCurrentStage"))),
                _isTheChilds
                    ? skills.ConvertAll(skill => (Name(skill), Number(skill, "SkillValueInt"), Is(skill, "HasSkillValueIncreasedInCurrentStage")))
                    : new List<(string, int, bool)>(),
                skills.ConvertAll(skill => (
                    Name(skill),
                    List(skill, "FocusPointGainList").Count,
                    Is(skill, _isTheChilds ? "HasFocusIncreasedInCurrentStage" : "HasIncreasedInCurrentStage"))));
        }

        private string Name(object skill) => Text(skill, "SkillObj.Name");
    }
}
