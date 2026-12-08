using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 118: a list that holds something open in the game lets it go once the player's
    /// focus has left it. The settlement panel's party popup holds the game's time still
    /// while it is open, so Slash back to the menu, or any screen that opens above the
    /// panel, must close it. The coordinator asks on its per-frame upkeep, once each time
    /// the focus leaves.
    /// </summary>
    public class NarrationCoordinatorLeaveTests
    {
        private sealed class FakeMenu
        {
            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Leave") };
        }

        private sealed class FakePanel
        {
            public int Leaves { get; set; }
        }

        private sealed class FakePauseMenu
        {
            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Return to Game") };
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
        private readonly FakePanel _panel = new FakePanel();

        /// <summary>A settlement menu with its panel beside it, the menu in focus.</summary>
        private NarrationCoordinator Open()
        {
            _registry.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
            });
            _registry.Register(typeof(FakePanel).FullName!, new ScreenDescriptor("Settlement panel")
            {
                SidePanelOf = "Menu",
                CustomListSource = (viewModel, _) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Caravan of Ector, 23",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => { },
                    leave: () => ((FakePanel)viewModel).Leaves++),
            });
            _registry.Register(typeof(FakePauseMenu).FullName!, new ScreenDescriptor("Pause menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
            coordinator.OnMovieLoaded("SettlementOverlay", _panel);
            coordinator.Tick();
            return coordinator;
        }

        [Fact]
        public void Slash_back_to_the_menu_lets_the_panel_go_once_each_time()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();
            coordinator.Tick();
            Assert.Equal(0, _panel.Leaves);

            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();
            coordinator.Tick();
            Assert.Equal(1, _panel.Leaves);

            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();
            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();
            Assert.Equal(2, _panel.Leaves);
        }

        [Fact]
        public void A_screen_that_opens_above_the_panel_lets_it_go()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();

            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu());
            coordinator.Tick();

            Assert.Equal(1, _panel.Leaves);
        }

        [Fact]
        public void A_panel_whose_screen_is_gone_is_not_asked_to_let_go()
        {
            // The game's own teardown closes what the panel held open.
            NarrationCoordinator coordinator = Open();
            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();

            coordinator.OnMovieReleased(_panel);
            coordinator.Tick();

            Assert.Equal(0, _panel.Leaves);
        }

        [Fact]
        public void A_panel_that_never_had_the_focus_is_never_asked()
        {
            NarrationCoordinator coordinator = Open();

            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu());
            coordinator.Tick();

            Assert.Equal(0, _panel.Leaves);
        }
    }
}
