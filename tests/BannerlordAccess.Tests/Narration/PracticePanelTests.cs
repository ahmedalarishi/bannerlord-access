using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The panel of the arena's practice fight (round 129): the opponents beaten, the
    /// opponents remaining and what was earned, at the top left while the player fights.
    /// The real registration runs through the real coordinator here, over a fake that
    /// changes its lines as the game's view model does: the flag first, then the lines one
    /// after another inside one update, each with its change event and only when it
    /// changed (MissionArenaPracticeFightVM.Tick, v1.5.7).
    /// </summary>
    public class PracticePanelTests : ScreenBuilderTests
    {
        private const string PanelType = "SandBox.ViewModelCollection.Missions.MissionArenaPracticeFightVM";

        /// <summary>The picture of a coin that the game puts behind what was earned.</summary>
        private const string CoinPicture = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";

        [StandsFor(PanelType)]
        private sealed class FakePracticePanel
        {
            public string? OpponentsBeatenText { get; set; }

            public string? OpponentsRemainingText { get; set; }

            public string? PrizeText { get; set; }

            public bool IsPlayerPracticing { get; set; }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakePracticePanel _panel = new FakePracticePanel();
        private readonly NarrationCoordinator _coordinator;

        public PracticePanelTests()
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakePracticePanel).FullName!, real.Find(PanelType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
            _coordinator.OnMovieLoaded("ArenaPracticeFight", _panel);
        }

        /// <summary>One update of the game's view model, and then the mod's upkeep of the frame.</summary>
        private void Frame(bool practicing, int beaten, int remaining, int earned)
        {
            GameUpdate(_panel, practicing, beaten, remaining, earned);
            _coordinator.SpeakOverlaysThatChanged();
        }

        /// <summary>One update of the game's view model: the game's order, and an event for each line that changed.</summary>
        private void GameUpdate(FakePracticePanel panel, bool practicing, int beaten, int remaining, int earned)
        {
            if (panel.IsPlayerPracticing != practicing)
            {
                panel.IsPlayerPracticing = practicing;
                _coordinator.OnViewModelPropertyChanged(panel, "IsPlayerPracticing");
            }

            string beatenText = $"Beaten opponent: {beaten}";
            if (panel.OpponentsBeatenText != beatenText)
            {
                panel.OpponentsBeatenText = beatenText;
                _coordinator.OnViewModelPropertyChanged(panel, "OpponentsBeatenText");
            }

            string remainingText = $"Remaining opponent: {remaining}";
            if (panel.OpponentsRemainingText != remainingText)
            {
                panel.OpponentsRemainingText = remainingText;
                _coordinator.OnViewModelPropertyChanged(panel, "OpponentsRemainingText");
            }

            string prizeText = $"Earned: {earned}{CoinPicture}";
            if (panel.PrizeText != prizeText)
            {
                panel.PrizeText = prizeText;
                _coordinator.OnViewModelPropertyChanged(panel, "PrizeText");
            }
        }

        private string[] Said() => _reader.Announced.Select(spoken => spoken.Text).ToArray();

        [Fact]
        public void TheMovieLoadsWithAHiddenPanel_NothingIsSaid_AndNoScreenIsOpened()
        {
            Assert.Empty(_reader.Announced);
            Assert.False(_coordinator.HasActiveNavigation);
        }

        [Fact]
        public void WhenThePanelComesUp_NothingIsSaid()
        {
            // A round started from the town's menu: the view model's first update sets everything.
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void AnOpponentBeatenByAnother_SaysTheRemainingLine_WithoutCuttingSpeechOff()
        {
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);

            Frame(practicing: true, beaten: 0, remaining: 29, earned: 0);

            Assert.Equal(("Remaining opponent: 29", AnnouncementPriority.Normal), _reader.Announced.Single());
        }

        [Fact]
        public void AnOpponentBeatenByThePlayer_IsOneLine_WithBothCounts()
        {
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);

            Frame(practicing: true, beaten: 1, remaining: 29, earned: 0);

            Assert.Equal(new[] { "Beaten opponent: 1. Remaining opponent: 29" }, Said());
        }

        [Fact]
        public void NothingIsSaidInsideTheGamesOwnUpdate()
        {
            // At the beaten line's own event the remaining line still shows the count before.
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);

            GameUpdate(_panel, practicing: true, beaten: 1, remaining: 29, earned: 0);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void WhatWasEarned_IsNotSaidWhenItChanges()
        {
            Frame(practicing: true, beaten: 2, remaining: 21, earned: 0);

            Frame(practicing: true, beaten: 3, remaining: 20, earned: 5);
            Assert.Equal(new[] { "Beaten opponent: 3. Remaining opponent: 20" }, Said());

            Frame(practicing: true, beaten: 3, remaining: 20, earned: 10);
            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void TheReview_ReadsTheWholePanel_WithWhatWasEarned_AndTheCoinsWord()
        {
            Frame(practicing: true, beaten: 3, remaining: 20, earned: 5);

            _coordinator.AnnounceOverlays();

            Assert.Equal(
                ("Beaten opponent: 3. Remaining opponent: 20. Earned: 5 Denars", AnnouncementPriority.Interrupt),
                _reader.Announced.Single());
        }

        [Fact]
        public void TheReview_DoesNotSwallowAChange()
        {
            Frame(practicing: true, beaten: 3, remaining: 20, earned: 5);

            GameUpdate(_panel, practicing: true, beaten: 3, remaining: 19, earned: 5);
            _coordinator.AnnounceOverlays();
            _coordinator.SpeakOverlaysThatChanged();

            Assert.Equal(
                new[] { "Beaten opponent: 3. Remaining opponent: 19. Earned: 5 Denars", "Remaining opponent: 19" },
                Said());
        }

        [Fact]
        public void TheReviewOfAHiddenPanel_HasNoLineOfThePanel()
        {
            // The game keeps the lines of the hidden panel set: the arena's show fights go on.
            Frame(practicing: false, beaten: 0, remaining: 24, earned: 0);

            _coordinator.AnnounceOverlays();

            Assert.Equal(new[] { "No objectives." }, Said());
        }

        [Fact]
        public void ARoundStartedFromTheArenaMaster_SaysNothing_ThoughTheHiddenPanelShowedAnotherCount()
        {
            // While the player talks to the arena master, the show fights change the hidden
            // panel. The round's first update sets the flag and then the new round's count.
            Frame(practicing: false, beaten: 0, remaining: 30, earned: 0);
            Frame(practicing: false, beaten: 0, remaining: 24, earned: 0);

            TheRoundStartsQuiet_AndSaysItsFirstChange();
        }

        [Fact]
        public void ARoundThatStartsOnTheCountTheHiddenPanelHad_StillSaysItsFirstChange()
        {
            // Right after a round the show fights start at 30 again. A player who takes
            // the next round at once starts on the count the hidden panel shows: the
            // round's first update changes the flag and no line.
            Frame(practicing: false, beaten: 0, remaining: 30, earned: 0);

            TheRoundStartsQuiet_AndSaysItsFirstChange();
        }

        /// <summary>A round's first update says nothing, and the round's first change is said.</summary>
        private void TheRoundStartsQuiet_AndSaysItsFirstChange()
        {
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);
            Assert.Empty(_reader.Announced);

            Frame(practicing: true, beaten: 0, remaining: 29, earned: 0);
            Assert.Equal(new[] { "Remaining opponent: 29" }, Said());
        }

        [Fact]
        public void WhenTheRoundIsOver_ThePanelIsQuiet_AndTheNextRoundStartsQuiet()
        {
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);
            Frame(practicing: true, beaten: 4, remaining: 11, earned: 5);
            _reader.Announced.Clear();

            // The game hides the panel, puts a new character in and starts the show fights again.
            Frame(practicing: false, beaten: 0, remaining: 30, earned: 5);
            Frame(practicing: false, beaten: 0, remaining: 29, earned: 5);
            Assert.Empty(_reader.Announced);

            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);
            Assert.Empty(_reader.Announced);

            Frame(practicing: true, beaten: 1, remaining: 28, earned: 0);
            Assert.Equal(new[] { "Beaten opponent: 1. Remaining opponent: 28" }, Said());
        }

        /// <summary>
        /// Round 149: in a fight a key is down nearly all the time, and the screen reader
        /// breaks off the counts that come meanwhile. They are said together once it is up.
        /// </summary>
        [Fact]
        public void TheCountsAHeldKeyCutOff_AreSaidAgainTogether_WhenItIsUp()
        {
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);
            Frame(practicing: true, beaten: 1, remaining: 29, earned: 0);
            _coordinator.SayAgainWhatAKeyCutOff(2f);
            Frame(practicing: true, beaten: 1, remaining: 28, earned: 0);
            _coordinator.SayAgainWhatAKeyCutOff(3f);
            _reader.Announced.Clear();

            _coordinator.SayAgainWhatAKeyCutOff(null);
            Assert.Equal(("Beaten opponent: 1. Remaining opponent: 28", AnnouncementPriority.Again), _reader.Announced.Single());

            // Heard by now: the next one that is cut off is said again by itself.
            Frame(practicing: true, beaten: 1, remaining: 27, earned: 0);
            _coordinator.SayAgainWhatAKeyCutOff(2f);
            _coordinator.SayAgainWhatAKeyCutOff(null);
            Assert.Equal("Remaining opponent: 27", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ACountThatWasCutOff_IsNotLost_WhenTheNextOneComesAsTheKeyGoesUp()
        {
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);
            Frame(practicing: true, beaten: 1, remaining: 29, earned: 0);
            _coordinator.SayAgainWhatAKeyCutOff(2f);
            Frame(practicing: true, beaten: 1, remaining: 28, earned: 0);
            _coordinator.SayAgainWhatAKeyCutOff(null);

            Assert.Equal("Beaten opponent: 1. Remaining opponent: 28", _reader.Announced.Last().Text);
        }

        [Fact]
        public void EveryPanelCountsForItself()
        {
            // A second visit to the arena is a second view model: what the first one showed
            // last is no measure for it.
            Frame(practicing: true, beaten: 0, remaining: 30, earned: 0);
            var second = new FakePracticePanel();
            _coordinator.OnMovieLoaded("ArenaPracticeFight", second);

            GameUpdate(second, practicing: true, beaten: 0, remaining: 29, earned: 0);
            _coordinator.SpeakOverlaysThatChanged();
            Assert.Empty(_reader.Announced);

            GameUpdate(second, practicing: true, beaten: 0, remaining: 28, earned: 0);
            _coordinator.SpeakOverlaysThatChanged();
            Assert.Equal(new[] { "Remaining opponent: 28" }, Said());
        }
    }
}
