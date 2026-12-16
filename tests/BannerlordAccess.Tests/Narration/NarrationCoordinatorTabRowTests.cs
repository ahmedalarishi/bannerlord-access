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
    /// A screen whose list begins with its tab row can say so (round 146, the mod's own
    /// options): Tab and Shift plus Tab then set the cursor on that row, so that what is
    /// read next is the new tab from its top. Where the game's keys turn the tab too, the
    /// cursor has gone there since round 122 (NarrationCoordinatorTabChangeTests). A
    /// screen that declares nothing keeps the cursor where it stood, as before.
    /// </summary>
    public class NarrationCoordinatorTabRowTests
    {
        private static readonly string[] Tabs = { "Sound", "Scenes" };

        private sealed class FakeTabbed
        {
            public int Tab { get; set; }

            /// <summary>False while the screen refuses a turn.</summary>
            public bool Turns { get; set; } = true;
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeTabbed _screen = new FakeTabbed();
        private readonly NarrationCoordinator _coordinator;

        public NarrationCoordinatorTabRowTests()
        {
            _coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void Show(bool tabRowFirst)
        {
            _registry.Register(typeof(FakeTabbed).FullName!, new ScreenDescriptor("Options")
            {
                CustomListSource = (_, __) => PanelRow.ToSource(Rows),
                TabSwitch = (_, __, direction) => Turn(direction),
                TabAnnounce = (_, __) => TabLine(),
                TabRowFirst = tabRowFirst,
            });
            _coordinator.OnMovieLoaded("Options", _screen);
        }

        private string TabLine() => $"{Tabs[_screen.Tab]} tab, {_screen.Tab + 1} of 2";

        private bool Turn(int direction)
        {
            if (!_screen.Turns)
            {
                return false;
            }

            _screen.Tab = (_screen.Tab + direction + Tabs.Length) % Tabs.Length;
            return true;
        }

        private List<PanelRow> Rows() => new List<PanelRow>
        {
            new PanelRow(TabLine, adjust: direction => Turn(direction) ? TabLine() : null),
            new PanelRow(() => "First row of " + Tabs[_screen.Tab]),
            new PanelRow(() => "Second row of " + Tabs[_screen.Tab]),
        };

        private List<string> SaidDuring(Action action)
        {
            int before = _screenReader.Announced.Count;
            action();
            _coordinator.Tick();
            return _screenReader.Announced.Skip(before).Select(one => one.Text).ToList();
        }

        [Fact]
        public void With_the_tab_row_declared_first_a_turn_by_tab_sets_the_cursor_on_it()
        {
            Show(tabRowFirst: true);
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            Assert.Equal("First row of Sound, 2 of 3", _screenReader.Announced.Last().Text);

            Assert.Equal(new[] { "Scenes tab, 2 of 2" }, SaidDuring(_coordinator.NextTab));
            Assert.Equal(AnnouncementPriority.Interrupt, _screenReader.Announced.Last().Priority);

            // The cursor stands on the tab row: the next row down is the tab's first.
            Assert.Equal(new[] { "First row of Scenes, 2 of 3" }, SaidDuring(_coordinator.MoveNext));

            Assert.Equal(new[] { "Sound tab, 1 of 2" }, SaidDuring(_coordinator.PreviousTab));
            Assert.Equal(new[] { "First row of Sound, 2 of 3" }, SaidDuring(_coordinator.MoveNext));
        }

        [Fact]
        public void From_above_the_list_a_turn_by_tab_sets_the_cursor_on_the_tab_row_too()
        {
            Show(tabRowFirst: true);

            Assert.Equal(new[] { "Scenes tab, 2 of 2" }, SaidDuring(_coordinator.NextTab));

            Assert.Equal(new[] { "First row of Scenes, 2 of 3" }, SaidDuring(_coordinator.MoveNext));
        }

        [Fact]
        public void On_the_tab_row_the_arrows_turn_and_the_cursor_stays_on_it()
        {
            Show(tabRowFirst: true);
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Scenes tab, 2 of 2" }, SaidDuring(() => _coordinator.AdjustCurrent(+1)));

            Assert.Equal(new[] { "First row of Scenes, 2 of 3" }, SaidDuring(_coordinator.MoveNext));
        }

        [Fact]
        public void A_turn_that_the_screen_refuses_says_nothing_and_moves_nothing()
        {
            Show(tabRowFirst: true);
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            _screen.Turns = false;

            Assert.Empty(SaidDuring(_coordinator.NextTab));

            Assert.Equal(new[] { "Second row of Sound, 3 of 3" }, SaidDuring(_coordinator.MoveNext));
        }

        [Fact]
        public void A_screen_that_declares_nothing_keeps_the_cursor_where_it_stood()
        {
            Show(tabRowFirst: false);
            _coordinator.MoveNext();
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Scenes tab, 2 of 2" }, SaidDuring(_coordinator.NextTab));

            Assert.Equal(new[] { "Second row of Scenes, 3 of 3" }, SaidDuring(_coordinator.MoveNext));
        }
    }
}
