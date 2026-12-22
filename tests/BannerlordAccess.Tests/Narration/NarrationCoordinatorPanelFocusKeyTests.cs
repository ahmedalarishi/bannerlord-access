using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Tab is the game's universal LEAVE key on game-menu screens (Generic game key 4,
    /// InputKey.Tab, decompile-verified: MapScreen runs the menu's leave option on it —
    /// the field round where Tab closed the town). On those screens our focus cycling
    /// yields Tab to the game and moves to its own key, which drives CyclePanelFocus
    /// directly; everywhere else Tab keeps cycling. Both keys move between a screen and the
    /// panels beside it, and never leave what lies on top of them (round 122).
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

        private sealed class FakeDialog
        {
            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Yes") };
        }

        private sealed class FakeEncounterMenu
        {
            public string Description { get; set; } = string.Empty;

            public List<FakeRow> Options { get; } = new List<FakeRow> { new FakeRow("Attack") };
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

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
                SuppressTabFocusCycle = true,
            });
            _registry.Register(typeof(FakePanel).FullName!, new ScreenDescriptor("Settlement panel")
            {
                SidePanelOf = "Menu",
                DynamicAttachHint = (panel, log) => $"{((FakePanel)panel).Rows.Count} row. Slash returns to the menu.",
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
            });
            _registry.Register(typeof(FakeDialog).FullName!, new ScreenDescriptor("Dialog")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
            });
            return new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        private NarrationCoordinator CreateLoadedCoordinator()
        {
            var coordinator = CreateCoordinator();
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

            Assert.Equal("Settlement panel. 1 row. Slash returns to the menu.", _reader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Loyalty 54, 1 of 1", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 132: back from its panel, a menu without a title of its own names itself by its
        /// description, with one full stop at the end. The game's Japanese ends the description
        /// in its own full stop, which goes as a period does.
        /// </summary>
        [Fact]
        public void BackFromThePanel_AMenuInJapaneseSaysItsDescriptionWithOneFullStop()
        {
            _registry.Register(typeof(FakeEncounterMenu).FullName!, new ScreenDescriptor("Encounter")
            {
                AnnounceProperties = new[] { "Description" },
                ScreenNameSpeech = ScreenNameSpeech.Never,
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
            });
            _registry.Register(typeof(FakePanel).FullName!, new ScreenDescriptor("Settlement panel")
            {
                SidePanelOf = "Encounter",
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu { Description = EncounteredLooters + FullStop });
            coordinator.OnMovieLoaded("SettlementOverlay", new FakePanel());

            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Settlement panel.", _reader.Announced.Last().Text);
            coordinator.CyclePanelFocus(+1);

            Assert.Equal(EncounteredLooters + ".", _reader.Announced.Last().Text);
        }

        /// <summary>The row the arrows stand on next: which screen has the keys.</summary>
        private string Row(NarrationCoordinator coordinator)
        {
            coordinator.MoveNext();
            return _reader.Announced.Last().Text;
        }

        private void AssertTheDialogKeepsTheKeys(NarrationCoordinator coordinator)
        {
            int announced = _reader.Announced.Count;

            coordinator.CyclePanelFocus(+1);
            coordinator.CyclePanelFocus(-1);
            coordinator.NextTab();
            coordinator.PreviousTab();

            Assert.Equal(announced, _reader.Announced.Count);
            Assert.Equal("Yes, 1 of 1", Row(coordinator));
        }

        [Fact]
        public void ADialogOverTheMenuAndItsPanel_KeepsTheKeys()
        {
            var coordinator = CreateLoadedCoordinator();
            coordinator.OnMovieLoaded("SingleQueryPopup", new FakeDialog());

            AssertTheDialogKeepsTheKeys(coordinator);
        }

        /// <summary>The panel attaches right under what is on top, so it lies next to a dialog that was there first.</summary>
        [Fact]
        public void APanelThatComesUnderADialog_IsReachedOnceTheDialogIsGone()
        {
            var coordinator = CreateCoordinator();
            var dialog = new FakeDialog();
            coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
            coordinator.OnMovieLoaded("SingleQueryPopup", dialog);
            coordinator.OnMovieLoaded("SettlementOverlay", new FakePanel());
            AssertTheDialogKeepsTheKeys(coordinator);

            coordinator.OnMovieReleased(dialog);
            var reached = new List<string> { Row(coordinator) };
            coordinator.CyclePanelFocus(+1);
            reached.Add(Row(coordinator));

            Assert.Equal(new[] { "Leave, 1 of 1", "Loyalty 54, 1 of 1" }, reached.OrderBy(row => row));
        }

        /// <summary>A conversation can sit suspended above the menu that is really live: the menu has the keys, and one press goes on from there.</summary>
        [Fact]
        public void UnderASuspendedScreen_OnePressReachesThePanel()
        {
            var coordinator = CreateLoadedCoordinator();
            coordinator.OnMovieLoaded("Conversation", new FakeDialog(), () => false);
            Assert.Equal("Leave, 1 of 1", Row(coordinator));

            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Loyalty 54, 1 of 1", Row(coordinator));
            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Leave, 1 of 1", Row(coordinator));
        }

        [Fact]
        public void LeavingTheMenu_NeverAnnouncesTheDyingSidePanelAsTheRestoredScreen()
        {
            // Tab-leave tears the menu down; the auxiliary panel dies in the same
            // teardown a beat later. Field round: "Settlement panel" spoke as if it
            // were the new location. A side panel is never "where you are".
            var coordinator = CreateCoordinator();
            var menu = new FakeMenu();
            coordinator.OnMovieLoaded("GameMenu", menu);
            coordinator.OnMovieLoaded("SettlementOverlay", new FakePanel());
            int announced = _reader.Announced.Count;

            coordinator.OnMovieReleased(menu);
            coordinator.Tick();

            Assert.Equal(announced, _reader.Announced.Count);
        }
    }
}
