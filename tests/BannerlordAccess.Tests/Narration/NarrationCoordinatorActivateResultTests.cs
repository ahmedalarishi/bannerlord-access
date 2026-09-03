using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 68 mechanics: a source's ActivateForResultAt speaks the activation's own
    /// outcome (a bookmark toggled, a board move made) instead of the row text; a
    /// descriptor's AnnounceBody joins the attach announcement; a companion's live
    /// ViewModel is reachable by name for game-side readers.
    /// </summary>
    public class NarrationCoordinatorActivateResultTests
    {
        private sealed class FakeScreen
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private int _plainActivations;

        private NarrationCoordinator LoadList(string? outcome)
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Screen")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Row",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => _plainActivations++,
                    itemAt: _ => vm,
                    activateForResultAt: _ => outcome),
                AnnounceCurrentAfterActivate = true,
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Movie", new FakeScreen());
            coordinator.MoveNext();
            return coordinator;
        }

        [Fact]
        public void AReportedOutcomeIsSpokenInsteadOfTheRow()
        {
            LoadList("Bookmarked.").ActivateCurrentItem();

            Assert.Equal("Bookmarked.", _reader.Announced.Last().Text);
            Assert.Equal(0, _plainActivations);
        }

        [Fact]
        public void ANullOutcomeFallsThroughToThePlainActivation()
        {
            LoadList(null).ActivateCurrentItem();

            Assert.Equal(1, _plainActivations);
            Assert.DoesNotContain(_reader.Announced, a => a.Text == "Bookmarked.");
        }

        [Fact]
        public void TheAnnounceBodyJoinsTheAttachAnnouncement()
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Board game")
            {
                AnnounceBody = (vm, log) => "Opponent moved from B2 to B3.",
                AttachHint = "Arrows browse.",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));

            coordinator.OnMovieLoaded("Movie", new FakeScreen());

            Assert.Equal("Board game. Opponent moved from B2 to B3. Arrows browse.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ACompanionViewModelIsReachableByNameWhileLive()
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Markers")
            {
                CompanionName = "NameMarker",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            var markers = new FakeScreen();

            coordinator.OnMovieLoaded("NameMarker", markers);

            Assert.Same(markers, coordinator.TryGetCompanionViewModel("NameMarker"));
            Assert.Null(coordinator.TryGetCompanionViewModel("Nothing"));

            coordinator.OnMovieReleased(markers);
            Assert.Null(coordinator.TryGetCompanionViewModel("NameMarker"));
        }
    }
}
