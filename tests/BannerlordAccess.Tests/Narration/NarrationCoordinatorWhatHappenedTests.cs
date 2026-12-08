using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What came of a press that the game answered with a question of its own (round 122).
    /// Smelting a weapon locked in the inventory brings a Yes or No dialog, and the weapon is
    /// smelted inside that dialog's answer, where no row of the smithy is there to speak. So
    /// the list is asked once its screen is in front again.
    /// </summary>
    public class NarrationCoordinatorWhatHappenedTests
    {
        private sealed class FakeSmithy
        {
        }

        private sealed class FakeQuestion
        {
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeQuestion _question = new FakeQuestion();
        private string? _outcome;
        private bool _available = true;

        private NarrationCoordinator Open()
        {
            _registry.Register(typeof(FakeSmithy).FullName!, new ScreenDescriptor("Smithy")
            {
                CustomListSource = (_, __) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Smelt",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => { },
                    whatHappened: () =>
                    {
                        string? outcome = _outcome;
                        _outcome = null;
                        return outcome;
                    }),
            });
            _registry.Register(typeof(FakeQuestion).FullName!, new ScreenDescriptor("Question"));
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Crafting", new FakeSmithy(), () => _available);
            coordinator.Tick();
            return coordinator;
        }

        [Fact]
        public void TheOutcomeWaitsForItsScreen_AndIsSaidOnceBehindTheRest()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.OnMovieLoaded("SingleQuery", _question);
            _outcome = "Smelted, 1 left.";
            coordinator.Tick();
            Assert.DoesNotContain(_screenReader.Announced, said => said.Text == "Smelted, 1 left.");

            coordinator.OnMovieReleased(_question);
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(("Smelted, 1 left.", AnnouncementPriority.High), _screenReader.Announced.Last());
            Assert.Single(_screenReader.Announced, said => said.Text == "Smelted, 1 left.");
        }

        [Fact]
        public void ACoveredScreenIsNotAsked()
        {
            NarrationCoordinator coordinator = Open();
            _available = false;
            _outcome = "Smelted, 1 left.";

            coordinator.Tick();

            Assert.Equal("Smelted, 1 left.", _outcome);
        }
    }
}
