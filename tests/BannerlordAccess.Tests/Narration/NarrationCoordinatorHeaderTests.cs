using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The screen's own text (title, question, article) is a real position sitting
    /// ABOVE the first item — not a gesture: Up from the first item lands on it, Down
    /// re-enters the list at item one, Home jumps to it from anywhere, End jumps to
    /// the last item. The header is never counted in "N of M". (User design, rounds
    /// 30: static text that sits on top.)
    /// </summary>
    public class NarrationCoordinatorHeaderTests
    {
        private sealed class FakePeoplePanel
        {
            public System.Collections.Generic.List<FakeCulture> People { get; } =
                new System.Collections.Generic.List<FakeCulture>();
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private FakeCultureStage RegisterAndLoadMenu(NarrationCoordinator coordinator)
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Character creation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "A hint that must not repeat on re-reads.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
            });
            var stage = new FakeCultureStage { Title = "Culture", Description = "Choose your people." };
            stage.Cultures.Add(new FakeCulture("Vlandia", string.Empty));
            stage.Cultures.Add(new FakeCulture("Battania", string.Empty));
            stage.Cultures.Add(new FakeCulture("Aserai", string.Empty));
            coordinator.OnMovieLoaded("Stage", stage);
            return stage;
        }

        [Fact]
        public void UpFromTheFirstItem_LandsOnTheHeader_AndDownReentersAtItemOne()
        {
            var coordinator = CreateCoordinator();
            RegisterAndLoadMenu(coordinator);
            coordinator.MoveNext(); // Vlandia, 1 of 3

            coordinator.MovePrevious(); // onto the header
            Assert.Equal("Character creation. Culture. Choose your people.", _screenReader.Announced.Last().Text);

            coordinator.MoveNext(); // back INTO the list at item one, not item two
            Assert.Equal("Vlandia, 1 of 3", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void UpAtTheHeader_StaysAndRereadsIt()
        {
            var coordinator = CreateCoordinator();
            RegisterAndLoadMenu(coordinator);
            coordinator.MoveNext();
            coordinator.MovePrevious(); // header

            coordinator.MovePrevious(); // still the header

            Assert.Equal("Character creation. Culture. Choose your people.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void FreshScreen_Up_ReadsTheHeader_NotTheFirstItem()
        {
            var coordinator = CreateCoordinator();
            RegisterAndLoadMenu(coordinator);

            coordinator.MovePrevious();

            Assert.Equal("Character creation. Culture. Choose your people.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void Home_JumpsToTheHeaderFromAnywhere()
        {
            var coordinator = CreateCoordinator();
            RegisterAndLoadMenu(coordinator);
            coordinator.MoveNext();
            coordinator.MoveNext();
            coordinator.MoveNext(); // Aserai, 3 of 3

            coordinator.FocusHeader();
            Assert.Equal("Character creation. Culture. Choose your people.", _screenReader.Announced.Last().Text);

            coordinator.MoveNext(); // Down after Home enters at item one
            Assert.Equal("Vlandia, 1 of 3", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void End_JumpsToTheLastItem()
        {
            var coordinator = CreateCoordinator();
            RegisterAndLoadMenu(coordinator);

            coordinator.FocusLast();

            Assert.Equal("Aserai, 3 of 3", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void HomeAndEnd_OnAScreenWithoutAList_ReadTheContext()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Notice")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
            });
            var notice = new FakeNoticeViewModel { NoticeContentText = "The realm is at peace." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Popup", notice);

            coordinator.FocusHeader();
            Assert.StartsWith("Notice. The realm is at peace.", _screenReader.Announced.Last().Text);

            coordinator.FocusLast();
            Assert.StartsWith("Notice. The realm is at peace.", _screenReader.Announced.Last().Text);
        }

        private sealed class FakeTabbedAppearance
        {
            public int Tab { get; private set; }

            public void SelectNextTab() => Tab = (Tab + 1) % 7;

            public void SelectPreviousTab() => Tab = (Tab + 6) % 7;
        }

        [Fact]
        public void TabKeys_DriveTheDeclaredTabMethods_AndAnnounceTheComposer()
        {
            // The appearance screen's tabs are not an Options-style category host; the
            // descriptor declares the game's own tab methods plus a live announcer.
            _registry.Register(typeof(FakeTabbedAppearance).FullName!, new ScreenDescriptor("Appearance")
            {
                TabNextMethod = "SelectNextTab",
                TabPreviousMethod = "SelectPreviousTab",
                TabAnnounce = (vm, log) => $"Tab {((FakeTabbedAppearance)vm).Tab + 1} of 7",
            });
            var screen = new FakeTabbedAppearance();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("FaceGen", screen);

            coordinator.NextTab();
            Assert.Equal(1, screen.Tab);
            Assert.Equal("Tab 2 of 7", _screenReader.Announced.Last().Text);

            coordinator.PreviousTab();
            Assert.Equal(0, screen.Tab);
            Assert.Equal("Tab 1 of 7", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void TabFocusSwitch_ResetsThePanelToItsHeader()
        {
            // User rule: entering a list always starts at the top, so a panel revisited
            // via Tab must not resume at a stale position.
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Menu")
            {
                AnnounceProperties = new[] { "Title" },
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
            });
            _registry.Register(typeof(FakePeoplePanel).FullName!, new ScreenDescriptor("People here")
            {
                SidePanelOf = "Menu",
                ListPropertyName = "People",
                ItemTextProperty = "NameText",
            });
            var menu = new FakeCultureStage { Title = "Village" };
            menu.Cultures.Add(new FakeCulture("Buy grain", string.Empty));
            var panel = new FakePeoplePanel();
            panel.People.Add(new FakeCulture("Headman", string.Empty));
            panel.People.Add(new FakeCulture("Merchant", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", menu);
            coordinator.OnMovieLoaded("SettlementOverlay", panel);

            coordinator.NextTab(); // focus the people panel
            coordinator.MoveNext(); // Headman, 1 of 2
            coordinator.MoveNext(); // Merchant, 2 of 2
            coordinator.NextTab(); // back to the menu
            coordinator.NextTab(); // and to the panel again

            coordinator.MoveNext();
            Assert.Equal("Headman, 1 of 2", _screenReader.Announced.Last().Text);
        }
    }
}
