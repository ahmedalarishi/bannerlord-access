using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Tab is the game's universal LEAVE key on game-menu screens (Generic game key 4,
    /// InputKey.Tab, decompile-verified: MapScreen runs the menu's leave option on it —
    /// the field round where Tab closed the town). On those screens our focus cycling
    /// yields Tab to the game and moves to its own key, which drives CyclePanelFocus
    /// directly; everywhere else Tab keeps cycling.
    /// </summary>
    public class NarrationCoordinatorPanelFocusKeyTests
    {
        private sealed class FakeMenu
        {
            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Leave") };
        }

        private sealed class FakePanel
        {
            public List<FakeRow> Rows { get; } = new List<FakeRow> { new FakeRow("Loyalty 54") };
        }

        private sealed class FakeRow
        {
            public FakeRow(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateLoadedCoordinator()
        {
            _registry.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
                SuppressTabFocusCycle = true,
            });
            _registry.Register(typeof(FakePanel).FullName!, new ScreenDescriptor("Settlement panel")
            {
                IsAuxiliary = true,
                AttachHint = "Slash returns to the menu.",
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
            coordinator.OnMovieLoaded("SettlementOverlay", new FakePanel());
            return coordinator;
        }

        [Fact]
        public void TabOnAMenuScreen_YieldsToTheGameAndDoesNotCycle()
        {
            var coordinator = CreateLoadedCoordinator();
            int announced = _reader.Announced.Count;

            coordinator.NextTab(); // the game's leave fires on this key; ours must not act

            Assert.Equal(announced, _reader.Announced.Count);
            coordinator.MoveNext();
            Assert.Equal("Leave, 1 of 1", _reader.Announced.Last().Text); // focus never moved
        }

        [Fact]
        public void ThePanelFocusKey_StillReachesThePanel()
        {
            var coordinator = CreateLoadedCoordinator();

            coordinator.CyclePanelFocus(+1);

            Assert.Equal("Settlement panel. Slash returns to the menu.", _reader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Loyalty 54, 1 of 1", _reader.Announced.Last().Text);
        }
    }
}
