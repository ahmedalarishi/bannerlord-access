using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A list of the mod's own that Slash goes on to from a screen, once the screen's panels are
    /// through (round 158, the owner's choice): the map's notices, from a menu that covers the
    /// map. While it has nothing in it, Slash is what it was before.
    /// </summary>
    public class NarrationCoordinatorFurtherListTests
    {
        private sealed class FakeMenu
        {
            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Leave") };
        }

        private sealed class FakePanel
        {
            public List<FakeRow> Rows { get; } = new List<FakeRow> { new FakeRow("Loyalty 54") };
        }

        private sealed class FakeDialog
        {
            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Yes") };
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
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakePanel _panel = new FakePanel();
        private readonly NarrationCoordinator _coordinator;
        private readonly ScreenDescriptor _menusDeclaration;
        private Func<bool> _hasRows = () => true;
        private int _opened;

        public NarrationCoordinatorFurtherListTests()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeMenu).FullName!, _menusDeclaration = new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
                FurtherList = new FurtherList(() => _hasRows() ? "notices" : null, () => _opened++),
            });
            registry.Register(typeof(FakePanel).FullName!, new ScreenDescriptor("Settlement panel")
            {
                SidePanelOf = "Menu",
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
            });
            registry.Register(typeof(FakeDialog).FullName!, new ScreenDescriptor("Dialog")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
            });
            _coordinator = new NarrationCoordinator(_reader, registry, new LogService(_sink));
            _coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
        }

        /// <summary>What a press of the panels' key says, and how often it opened the list.</summary>
        private (string? Said, int Opened) Press(int direction = +1)
        {
            int said = _reader.Announced.Count;
            int opened = _opened;
            _coordinator.CyclePanelFocus(direction);
            return (_reader.Announced.Skip(said).Select(line => line.Text).SingleOrDefault(), _opened - opened);
        }

        [Fact]
        public void BehindTheLastPanel_ComesTheList()
        {
            _coordinator.OnMovieLoaded("SettlementOverlay", _panel);

            Assert.Equal(("Settlement panel.", 0), Press());
            Assert.Equal((null, 1), Press());
        }

        [Fact]
        public void WithoutAPanel_TheListComesAtOnce()
        {
            Assert.Equal((null, 1), Press());
        }

        /// <summary>A panel with nothing to browse is passed by, as it always was.</summary>
        [Fact]
        public void BesideAnEmptyPanel_TheListComesAtOnce()
        {
            _panel.Rows.Clear();
            _coordinator.OnMovieLoaded("SettlementOverlay", _panel);

            Assert.Equal((null, 1), Press());
        }

        [Fact]
        public void WithNothingInTheList_TheKeyIsWhatItWas()
        {
            _hasRows = () => false;
            Assert.Equal((null, 0), Press());

            _coordinator.OnMovieLoaded("SettlementOverlay", _panel);
            Assert.Equal(("Settlement panel.", 0), Press());
            Assert.Equal(("Menu.", 0), Press());
        }

        [Fact]
        public void AListThatCannotBeRead_IsPassedBy_AndTheLogSaysSo()
        {
            _hasRows = () => throw new InvalidOperationException("planted");

            Assert.Equal((null, 0), Press());

            Assert.Contains(_sink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("planted"));
        }

        /// <summary>The other way round, with Shift plus Tab where Tab moves between the panels, stays among them.</summary>
        [Fact]
        public void Backwards_NothingOpens()
        {
            _coordinator.OnMovieLoaded("SettlementOverlay", _panel);

            Assert.Equal(("Settlement panel.", 0), Press(-1));
            Assert.Equal(("Menu.", 0), Press(-1));
        }

        /// <summary>
        /// A menu's Tab is the game's, on the panel beside it too (round 158): there the same
        /// press left the menu and opened the list, or moved to a menu that was going.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhereTabIsTheGames_ItDoesNothingOnThePanelEither(bool isSomethingInTheList)
        {
            _menusDeclaration.SuppressTabFocusCycle = true;
            _hasRows = () => isSomethingInTheList;
            _coordinator.OnMovieLoaded("SettlementOverlay", _panel);
            Press();
            int said = _reader.Announced.Count;

            _coordinator.NextTab();
            _coordinator.PreviousTab();

            Assert.Equal(said, _reader.Announced.Count);
            Assert.Equal(0, _opened);
            _coordinator.MoveNext();
            Assert.Equal("Loyalty 54, 1 of 1", _reader.Announced.Last().Text); // still on the panel
        }

        /// <summary>Beside a screen that leaves Tab to nobody, Tab goes on from the panel as it did.</summary>
        [Fact]
        public void WhereTabIsNotTheGames_ItGoesOnFromThePanel()
        {
            _coordinator.OnMovieLoaded("SettlementOverlay", _panel);
            _coordinator.NextTab();
            Assert.Equal("Settlement panel.", _reader.Announced.Last().Text);

            _coordinator.NextTab();

            Assert.Equal(1, _opened);
        }

        /// <summary>What lies over the menu keeps the keys (round 122), and the menu's list with it.</summary>
        [Fact]
        public void UnderADialog_TheMenusListIsNotReached()
        {
            _coordinator.OnMovieLoaded("SingleQueryPopup", new FakeDialog());

            Assert.Equal((null, 0), Press());
        }
    }
}
