using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The objective at the top left of a raid on a hideout and of a prison break (round 149,
    /// from a log: "No descriptor" where the game said what to do). The real registration runs
    /// over a fake that changes as the game's panel does: an objective sets the flag, the title
    /// and the text in one update, and the count right after (MissionObjectiveVM, v1.5.7).
    /// </summary>
    public class MissionObjectivePanelTests : ScreenBuilderTests
    {
        private const string PanelType = "TaleWorlds.MountAndBlade.ViewModelCollection.Missions.Objective.MissionObjectiveVM";

        [StandsFor(PanelType)]
        private sealed class FakeObjective
        {
            public bool IsEnabled { get; set; }

            public string? Title { get; set; }

            public string? Description { get; set; }

            public bool HasProgress { get; set; }

            public int CurrentProgress { get; set; }

            public int RequiredProgress { get; set; }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeObjective _panel = new FakeObjective();
        private readonly NarrationCoordinator _coordinator;

        public MissionObjectivePanelTests()
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeObjective).FullName!, real.Find(PanelType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
            _coordinator.OnMovieLoaded("MissionObjectives", _panel);
        }

        private string[] Said => _reader.Announced.Select(spoken => spoken.Text).ToArray();

        /// <summary>One update of the game's, with a change event for each thing that is another than before.</summary>
        private void Frame(string? title, string? text, int count = 0, int of = 0)
        {
            void Set(string property, object? value)
            {
                var info = typeof(FakeObjective).GetProperty(property)!;
                if (!Equals(info.GetValue(_panel), value))
                {
                    info.SetValue(_panel, value);
                    _coordinator.OnViewModelPropertyChanged(_panel, property);
                }
            }

            Set(nameof(FakeObjective.IsEnabled), title != null);
            if (title != null)
            {
                // Without an objective the game leaves the words of the last one where they are.
                Set(nameof(FakeObjective.Title), title);
                Set(nameof(FakeObjective.Description), text);
                Set(nameof(FakeObjective.HasProgress), of > 0);
                Set(nameof(FakeObjective.CurrentProgress), count);
                Set(nameof(FakeObjective.RequiredProgress), of);
            }

            _coordinator.SpeakOverlaysThatChanged();
        }

        private void NoObjective() => Frame(title: null, text: null);

        [Fact]
        public void Before_there_is_an_objective_nothing_is_said_and_no_screen_is_opened()
        {
            Assert.Empty(Said);
            Assert.False(_coordinator.HasActiveNavigation);
        }

        [Fact]
        public void An_objective_is_one_line_that_cuts_nothing_off()
        {
            Frame("Locate the Main Camp", "Sneak your way through the sentries.");

            Assert.Equal(
                ("Objective. Locate the Main Camp. Sneak your way through the sentries.", AnnouncementPriority.Normal),
                _reader.Announced.Single());
        }

        [Fact]
        public void The_next_objective_is_said_and_then_its_count_alone()
        {
            Frame("Locate the Main Camp", "Sneak your way through the sentries.");
            Frame("Clear the Main Camp", "Clear the main camp with your troops.", count: 0, of: 12);
            Frame("Clear the Main Camp", "Clear the main camp with your troops.", count: 0, of: 12);
            Frame("Clear the Main Camp", "Clear the main camp with your troops.", count: 3, of: 12);

            Assert.Equal(
                new[]
                {
                    "Objective. Locate the Main Camp. Sneak your way through the sentries.",
                    "Objective. Clear the Main Camp. Clear the main camp with your troops. 0 of 12",
                    "3 of 12",
                },
                Said);
        }

        [Fact]
        public void The_objectives_key_reads_it_whole_at_any_time()
        {
            Frame("Clear the Main Camp", "Clear the main camp with your troops.", count: 3, of: 12);
            _reader.Announced.Clear();
            _coordinator.AnnounceOverlays();

            Assert.Equal(new[] { "Objective. Clear the Main Camp. Clear the main camp with your troops. 3 of 12" }, Said);
        }

        /// <summary>The game takes the panel away and leaves the words in it.</summary>
        [Fact]
        public void One_that_is_over_is_gone_and_the_same_one_is_said_anew()
        {
            Frame("Win the Duel", "Win the duel against the bandit boss.");
            _reader.Announced.Clear();
            NoObjective();
            Assert.Empty(Said);
            _coordinator.AnnounceOverlays();
            Assert.Equal(new[] { "No objectives." }, Said);

            Frame("Win the Duel", "Win the duel against the bandit boss.");
            Assert.Equal("Objective. Win the Duel. Win the duel against the bandit boss.", Said.Last());
        }

        [Fact]
        public void One_that_a_held_key_cut_off_is_said_again_with_the_count_that_came_after_it()
        {
            Frame("Clear the Main Camp", "Clear the main camp with your troops.", count: 0, of: 12);
            _coordinator.SayAgainWhatAKeyCutOff(1f);
            Frame("Clear the Main Camp", "Clear the main camp with your troops.", count: 1, of: 12);
            _coordinator.SayAgainWhatAKeyCutOff(2f);
            _reader.Announced.Clear();
            _coordinator.SayAgainWhatAKeyCutOff(null);

            Assert.Equal(new[] { "Objective. Clear the Main Camp. Clear the main camp with your troops. 1 of 12" }, Said);
        }
    }
}
