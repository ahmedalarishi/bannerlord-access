using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The steps of the story in character creation. The real registration runs through the real
    /// coordinator here, over a fake that changes as the game's view model does
    /// (CharacterCreationNarrativeStageVM.RefreshMenu, v1.5.7): one view model hosts every step.
    /// At the next one the answers are cleared and filled again, then the title is set, then the
    /// question, each with its own change event.
    /// </summary>
    public class CharacterCreationStoryTests : ScreenBuilderTests
    {
        private const string StageType = "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationNarrativeStageVM";

        [StandsFor(StageType)]
        private sealed class FakeStage
        {
            public string? Title { get; set; }

            public string? Description { get; set; }

            /// <summary>In large letters beside the answers, until one is chosen (str_char_creation_generic_selection).</summary>
            public string SelectionText => $"Choose your {Title}";

            public string NextStageText => "Next";

            /// <summary>The game writes it anew at each step and at each answer.</summary>
            public bool CanAdvance => SelectionList.Count == 0 || SelectionList.Any(answer => answer.IsSelected);

            public List<FakeAnswer> SelectionList { get; } = new List<FakeAnswer>();
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationOptionVM")]
        private sealed class FakeAnswer
        {
            public string? ActionText { get; set; }

            public bool IsSelected { get; set; }

            public string? DescriptionText { get; set; }

            public string? PositiveEffectText { get; set; }

            public string? NegativeEffectText { get; set; }

            public void ExecuteSelect() => IsSelected = true;
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeStage _stage = new FakeStage();
        private readonly NarrationCoordinator _coordinator;

        public CharacterCreationStoryTests()
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeStage).FullName!, real.Find(StageType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
            Step("Family", "You were born into a family of...", "A baron's retainers", "Merchants", "Farmers");
            _coordinator.OnMovieLoaded("CharacterCreationNarrativeStage", _stage);
            _coordinator.Tick();
            _reader.Announced.Clear();
        }

        private void Step(string title, string question, params string[] answers)
        {
            _stage.SelectionList.Clear();
            _stage.SelectionList.AddRange(answers.Select(answer => new FakeAnswer { ActionText = answer }));
            _stage.Title = title;
            _coordinator?.OnViewModelPropertyChanged(_stage, "Title");
            _stage.Description = question;
            _coordinator?.OnViewModelPropertyChanged(_stage, "Description");
            _coordinator?.Tick();
        }

        /// <summary>From a log (round 149): each heading came twice, at first with the question of the step before.</summary>
        [Fact]
        public void A_new_step_is_said_once_with_its_own_question()
        {
            Step("Early Childhood", "As a child you were noted for...", "your leadership skills.", "your brawn.");

            Assert.Equal(
                new[] { "Character creation. Early Childhood. As a child you were noted for..." },
                _reader.Announced.Select(line => line.Text));
        }

        /// <summary>From the same log: the cursor stayed where it stood in the answers before, and Down went to the second.</summary>
        [Fact]
        public void The_answers_of_a_new_step_are_read_from_the_first()
        {
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            Step("Early Childhood", "As a child you were noted for...", "your leadership skills.", "your brawn.", "your wits.");

            _coordinator.MoveNext();

            Assert.Equal("your leadership skills. 1 of 3", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 164. Enter is the game's, and goes on once an answer is chosen. Before that it does
        /// nothing, and the mod said nothing. It says what the screen writes beside the answers until
        /// one is chosen (SelectionText, CanAdvance, CharacterCreationNarrativeStage.xml, read from
        /// the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void Enter_before_an_answer_is_chosen_says_what_the_step_asks_for()
        {
            Enter();
            Assert.Equal(new[] { "Choose your Family" }, _reader.Announced.Select(line => line.Text));

            _coordinator.MoveNext();
            _coordinator.ActivateCurrentItem();
            _reader.Announced.Clear();
            Enter();
            Assert.Empty(_reader.Announced);
        }

        private void Enter()
        {
            _coordinator.NoteEnterPressed();
            _coordinator.NoteEnterReleased();
        }
    }
}
