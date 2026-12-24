using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The warning at the edge of a scene's area (round 149). The game gives the player ten
    /// seconds outside it, and then takes them out of the scene. The real registration runs over a
    /// fake that changes as the game's window does: the flag and the count of ten come in one
    /// update, the count then changes once a second, and the flag goes when the player is back,
    /// and also when they fall (MissionBoundaryCrossingHandler and BoundaryCrossingVM, v1.5.7).
    /// </summary>
    public class AreaEdgePanelTests : ScreenBuilderTests
    {
        private const string WindowType = "TaleWorlds.MountAndBlade.ViewModelCollection.BoundaryCrossingVM";

        private const string Warning = "You are leaving the area!";

        [StandsFor(WindowType)]
        private sealed class FakeWindow
        {
            public bool Show { get; set; }

            public string? WarningText { get; set; } = string.Empty;

            public int Countdown { get; set; }
        }

        private static readonly AreaEdge BehindToTheLeft = AreaEdge.Outside(-2f, -2.2f, headingX: 0f, headingY: 1f);

        private static readonly AreaEdge Ahead = AreaEdge.Outside(0f, 6f, headingX: 0f, headingY: 1f);

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeWindow _window = new FakeWindow();
        private readonly NarrationCoordinator _coordinator;
        private Func<AreaEdge?> _edge = () => AreaEdge.Inside;

        public AreaEdgePanelTests()
        {
            var real = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(real, new ModSettings(), noGame, noGame, noGame, noGame, readAreaEdge: () => _edge());
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeWindow).FullName!, real.Find(WindowType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
            _coordinator.OnMovieLoaded("BoundaryCrossing", _window);
        }

        private string[] Said => _reader.Announced.Select(line => line.Text).ToArray();

        private void Changed(string property) => _coordinator.OnViewModelPropertyChanged(_window, property);

        private void Seconds(int left)
        {
            _window.Countdown = left;
            Changed(nameof(FakeWindow.Countdown));
            _coordinator.SpeakOverlaysThatChanged();
        }

        private void StepOut(AreaEdge? edge)
        {
            _edge = () => edge;
            TheWindowComes();
        }

        private void TheWindowComes()
        {
            _window.WarningText = Warning;
            _window.Show = true;
            Changed(nameof(FakeWindow.Show));
            Seconds(10);
        }

        private void TheWindowGoes(AreaEdge? edge)
        {
            _edge = () => edge;
            TheWindowGoes();
        }

        private void TheWindowGoes()
        {
            _window.Show = false;
            Changed(nameof(FakeWindow.Show));
            _coordinator.SpeakOverlaysThatChanged();
        }

        private void AKeyIsHeldAndThenUp(Action meanwhile)
        {
            _coordinator.SayAgainWhatAKeyCutOff(1f);
            meanwhile();
            _coordinator.SayAgainWhatAKeyCutOff(2f);
            _reader.Announced.Clear();
            _coordinator.SayAgainWhatAKeyCutOff(null);
            _coordinator.SayAgainWhatAKeyCutOff(null);
        }

        [Fact]
        public void Inside_nothing_is_said_and_no_screen_is_opened()
        {
            _coordinator.SpeakOverlaysThatChanged();

            Assert.Empty(Said);
            Assert.False(_coordinator.HasActiveNavigation);
        }

        [Fact]
        public void One_step_outside_says_the_warning_the_seconds_and_the_way_back_and_waits_for_nothing()
        {
            StepOut(BehindToTheLeft);

            Assert.Equal(
                ("You are leaving the area! 10 seconds. Back: behind you to the left, 3 meters", AnnouncementPriority.Interrupt),
                _reader.Announced.Single());
        }

        /// <summary>The way back is another one at every second: the player walks.</summary>
        [Fact]
        public void The_last_five_seconds_are_counted_and_cut_nothing_off()
        {
            StepOut(BehindToTheLeft);
            _reader.Announced.Clear();
            for (int left = 9; left >= 0; left--)
            {
                float meters = 12f - left;
                _edge = () => AreaEdge.Outside(0f, -meters, headingX: 0f, headingY: 1f);
                Seconds(left);
            }

            Assert.Equal(new[] { "5", "4", "3", "2", "1" }, Said);
            Assert.All(_reader.Announced, line => Assert.Equal(AnnouncementPriority.Normal, line.Priority));
        }

        [Fact]
        public void Back_inside_is_said_at_once()
        {
            StepOut(BehindToTheLeft);
            Seconds(9);
            _reader.Announced.Clear();
            TheWindowGoes(AreaEdge.Inside);

            Assert.Equal(("Back inside.", AnnouncementPriority.Interrupt), _reader.Announced.Single());
        }

        /// <summary>The game takes the window away then as well, and at the scene's end.</summary>
        [Fact]
        public void Who_falls_outside_is_not_back_inside()
        {
            StepOut(BehindToTheLeft);
            _reader.Announced.Clear();
            TheWindowGoes(null);

            Assert.Empty(Said);
        }

        /// <summary>The scene is over, or the player is out again by the time the scene is asked.</summary>
        [Fact]
        public void Nor_is_who_still_stands_outside()
        {
            StepOut(BehindToTheLeft);
            _reader.Announced.Clear();
            TheWindowGoes(BehindToTheLeft);

            Assert.Empty(Said);
        }

        [Fact]
        public void The_next_time_it_is_said_whole_again()
        {
            StepOut(BehindToTheLeft);
            TheWindowGoes(AreaEdge.Inside);
            _reader.Announced.Clear();
            StepOut(Ahead);

            Assert.Equal(new[] { "You are leaving the area! 10 seconds. Back: straight ahead, 6 meters" }, Said);
        }

        [Fact]
        public void The_objectives_key_reads_it_anew()
        {
            StepOut(BehindToTheLeft);
            Seconds(7);
            _edge = () => Ahead;
            _reader.Announced.Clear();
            _coordinator.AnnounceOverlays();
            Assert.Equal(new[] { "You are leaving the area! 7 seconds. Back: straight ahead, 6 meters" }, Said);

            TheWindowGoes(AreaEdge.Inside);
            _reader.Announced.Clear();
            _coordinator.AnnounceOverlays();
            Assert.Equal(new[] { "No objectives." }, Said);
        }

        /// <summary>Who walks over the edge holds a key, and the screen reader stops at its every repeat.</summary>
        [Fact]
        public void What_the_walking_key_cut_off_is_said_again_as_it_stands_by_then()
        {
            AKeyIsHeldAndThenUp(() =>
            {
                StepOut(BehindToTheLeft);
                Seconds(5);
                Seconds(4);
                _edge = () => Ahead;
            });

            Assert.Equal(
                ("You are leaving the area! 4 seconds. Back: straight ahead, 6 meters", AnnouncementPriority.Again),
                _reader.Announced.Single());
        }

        [Fact]
        public void So_is_that_the_player_is_back_inside()
        {
            StepOut(BehindToTheLeft);
            _coordinator.SayAgainWhatAKeyCutOff(null);
            AKeyIsHeldAndThenUp(() => TheWindowGoes(AreaEdge.Inside));

            Assert.Equal(("Back inside.", AnnouncementPriority.Again), _reader.Announced.Single());
        }

        [Fact]
        public void Nothing_is_said_again_to_who_fell_outside()
        {
            AKeyIsHeldAndThenUp(() =>
            {
                StepOut(BehindToTheLeft);
                TheWindowGoes(null);
            });

            Assert.Empty(Said);
        }

        [Fact]
        public void Where_the_edge_cannot_be_asked_the_warning_is_said_without_the_way()
        {
            StepOut(null);

            Assert.Equal(new[] { "You are leaving the area! 10 seconds" }, Said);
        }

        [Fact]
        public void A_scene_that_fails_to_answer_takes_nothing_of_the_warning_with_it()
        {
            void TheLogSaysWhatFailed()
            {
                string[] errors = TakeErrors();
                Assert.NotEmpty(errors);
                Assert.All(errors, error => Assert.Contains("edge of the area", error));
            }

            _edge = () => throw new InvalidOperationException("The scene is gone.");
            TheWindowComes();
            Assert.Equal(new[] { "You are leaving the area! 10 seconds" }, Said);
            TheLogSaysWhatFailed();

            TheWindowGoes();
            Assert.Single(Said);
            TheLogSaysWhatFailed();
        }
    }
}
