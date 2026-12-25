using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 96 (the user's ask: some sign that the game is loading). In single player
    /// the loading screen is a picture and the game's logo, with no text and no progress
    /// bar, so nothing on it can be read; what can be said is that it is up. Its view
    /// model is loaded once at start and switched on and off by its Enabled flag.
    /// </summary>
    public class LoadingAnnouncementTests
    {
        [StandsFor("TaleWorlds.MountAndBlade.GauntletUI.LoadingWindowViewModel")]
        private sealed class FakeLoadingWindow
        {
            public bool Enabled { get; set; }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLoadingWindow _window = new FakeLoadingWindow();

        private NarrationCoordinator Create()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeLoadingWindow).FullName!, KnownScreens.LoadingWindow);
            var coordinator = new NarrationCoordinator(_reader, registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("LoadingWindow", _window);
            return coordinator;
        }

        private void Switch(NarrationCoordinator coordinator, bool enabled)
        {
            _window.Enabled = enabled;
            coordinator.OnViewModelPropertyChanged(_window, "Enabled");
        }

        [Fact]
        public void TheWindowAttachesInSilenceWhileItIsDown()
        {
            Create();

            Assert.Empty(_reader.Announced);
        }

        /// <summary>Normal priority: what the player was hearing (the row they pressed) is not cut off.</summary>
        [Fact]
        public void WhenTheWindowComesUp_LoadingIsSaid()
        {
            NarrationCoordinator coordinator = Create();

            Switch(coordinator, true);

            Assert.Equal(("Loading.", AnnouncementPriority.Normal), _reader.Announced.Single());
        }

        /// <summary>The screen that follows a load announces itself; the end of the load says nothing.</summary>
        [Fact]
        public void WhenItGoesDown_NothingIsSaid()
        {
            NarrationCoordinator coordinator = Create();
            Switch(coordinator, true);

            Switch(coordinator, false);

            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void EveryLoadIsSaid()
        {
            NarrationCoordinator coordinator = Create();
            Switch(coordinator, true);
            Switch(coordinator, false);

            Switch(coordinator, true);

            Assert.Equal(new[] { "Loading.", "Loading." }, _reader.Announced.Select(a => a.Text).ToArray());
        }

        /// <summary>
        /// Round 150, from the owner's log: a key held to leave a scene cut off "Loading.", the key
        /// came up during the load, and the line was said again after the next key on the menu,
        /// seconds later and joined to the menu's hint. It belongs to the moment the load began.
        /// </summary>
        [Fact]
        public void CutOffByAHeldKey_ItIsNotSaidAgain()
        {
            NarrationCoordinator coordinator = Create();
            coordinator.SayAgainWhatAKeyCutOff(1f);
            Switch(coordinator, true);

            coordinator.SayAgainWhatAKeyCutOff(1.5f);
            coordinator.SayAgainWhatAKeyCutOff(null);

            Assert.Equal(new[] { "Loading." }, _reader.Announced.Select(a => a.Text).ToArray());
        }

        /// <summary>The window owns no keys: screens and the map keep theirs.</summary>
        [Fact]
        public void TheWindowIsNotAScreenOnTheStack()
        {
            NarrationCoordinator coordinator = Create();

            Switch(coordinator, true);

            Assert.False(coordinator.HasActiveNavigation);
        }
    }
}
