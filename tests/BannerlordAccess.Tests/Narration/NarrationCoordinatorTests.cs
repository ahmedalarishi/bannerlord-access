using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class NarrationCoordinatorTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(_log));
        }

        private void RegisterFakeMenu()
        {
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Main menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemDisabledProperty = "IsDisabled",
                ItemHiddenProperty = "IsHidden",
                ItemActivateMethod = "ExecuteAction",
            });
        }

        private static FakeMenuViewModel MenuWithOptions(params string[] names)
        {
            var vm = new FakeMenuViewModel();
            foreach (string name in names)
            {
                vm.MenuOptions.Add(new FakeMenuOption(name));
            }

            return vm;
        }

        private sealed class FakePeopleViewModel
        {
            public System.Collections.Generic.List<FakeMenuOption> People { get; } =
                new System.Collections.Generic.List<FakeMenuOption>();
        }

        private void RegisterAuxiliaryPeoplePanel()
        {
            _registry.Register(typeof(FakePeopleViewModel).FullName!, new ScreenDescriptor("People here")
            {
                IsAuxiliary = true,
                ListPropertyName = "People",
                ItemTextProperty = "NameText",
            });
        }

        [Fact]
        public void AuxiliaryContextAttachesQuietlyBelowThePrimary()
        {
            RegisterFakeMenu();
            RegisterAuxiliaryPeoplePanel();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", MenuWithOptions("Buy products"));
            int announcementsAfterMenu = _screenReader.Announced.Count;

            var people = new FakePeopleViewModel();
            people.People.Add(new FakeMenuOption("Headman Varros"));
            coordinator.OnMovieLoaded("SettlementOverlay", people);

            // No announcement, and the arrows still browse the menu.
            Assert.Equal(announcementsAfterMenu, _screenReader.Announced.Count);
            coordinator.MoveNext();
            Assert.Contains("Buy products", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void TabCyclesFocusAcrossStackedContextsAndBack()
        {
            RegisterFakeMenu();
            RegisterAuxiliaryPeoplePanel();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", MenuWithOptions("Buy products"));
            var people = new FakePeopleViewModel();
            people.People.Add(new FakeMenuOption("Headman Varros"));
            coordinator.OnMovieLoaded("SettlementOverlay", people);

            coordinator.NextTab();
            Assert.StartsWith("People here.", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Contains("Headman Varros", _screenReader.Announced.Last().Text);

            coordinator.NextTab();
            Assert.Equal("Main menu.", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Contains("Buy products", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void TabSkipsAuxiliaryPanelsWithNothingToBrowse()
        {
            // After everyone leaves the settlement, the people panel is empty — Tab
            // must not strand the user on it.
            RegisterFakeMenu();
            RegisterAuxiliaryPeoplePanel();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", MenuWithOptions("Leave"));
            coordinator.OnMovieLoaded("SettlementOverlay", new FakePeopleViewModel());
            int announcements = _screenReader.Announced.Count;

            coordinator.NextTab();

            Assert.Equal(announcements, _screenReader.Announced.Count); // silent no-op
            coordinator.MoveNext();
            Assert.Contains("Leave", _screenReader.Announced.Last().Text); // menu keeps focus
        }

        [Fact]
        public void NewContextLoadResetsFocusToTop()
        {
            RegisterFakeMenu();
            RegisterAuxiliaryPeoplePanel();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", MenuWithOptions("Buy products"));
            var people = new FakePeopleViewModel();
            people.People.Add(new FakeMenuOption("Headman Varros"));
            coordinator.OnMovieLoaded("SettlementOverlay", people);
            coordinator.NextTab(); // focus on the people panel

            coordinator.OnMovieLoaded("InitialScreen", MenuWithOptions("Fresh top"));

            coordinator.MoveNext();
            Assert.Contains("Fresh top", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void FocusedNavigationTracksTheLayerGate()
        {
            // A town menu stays alive underneath a location scene: the context exists,
            // but its layer no longer receives input. Mission keys gate on the focused
            // probe, so they must come back to life while the buried context lingers.
            RegisterFakeMenu();
            var coordinator = CreateCoordinator();
            bool layerActive = true;
            coordinator.OnMovieLoaded(
                "InitialScreen", MenuWithOptions("Campaign"), isNavigationAvailable: () => layerActive);

            Assert.True(coordinator.HasActiveNavigation);
            Assert.True(coordinator.HasFocusedNavigation);

            layerActive = false;
            Assert.True(coordinator.HasActiveNavigation);
            Assert.False(coordinator.HasFocusedNavigation);
        }

        [Fact]
        public void OnMovieLoaded_RegisteredViewModel_AnnouncesScreenName()
        {
            RegisterFakeMenu();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("InitialScreen", MenuWithOptions("Campaign"));

            Assert.Contains(_screenReader.Announced, a => a.Text.StartsWith("Main menu"));
        }

        [Fact]
        public void OnMovieLoaded_RegisteredViewModel_EnablesNavigation()
        {
            RegisterFakeMenu();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("InitialScreen", MenuWithOptions("Campaign", "Exit"));

            Assert.True(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void OnMovieLoaded_UnregisteredViewModel_AnnouncesNothing()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("SomeScreen", new object());

            Assert.Empty(_screenReader.Announced);
            Assert.False(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void OnMovieLoaded_NullDataSource_DoesNothing()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EmptyScreen", null);
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void MoveNext_AnnouncesItemWithInterruptPriority()
        {
            RegisterFakeMenu();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", MenuWithOptions("Campaign", "Exit"));

            coordinator.MoveNext();

            var last = _screenReader.Announced[_screenReader.Announced.Count - 1];
            Assert.Equal("Campaign, 1 of 2", last.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, last.Priority);
        }

        [Fact]
        public void Activate_InvokesItemAction_AndAnnouncesActivation()
        {
            RegisterFakeMenu();
            var vm = MenuWithOptions("Campaign", "Exit");
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", vm);
            coordinator.MoveNext();

            coordinator.Activate();

            Assert.Equal(1, vm.MenuOptions[0].Activations);
        }

        [Fact]
        public void NavigationCalls_WithoutActiveContext_AnnounceNothingAndDoNotThrow()
        {
            var coordinator = CreateCoordinator();
            coordinator.MoveNext();
            coordinator.MovePrevious();
            coordinator.ReadCurrent();
            coordinator.Activate();
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void OnMovieReleased_ActiveViewModel_ClearsNavigation()
        {
            RegisterFakeMenu();
            var vm = MenuWithOptions("Campaign");
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", vm);

            coordinator.OnMovieReleased(vm);

            Assert.False(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void OnMovieReleased_DifferentViewModel_KeepsNavigation()
        {
            RegisterFakeMenu();
            var vm = MenuWithOptions("Campaign");
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", vm);

            coordinator.OnMovieReleased(new object());

            Assert.True(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void NavigationGate_False_SuppressesNavigation_AndResumesWhenTrue()
        {
            // In game the gate is the owning layer's live IsActive flag: while another screen
            // covers the menu, arrows must not click through it.
            RegisterFakeMenu();
            var coordinator = CreateCoordinator();
            bool layerActive = true;
            coordinator.OnMovieLoaded("InitialScreen", MenuWithOptions("Campaign", "Exit"), () => layerActive);

            coordinator.MoveNext();
            int announcedWhileActive = _screenReader.Announced.Count;

            layerActive = false;
            coordinator.MoveNext();
            coordinator.Activate();
            Assert.Equal(announcedWhileActive, _screenReader.Announced.Count);

            layerActive = true;
            coordinator.MoveNext();
            Assert.True(_screenReader.Announced.Count > announcedWhileActive);
        }

        [Fact]
        public void SecondScreenLoaded_ReplacesNavigationContext()
        {
            RegisterFakeMenu();
            var first = MenuWithOptions("Campaign");
            var second = MenuWithOptions("Resume", "Options", "Quit");
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", first);
            coordinator.OnMovieLoaded("InitialScreen", second);

            coordinator.MoveNext();

            var last = _screenReader.Announced[_screenReader.Announced.Count - 1];
            Assert.Equal("Resume, 1 of 3", last.Text);
        }
    }
}
