using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Whether Escape is kept from the scene underneath a screen (round 155, the owner's word
    /// for a barter: Escape calls it off in a scene too, as on the map). The game opened its
    /// pause menu over the barter there, and the barter's own Escape did nothing. The patch on
    /// the scene's Escape asks this.
    /// </summary>
    public class NarrationCoordinatorSceneEscapeTests
    {
        private sealed class FakeTalk
        {
        }

        private sealed class FakeTable
        {
        }

        private sealed class FakeWindow
        {
        }

        private readonly FakeTalk _talk = new FakeTalk();
        private readonly FakeTable _table = new FakeTable();
        private readonly FakeWindow _window = new FakeWindow();
        private readonly NarrationCoordinator _coordinator;

        public NarrationCoordinatorSceneEscapeTests()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeTalk).FullName!, new ScreenDescriptor("Conversation"));
            registry.Register(typeof(FakeTable).FullName!, new ScreenDescriptor("Barter") { KeepsEscapeFromTheScene = true });
            registry.Register(typeof(FakeWindow).FullName!, new ScreenDescriptor("Options"));
            _coordinator = new NarrationCoordinator(new FakeScreenReader(), registry, new LogService(new FakeLogSink()));
        }

        [Fact]
        public void Escape_is_kept_from_the_scene_while_a_screen_that_asks_for_it_is_open()
        {
            Assert.False(_coordinator.KeepsEscapeFromTheScene);

            _coordinator.OnMovieLoaded("Conversation", _talk);
            Assert.False(_coordinator.KeepsEscapeFromTheScene);

            _coordinator.OnMovieLoaded("Barter", _table);
            Assert.True(_coordinator.KeepsEscapeFromTheScene);

            _coordinator.OnMovieReleased(_table);
            Assert.False(_coordinator.KeepsEscapeFromTheScene);
        }

        /// <summary>What lies over it closes on an Escape of its own, and that press must not open the pause menu as well.</summary>
        [Fact]
        public void It_is_kept_while_something_lies_over_that_screen()
        {
            _coordinator.OnMovieLoaded("Barter", _table);
            _coordinator.OnMovieLoaded("Options", _window);

            Assert.True(_coordinator.KeepsEscapeFromTheScene);
        }

        /// <summary>The game switches a screen off without closing it. The player has not got it then, and the scene's Escape is the only one.</summary>
        [Fact]
        public void It_is_the_scenes_while_that_screen_is_switched_off()
        {
            bool switchedOn = true;
            Func<bool> available = () => switchedOn;
            _coordinator.OnMovieLoaded("Barter", _table, available);
            Assert.True(_coordinator.KeepsEscapeFromTheScene);

            switchedOn = false;

            Assert.False(_coordinator.KeepsEscapeFromTheScene);
        }
    }
}
