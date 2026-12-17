using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The objective of the tutorial's training field: each new one is said by itself, and the
    /// objectives' key says it first and then how to leave (round 149). In a game the key
    /// began with the way out, two sentences long, and the objective it was pressed for came last.
    /// The real registration runs here, over a fake of the game's panel.
    /// </summary>
    public class TrainingFieldObjectiveTests : ScreenBuilderTests
    {
        private const string PanelType = "StoryMode.ViewModelCollection.Missions.TrainingFieldObjectivesVM";

        [StandsFor(PanelType)]
        private sealed class FakeObjectives
        {
            /// <summary>The game's text: two lines, the first without a period.</summary>
            public string? LeaveAnyTimeText { get; set; } = "You can leave the training field by holding tab\nYou can return at any time from the campaign map.";

            public string? CurrentObjectiveExplanationText { get; set; } = "Enter a training area.";
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeObjectives _panel = new FakeObjectives();
        private readonly NarrationCoordinator _coordinator;

        public TrainingFieldObjectiveTests()
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeObjectives).FullName!, real.Find(PanelType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
        }

        private string LastSaid => _reader.Announced.Last().Text;

        private void TheObjectiveBecomes(string text)
        {
            _panel.CurrentObjectiveExplanationText = text;
            _coordinator.OnViewModelPropertyChanged(_panel, "CurrentObjectiveExplanationText");
        }

        [Fact]
        public void As_it_comes_up_it_says_the_objective_and_how_to_leave()
        {
            _coordinator.OnMovieLoaded("TrainingFieldObjectives", _panel);

            Assert.Equal("Objective. Enter a training area. " + _panel.LeaveAnyTimeText, LastSaid);
        }

        [Fact]
        public void A_new_objective_is_said_alone()
        {
            _coordinator.OnMovieLoaded("TrainingFieldObjectives", _panel);
            TheObjectiveBecomes("Defend from left.");

            Assert.Equal("Objective. Defend from left.", LastSaid);
        }

        [Fact]
        public void The_key_says_the_objective_before_the_way_out()
        {
            _coordinator.OnMovieLoaded("TrainingFieldObjectives", _panel);
            TheObjectiveBecomes("Defend from left.");
            _coordinator.AnnounceOverlays();

            Assert.Equal("Objective. Defend from left. " + _panel.LeaveAnyTimeText, LastSaid);
        }

        [Fact]
        public void A_panel_without_an_objective_says_the_way_out_and_an_empty_one_nothing()
        {
            _panel.CurrentObjectiveExplanationText = null;
            _coordinator.OnMovieLoaded("TrainingFieldObjectives", _panel);
            Assert.Equal(_panel.LeaveAnyTimeText, LastSaid);

            _reader.Announced.Clear();
            _coordinator.OnMovieLoaded("TrainingFieldObjectives", new FakeObjectives { LeaveAnyTimeText = null, CurrentObjectiveExplanationText = string.Empty });
            Assert.Empty(_reader.Announced);
        }
    }
}
