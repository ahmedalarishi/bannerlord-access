using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 70: inside deployment missions U is the campaign fleet key (the game
    /// answered every press with "Can't access fleet menu right now!" in the field),
    /// so a screen can leave bare U to the game; Ctrl+Space stays the alternate
    /// action everywhere.
    /// </summary>
    public class NarrationCoordinatorAlternateKeyTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        [Fact]
        public void ScreensCanLeaveBareUToTheGame()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Battle deployment")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                SuppressBareAlternateAction = true,
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            Assert.False(coordinator.BareAlternateActionSuppressed);

            coordinator.OnMovieLoaded("OrderOfBattle", new FakeCultureStage());

            Assert.True(coordinator.BareAlternateActionSuppressed);
        }

        [Fact]
        public void OrdinaryScreensKeepBareU()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Inventory")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));

            coordinator.OnMovieLoaded("Inventory", new FakeCultureStage());

            Assert.False(coordinator.BareAlternateActionSuppressed);
        }
    }
}
