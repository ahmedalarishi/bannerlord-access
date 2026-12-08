using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Whether the mod's Enter takes the place of the game's on a screen (round 122, the
    /// owner's answer for the smithy: there the game's Enter would forge, smelt or refine at
    /// once, whichever row is read). A patch on the game's method asks this, so a screen the
    /// mod does not narrate keeps the game's key.
    /// </summary>
    public class NarrationCoordinatorTakesEnterTests
    {
        private sealed class FakeSmithy
        {
            public FakeResult Result { get; } = new FakeResult { IsVisible = true };
        }

        private sealed class FakeResult
        {
            public bool IsVisible { get; set; }
        }

        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeSmithy _smithy = new FakeSmithy();

        private NarrationCoordinator Open(ScreenDescriptor smithy)
        {
            _registry.Register(typeof(FakeSmithy).FullName!, smithy);
            var coordinator = new NarrationCoordinator(new FakeScreenReader(), _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Crafting", _smithy);
            return coordinator;
        }

        /// <summary>A popup over the screen changes nothing: the press that closes one must not reach the game underneath.</summary>
        [Fact]
        public void TheModTakesEnter_WhereItActsOnItsOwnRows_WithAPopupUpToo()
        {
            NarrationCoordinator coordinator = Open(new ScreenDescriptor("Smithy")
            {
                AutoPopups = new[] { ("Result", "IsVisible", new ScreenDescriptor("Weapon crafted")) },
            });

            Assert.True(coordinator.TakesEnterFrom(_smithy));
        }

        [Fact]
        public void TheGameKeepsEnter_WhereTheModLeavesItToTheGame_AndOnAScreenTheModDoesNotKnow()
        {
            NarrationCoordinator coordinator = Open(new ScreenDescriptor("Smithy") { SuppressEnterActivation = true });

            Assert.False(coordinator.TakesEnterFrom(_smithy));
            Assert.False(coordinator.TakesEnterFrom(new FakeSmithy()));
        }
    }
}
