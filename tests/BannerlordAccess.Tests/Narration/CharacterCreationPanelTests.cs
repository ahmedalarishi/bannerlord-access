using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The panel of character creation that adds up the choices (round 150, the owner's note
    /// that F4 said Social 2 where the screen showed 6). Read from the game's code, v1.5.7: the
    /// game keeps the hero at 2 in every attribute until creation ends, while the panel
    /// (CharacterCreationGainedPropertiesVM) adds up the choices as they are made. It stands on
    /// the steps of the story and on the review. F1 reads it there, as the smithy's F1 reads
    /// the weapon's numbers: the attributes in the game's words, then each skill with focus
    /// points, as many as the screen shows marks under its icon.
    /// </summary>
    public class CharacterCreationPanelTests : ScreenBuilderTests
    {
        private const string Creation = "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.";

        [StandsFor(Creation + "CharacterCreationNarrativeStageVM")]
        private sealed class FakeStory
        {
            public string? Title { get; set; } = "Family";

            public string? Description { get; set; } = "You were born into a family of...";

            public List<object> SelectionList { get; } = new List<object>();

            public FakeGainedProperties? GainedPropertiesController { get; set; }
        }

        [StandsFor(Creation + "CharacterCreationReviewStageVM")]
        private sealed class FakeReview
        {
            public string? Title { get; set; } = "Review";

            public string? Description { get; set; } = "Here is your character.";

            public string? NameTextQuestion { get; set; } = "Enter your name";

            public string? Name { get; set; } = "Rhagaea";

            public List<object> ReviewList { get; } = new List<object>();

            public FakeGainedProperties? GainedPropertiesController { get; set; }
        }

        [StandsFor(Creation + "CharacterCreationGainedPropertiesVM")]
        private sealed class FakeGainedProperties
        {
            public List<FakeGainGroup> GainGroups { get; } = new List<FakeGainGroup>();

            public List<FakeGainedSkill> OtherSkills { get; } = new List<FakeGainedSkill>();

            /// <summary>One for each trait that the answers so far have given, once each, and always with the level 1.</summary>
            public List<FakeEncyclopediaTrait> GainedTraits { get; } = new List<FakeEncyclopediaTrait>();
        }

        [StandsFor(Creation + "CharacterCreationGainGroupItemVM")]
        private sealed class FakeGainGroup
        {
            public FakeGainedAttribute? Attribute { get; set; }

            public List<FakeGainedSkill> Skills { get; } = new List<FakeGainedSkill>();
        }

        [StandsFor(Creation + "CharacterCreationGainedAttributeItemVM")]
        private sealed class FakeGainedAttribute
        {
            public string? NameText { get; set; }

            public bool HasIncreasedInCurrentStage { get; set; }
        }

        [StandsFor(Creation + "CharacterCreationGainedSkillItemVM")]
        private sealed class FakeGainedSkill
        {
            public FakeSkill? SkillObj { get; set; }

            /// <summary>One mark under the skill's icon for each focus point, bright or dim.</summary>
            public List<object> FocusPointGainList { get; } = new List<object>();

            /// <summary>The arrow beside those marks. A child's education has another name for it.</summary>
            public bool HasIncreasedInCurrentStage { get; set; }
        }

        [StandsFor("TaleWorlds.Core.SkillObject")]
        private sealed class FakeSkill
        {
            public string? Name { get; set; }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();

        /// <summary>The panel as the game fills it: six attributes, each with its skills, and the skills of no attribute after them.</summary>
        private static FakeGainedProperties Panel()
        {
            var panel = new FakeGainedProperties();
            Group(panel, "Vigor: 2", ("One Handed", 0), ("Two Handed", 0), ("Polearm", 0));
            Group(panel, "Control: 3", ("Bow", 1), ("Crossbow", 0), ("Throwing", 0));
            Group(panel, "Endurance: 2", ("Riding", 0), ("Athletics", 0), ("Smithing", 0));
            Group(panel, "Cunning: 2", ("Scouting", 0), ("Tactics", 0), ("Roguery", 0));
            Group(panel, "Social: 6", ("Charm", 2), ("Leadership", 1), ("Trade", 0));
            Group(panel, "Intelligence: 2", ("Steward", 0), ("Medicine", 0), ("Engineering", 0));
            panel.OtherSkills.Add(Skill("Mariner", 1));
            return panel;
        }

        private static void Group(FakeGainedProperties panel, string attribute, params (string Name, int Focus)[] skills)
        {
            var group = new FakeGainGroup { Attribute = new FakeGainedAttribute { NameText = attribute } };
            group.Skills.AddRange(skills.Select(skill => Skill(skill.Name, skill.Focus)));
            panel.GainGroups.Add(group);
        }

        private static FakeGainedSkill Skill(string name, int focus)
        {
            var skill = new FakeGainedSkill { SkillObj = new FakeSkill { Name = name } };
            skill.FocusPointGainList.AddRange(Enumerable.Range(0, focus).Select(_ => new object()));
            return skill;
        }

        /// <summary>The real declaration of the stage the fake stands for, through the real coordinator; what F1 says on it.</summary>
        private string Summary(object stage, string stageType, string movie)
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(stage.GetType().FullName!, real.Find(Creation + stageType)!);
            var coordinator = new NarrationCoordinator(_reader, registry, Log);
            coordinator.OnMovieLoaded(movie, stage);
            coordinator.Tick();
            _reader.Announced.Clear();

            coordinator.ReadSummary();

            return string.Join(" | ", _reader.Announced.Select(line => line.Text));
        }

        private const string ThePanel =
            "Vigor: 2, Control: 3, Endurance: 2, Cunning: 2, Social: 6, Intelligence: 2. Focus points: Bow 1, Charm 2, Leadership 1, Mariner 1.";

        [Fact]
        public void On_a_step_of_the_story_F1_reads_the_panel_as_the_screen_adds_it_up()
        {
            var story = new FakeStory { GainedPropertiesController = Panel() };

            Assert.Equal(ThePanel, Summary(story, "CharacterCreationNarrativeStageVM", "CharacterCreationNarrativeStage"));
        }

        [Fact]
        public void On_the_review_F1_reads_the_same_panel()
        {
            var review = new FakeReview { GainedPropertiesController = Panel() };

            Assert.Equal(ThePanel, Summary(review, "CharacterCreationReviewStageVM", "CharacterCreationReviewStage"));
        }

        /// <summary>
        /// Round 161, the owner's answer to Q106: the screen has an arrow beside what the choice of the
        /// step gives, an attribute and a skill's focus points each by itself, and F1 says
        /// "increased" there, as it does for a child. The review shows the last step's arrows.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void What_the_screen_marks_with_an_arrow_says_that_it_increased(bool onTheReview)
        {
            FakeGainedProperties panel = Panel();
            FakeGainGroup social = panel.GainGroups[4];
            social.Attribute!.HasIncreasedInCurrentStage = true;
            social.Skills[0].HasIncreasedInCurrentStage = true;
            panel.OtherSkills[0].HasIncreasedInCurrentStage = true;

            Assert.Equal(
                "Vigor: 2, Control: 3, Endurance: 2, Cunning: 2, Social: 6 increased, Intelligence: 2. "
                    + "Focus points: Bow 1, Charm 2 increased, Leadership 1, Mariner 1 increased.",
                onTheReview
                    ? Summary(new FakeReview { GainedPropertiesController = panel }, "CharacterCreationReviewStageVM", "CharacterCreationReviewStage")
                    : Summary(new FakeStory { GainedPropertiesController = panel }, "CharacterCreationNarrativeStageVM", "CharacterCreationNarrativeStage"));
        }

        /// <summary>
        /// Round 164. Beside the panel a step shows a picture for each trait that the answers so far
        /// have given (CharacterCreationNarrativeStage.xml, read from the game's files, v1.5.7). The
        /// review has the panel and no such pictures, though the game fills the list there too.
        /// </summary>
        [Fact]
        public void On_a_step_F1_names_the_traits_as_well_and_on_the_review_it_does_not()
        {
            FakeGainedProperties panel = Panel();
            panel.GainedTraits.Add(new FakeEncyclopediaTrait("Valor", "Valor", 1));
            panel.GainedTraits.Add(new FakeEncyclopediaTrait("Calculating", "Calculating", 1));

            Assert.Equal(
                ThePanel + " Traits: Valor 1, Calculating 1.",
                Summary(new FakeStory { GainedPropertiesController = panel }, "CharacterCreationNarrativeStageVM", "CharacterCreationNarrativeStage"));
            Assert.Equal(
                ThePanel,
                Summary(new FakeReview { GainedPropertiesController = panel }, "CharacterCreationReviewStageVM", "CharacterCreationReviewStage"));
        }

        [Fact]
        public void Before_any_focus_point_the_panel_has_its_attributes_alone()
        {
            var panel = new FakeGainedProperties();
            Group(panel, "Vigor: 2", ("One Handed", 0));
            Group(panel, "Social: 2", ("Charm", 0));

            Assert.Equal("Vigor: 2, Social: 2.", Summary(new FakeStory { GainedPropertiesController = panel }, "CharacterCreationNarrativeStageVM", "CharacterCreationNarrativeStage"));
        }
    }
}
