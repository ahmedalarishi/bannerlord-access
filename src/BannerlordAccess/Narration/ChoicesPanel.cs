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
    /// Beside the panel a step of the story shows a picture for each trait that the answers so far
    /// have given (GainedTraits, round 164). The review has the panel without them, and a child none.
    /// </summary>
    internal sealed class ChoicesPanel : ScreenRows
    {
        private readonly object _stage;
        private readonly bool _isTheChilds;
        private readonly bool _showsTraits;

        private ChoicesPanel(object stage, bool isTheChilds, bool showsTraits, LogService log)
            : base(log)
        {
            _stage = stage;
            _isTheChilds = isTheChilds;
            _showsTraits = showsTraits;
        }

        /// <summary>
        /// The hero's on a step of character creation, with what the step's choice has raised (round
        /// 161, the owner's answer to Q106) and the traits. The game marks anew at a choice alone: a
        /// step without one still shows the arrows of the step before.
        /// </summary>
        internal static string? OnAStep(object stage, LogService log) =>
            new ChoicesPanel(stage, isTheChilds: false, showsTraits: true, log).Read();

        /// <summary>The same on the review, which has the arrows of the last step, and no pictures of the traits.</summary>
        internal static string? OnTheReview(object stage, LogService log) =>
            new ChoicesPanel(stage, isTheChilds: false, showsTraits: false, log).Read();

        /// <summary>The child's, with what the page's choice has raised; on the summary, what all of them have.</summary>
        internal static string? OfTheChild(object education, LogService log) =>
            new ChoicesPanel(education, isTheChilds: true, showsTraits: false, log).Read();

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
                    Is(skill, _isTheChilds ? "HasFocusIncreasedInCurrentStage" : "HasIncreasedInCurrentStage"))),
                _showsTraits ? List(panel, "GainedTraits").ConvertAll(trait => SkillsAndTraits.Trait(trait, Log)) : new List<string>());
        }

        private string Name(object skill) => Text(skill, "SkillObj.Name");
    }
}
