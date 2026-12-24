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
    /// Tabs that have no "next tab" method of their own, and tabs that also change on the
    /// game's keys (round 122, the smithy: Q and E switch its three tabs, even under an
    /// open popup). One voice says which tab is up, whichever key switched it, and the
    /// cursor then stands on the list's first row, the tab row. A tab that turns under
    /// something is said once the screen has the keys again.
    /// </summary>
    public class NarrationCoordinatorTabChangeTests
    {
        private static readonly string[] Tabs = { "Smelt", "Forge", "Refine" };

        private sealed class FakePopup
        {
            public bool IsVisible { get; set; }

            public string Title => "Select character for smithing";
        }

        private sealed class FakeSmithy
        {
            public int Tab { get; set; } = 1;

            /// <summary>What the tab has chosen: the game sets it after it has said that the tab changed.</summary>
            public string Chosen { get; set; } = "nothing";

            public FakePopup Popup { get; } = new FakePopup();
        }

        private sealed class FakeOtherScreen
        {
            public string Title => "Encyclopedia";
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeSmithy _smithy = new FakeSmithy();
        private readonly List<string> _sounds = new List<string>();

        /// <summary>What each tab was when the screen was told that it has come up (TabShown).</summary>
        private readonly List<string> _shown = new List<string>();

        private readonly NarrationCoordinator _coordinator;

        public NarrationCoordinatorTabChangeTests()
        {
            _coordinator = new NarrationCoordinator(
                _screenReader, _registry, new LogService(new FakeLogSink()),
                playActivationSound: () => _sounds.Add("click"),
                playGameSound: _sounds.Add);
            _registry.Register(typeof(FakeSmithy).FullName!, new ScreenDescriptor("Smithy")
            {
                CustomListSource = (_, __) => PanelRow.ToSource(Rows),
                TabSwitch = (_, __, direction) => TurnTo(_smithy.Tab + direction),
                TabSound = (_, __) => "tab sound of " + Tabs[_smithy.Tab],
                TabShown = (_, __) => _shown.Add(TabLine()),
                TabAnnounce = (_, __) => TabLine(),
                TabChangeProperty = "MainActionText",
                ChildViewModelProperties = new[] { "Popup" },
                AutoPopups = new[]
                {
                    ("Popup", "IsVisible", new ScreenDescriptor("Smiths")
                    {
                        AnnounceProperties = new[] { "Title" },
                        PopupCanceledAnnouncement = "Canceled.",
                    }),
                },
            });
            _registry.Register(typeof(FakeOtherScreen).FullName!, new ScreenDescriptor("Encyclopedia") { AnnounceProperties = new[] { "Title" } });
            _coordinator.OnMovieLoaded("Crafting", _smithy);
        }

        private string TabLine() => $"{Tabs[_smithy.Tab]} tab, {_smithy.Tab + 1} of 3, {_smithy.Chosen} chosen";

        private List<PanelRow> Rows() => new List<PanelRow>
        {
            new PanelRow(TabLine, adjust: direction => TurnTo(_smithy.Tab + direction) ? null : "No more tabs."),
            new PanelRow(() => "First row of " + Tabs[_smithy.Tab]),
            new PanelRow(() => "Second row of " + Tabs[_smithy.Tab]),
        };

        /// <summary>
        /// What the game does on its own keys, too: its change event comes first, and what
        /// the tab has chosen is set after it, in the same call.
        /// </summary>
        private bool TurnTo(int tab)
        {
            _smithy.Tab = (tab + Tabs.Length) % Tabs.Length;
            _coordinator.OnViewModelPropertyChanged(_smithy, "MainActionText");
            _smithy.Chosen = Tabs[_smithy.Tab] + " thing";
            return true;
        }

        private List<string> SaidDuring(Action action)
        {
            int before = _screenReader.Announced.Count;
            action();
            _coordinator.Tick();
            return _screenReader.Announced.Skip(before).Select(one => one.Text).ToList();
        }

        [Fact]
        public void Tab_and_shift_tab_turn_the_tab_and_it_is_said_once()
        {
            Assert.Equal(new[] { "Refine tab, 3 of 3, Refine thing chosen" }, SaidDuring(_coordinator.NextTab));
            Assert.Equal(new[] { "Forge tab, 2 of 3, Forge thing chosen" }, SaidDuring(_coordinator.PreviousTab));
        }

        /// <summary>The screen can put a tab in order before it is said, once for each turn. Home changes nothing.</summary>
        [Fact]
        public void The_screen_is_told_once_that_a_tab_has_come_up()
        {
            SaidDuring(_coordinator.NextTab);
            SaidDuring(() => TurnTo(0));
            SaidDuring(_coordinator.FocusHeader);

            Assert.Equal(new[] { "Refine tab, 3 of 3, Refine thing chosen", "Smelt tab, 1 of 3, Smelt thing chosen" }, _shown);
        }

        /// <summary>The game's sound for the tab, and not the click on top of it.</summary>
        [Fact]
        public void The_tab_key_plays_the_games_own_sound_for_the_tab()
        {
            _coordinator.NextTab();

            Assert.Equal(new[] { "tab sound of Refine" }, _sounds);
        }

        /// <summary>
        /// Said once the game has finished the switch, and not from the event in the middle
        /// of it: what the tab has chosen is set only after the event.
        /// </summary>
        [Fact]
        public void The_games_own_key_is_heard_too_and_the_cursor_stands_on_the_tab_row()
        {
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            Assert.Equal("Second row of Forge, 3 of 3", _screenReader.Announced.Last().Text);

            Assert.Equal(new[] { "Smelt tab, 1 of 3, Smelt thing chosen" }, SaidDuring(() => TurnTo(0)));
            Assert.Equal(AnnouncementPriority.Interrupt, _screenReader.Announced.Last().Priority);
            Assert.Empty(_sounds); // the game played its own

            Assert.Equal(new[] { "First row of Smelt, 2 of 3" }, SaidDuring(_coordinator.MoveNext));
        }

        [Fact]
        public void On_the_tab_row_the_arrows_go_on_turning()
        {
            _coordinator.MoveNext();

            Assert.Equal(new[] { "Refine tab, 3 of 3, Refine thing chosen" }, SaidDuring(() => _coordinator.AdjustCurrent(+1)));
            Assert.Equal(new[] { "Smelt tab, 1 of 3, Smelt thing chosen" }, SaidDuring(() => _coordinator.AdjustCurrent(+1)));
        }

        /// <summary>
        /// The smithy's Q and E look at no popup: the tab turns under it, and the popup keeps
        /// the keys. No key works on that tab yet, so it is said when the popup is gone,
        /// behind what its close says.
        /// </summary>
        [Fact]
        public void A_tab_that_turns_under_the_screens_own_popup_is_said_once_that_is_closed()
        {
            _smithy.Popup.IsVisible = true;
            _coordinator.OnViewModelPropertyChanged(_smithy, "IsVisible");
            Assert.Equal("Smiths. Select character for smithing", _screenReader.Announced.Last().Text);

            Assert.Empty(SaidDuring(() => TurnTo(2)));
            Assert.Empty(SaidDuring(() => TurnTo(0)));
            Assert.Empty(_shown);
            Assert.True(_coordinator.IsOnTop(_smithy.Popup));

            _coordinator.NoteEscapePressed();
            Assert.Equal(
                new[] { "Canceled.", "Smelt tab, 1 of 3, Smelt thing chosen" },
                SaidDuring(() => _smithy.Popup.IsVisible = false));
            Assert.Equal(AnnouncementPriority.High, _screenReader.Announced.Last().Priority);
            Assert.Single(_shown);
            Assert.Equal(new[] { "First row of Smelt, 2 of 3" }, SaidDuring(_coordinator.MoveNext));
        }

        [Fact]
        public void A_tab_that_turns_under_another_screen_is_said_once_that_is_gone()
        {
            var encyclopedia = new FakeOtherScreen();
            _coordinator.OnMovieLoaded("Encyclopedia", encyclopedia);

            Assert.Empty(SaidDuring(() => TurnTo(0)));
            Assert.Equal(
                new[] { "Smithy", "Smelt tab, 1 of 3, Smelt thing chosen" },
                SaidDuring(() => _coordinator.OnMovieReleased(encyclopedia)));
        }
    }
}
