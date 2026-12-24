using System;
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

        private NarrationCoordinator Open(ScreenDescriptor smithy, Func<bool>? keepsKeys = null)
        {
            _registry.Register(typeof(FakeSmithy).FullName!, smithy);
            var coordinator = new NarrationCoordinator(
                new FakeScreenReader(), _registry, new LogService(new FakeLogSink()), keepsKeysFromTheGame: keepsKeys);
            coordinator.OnMovieLoaded("Crafting", _smithy);
            return coordinator;
        }

        private int _pressed;

        /// <summary>A screen that the game closes with Enter, and that takes the key from it for its rows.</summary>
        private ScreenDescriptor ThatTakesEnterFromTheGame() => new ScreenDescriptor("Clan")
        {
            CustomListSource = (_, _) => new ListSource(() => 1, _ => "Talk", _ => false, _ => false, _ => _pressed++),
            SuppressEnterActivation = true,
            TakesScreenKeys = true,
        };

        /// <summary>
        /// Round 162, the owner's choice for the kingdom and the clan screen: the game closes them
        /// with Enter, and the mod takes the key for the row in focus wherever it can keep one from
        /// the game. Where it cannot, Enter stays the game's, or one press would do both.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AScreenThatTakesEnterFromTheGame_HasItForItsRows_WhereAKeyCanBeKept(bool canBeKept)
        {
            NarrationCoordinator coordinator = Open(ThatTakesEnterFromTheGame(), () => canBeKept);
            coordinator.MoveNext();

            coordinator.NoteEnterPressed();
            Assert.Equal(canBeKept, coordinator.TakesEnterFrom(_smithy));
            Assert.Equal(canBeKept, coordinator.NoteEnterReleased());

            Assert.Equal(canBeKept ? 1 : 0, _pressed);
        }

        /// <summary>A popup over it that leaves Enter to the game has the game's Done there, and the row beneath takes no part.</summary>
        [Fact]
        public void APopupOverSuchAScreen_LeavesEnterToTheGame()
        {
            ScreenDescriptor screen = ThatTakesEnterFromTheGame();
            screen.ChildViewModelProperties = new[] { "Result" };
            screen.AutoPopups = new[] { ("Result", "IsVisible", new ScreenDescriptor("Selection") { SuppressEnterActivation = true }) };
            NarrationCoordinator coordinator = Open(screen, () => true);

            Assert.False(coordinator.TakesScreenKeys);
            coordinator.NoteEnterPressed();
            Assert.False(coordinator.NoteEnterReleased());
            Assert.Equal(0, _pressed);
        }

        /// <summary>A popup over the screen changes nothing: the press that closes one must not reach the game underneath.</summary>
        [Fact]
        public void TheModTakesEnter_WhereItActsOnItsOwnRows_WithAPopupUpToo()
        {
            NarrationCoordinator coordinator = Open(new ScreenDescriptor("Smithy")
            {
                ChildViewModelProperties = new[] { "Result" },
                AutoPopups = new[] { ("Result", "IsVisible", new ScreenDescriptor("Weapon crafted")) },
            });

            Assert.True(coordinator.TakesEnterFrom(_smithy));
        }

        /// <summary>That keys can be kept from the game gives Enter to no other screen: it is asked of those alone that take it (round 162).</summary>
        [Theory]
        [InlineData("a screen that leaves it to the game", true)]
        [InlineData("a screen that leaves it to the game", false)]
        [InlineData("the options screen", true)]
        [InlineData("the options screen", false)]
        public void TheGameKeepsEnter_WhereTheModLeavesItToTheGame_AndOnAScreenTheModDoesNotKnow(string screen, bool canBeKept)
        {
            NarrationCoordinator coordinator = Open(
                screen == "the options screen"
                    ? new ScreenDescriptor("Options") { TabbedOptions = new TabbedOptionsDescriptor() }
                    : new ScreenDescriptor("Smithy") { SuppressEnterActivation = true },
                () => canBeKept);

            Assert.False(coordinator.TakesEnterFrom(_smithy));
            Assert.False(coordinator.TakesEnterFrom(new FakeSmithy()));
        }
    }
}
