using System.Linq;
using BannerlordAccess.Abstractions;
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
                SidePanelOf = "Main menu",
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

        private sealed class FakeSaveCampaigns
        {
            public readonly System.Collections.Generic.List<(string Name, string[] Saves)> Groups =
                new System.Collections.Generic.List<(string, string[])>();
        }

        private void RegisterDrillableSaves()
        {
            _registry.Register(typeof(FakeSaveCampaigns).FullName!, new ScreenDescriptor("Saved games")
            {
                AdjustRebuildsList = true,
                CustomListSource = (vm, log) =>
                {
                    var campaigns = (FakeSaveCampaigns)vm;
                    int currentGroup = -1; // -1 = group level
                    return new ListSource(
                        count: () => currentGroup < 0
                            ? campaigns.Groups.Count
                            : campaigns.Groups[currentGroup].Saves.Length,
                        textAt: i => currentGroup < 0
                            ? $"{campaigns.Groups[i].Name}, {campaigns.Groups[i].Saves.Length} saves"
                            : campaigns.Groups[currentGroup].Saves[i],
                        isDisabledAt: _ => false,
                        isHiddenAt: _ => false,
                        activateAt: _ => { },
                        itemAt: _ => null,
                        adjustAt: (index, direction) =>
                        {
                            if (direction > 0 && currentGroup < 0 && index >= 0
                                && index < campaigns.Groups.Count)
                            {
                                currentGroup = index;
                                return $"{campaigns.Groups[index].Name}. Browse saves, Left goes back.";
                            }

                            if (direction < 0 && currentGroup >= 0)
                            {
                                currentGroup = -1;
                                return $"Save groups. {campaigns.Groups.Count} campaigns.";
                            }

                            return null;
                        });
                },
            });
        }

        [Fact]
        public void RightDrillsIntoAGroupAndLeftComesBack()
        {
            RegisterDrillableSaves();
            var vm = new FakeSaveCampaigns();
            vm.Groups.Add(("Aldric", new[] { "Autosave, day 12", "Manual save, day 9" }));
            vm.Groups.Add(("Sarra", new[] { "Autosave, day 3" }));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SaveLoadScreen", vm);

            coordinator.MoveNext();
            Assert.Equal("Aldric, 2 saves, 1 of 2", _screenReader.Announced.Last().Text);

            coordinator.AdjustCurrent(+1);
            Assert.Equal("Aldric. Browse saves, Left goes back.", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Autosave, day 12, 1 of 2", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Manual save, day 9, 2 of 2", _screenReader.Announced.Last().Text);

            coordinator.AdjustCurrent(-1);
            Assert.Equal("Save groups. 2 campaigns.", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Aldric, 2 saves, 1 of 2", _screenReader.Announced.Last().Text);
        }

        private sealed class FakeInnerDialog
        {
            public string Speaker { get; set; } = string.Empty;

            public string DialogText { get; set; } = string.Empty;
        }

        private sealed class FakeMapDialogHost
        {
            public FakeInnerDialog DialogController { get; } = new FakeInnerDialog();
        }

        [Fact]
        public void ActivationSoundPlaysOnSuccessOnly()
        {
            RegisterFakeMenu();
            int clicks = 0;
            var coordinator = new NarrationCoordinator(
                _screenReader, _registry, new LogService(new FakeLogSink()), () => clicks++);
            var vm = MenuWithOptions("Campaign", "Multiplayer");
            vm.MenuOptions[1].IsDisabled = true;
            coordinator.OnMovieLoaded("InitialScreen", vm);

            coordinator.MoveNext();
            coordinator.Activate(); // enabled item: click
            Assert.Equal(1, clicks);

            coordinator.MoveNext();
            coordinator.Activate(); // disabled item: refused, no click
            Assert.Equal(1, clicks);
        }

        [Fact]
        public void DottedAnnouncePropertiesReadNestedViewModels()
        {
            // Map conversations wrap the scene conversation VM one level down;
            // announce properties walk the dotted path live, including re-announces.
            _registry.Register(typeof(FakeMapDialogHost).FullName!, new ScreenDescriptor("Conversation")
            {
                AnnounceProperties = new[] { "DialogController.Speaker", "DialogController.DialogText" },
                ReannounceOnPropertyChange = new[] { "DialogText" },
            });
            var host = new FakeMapDialogHost();
            host.DialogController.Speaker = "Merchant";
            host.DialogController.DialogText = "Thank you for rescuing me.";
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("MapConversation", host);
            Assert.Contains("Merchant", _screenReader.Announced.Last().Text);
            Assert.Contains("Thank you for rescuing me", _screenReader.Announced.Last().Text);

            host.DialogController.DialogText = "Will you take me home?";
            coordinator.OnViewModelPropertyChanged(host, "DialogText");
            Assert.Contains("Will you take me home", _screenReader.Announced.Last().Text);
        }

        private sealed class FakeSelectableItem
        {
            public string NameText { get; set; } = string.Empty;

            public int Selections { get; private set; }

            public void ExecuteSelection() => Selections++;
        }

        private sealed class FakeSelectableListViewModel
        {
            public System.Collections.Generic.List<FakeSelectableItem> Items { get; } =
                new System.Collections.Generic.List<FakeSelectableItem>();
        }

        /// <summary>A row the game marks as selected when it is chosen, as the kingdom screen's policies and wars are.</summary>
        private sealed class FakeChoosableItem
        {
            private readonly FakeChoosableList _list;

            public FakeChoosableItem(FakeChoosableList list, string name)
            {
                _list = list;
                NameText = name;
            }

            public string NameText { get; }

            public bool IsSelected => ReferenceEquals(_list.Chosen, this);

            public void OnSelect() => _list.Chosen = this;
        }

        private sealed class FakeChoosableList
        {
            public System.Collections.Generic.List<FakeChoosableItem> Items { get; } =
                new System.Collections.Generic.List<FakeChoosableItem>();

            public FakeChoosableItem? Chosen { get; set; }
        }

        /// <summary>
        /// Round 152, from the owner's log: on the kingdom screen a policy reached by the arrows
        /// was said before the game had chosen it, so it lacked "selected", and the rows that
        /// the choice changes were counted as they stood before. The game chooses first now,
        /// and the row is read after.
        /// </summary>
        [Fact]
        public void A_row_the_game_chooses_as_the_cursor_reaches_it_is_read_after_the_choice()
        {
            _registry.Register(
                typeof(FakeChoosableList).FullName!,
                new ScreenDescriptor("Choosable")
                {
                    ListPropertyName = "Items",
                    ItemTextProperty = "NameText",
                    ItemSelectedProperty = "IsSelected",
                    ItemFocusMethod = "OnSelect",
                });
            var list = new FakeChoosableList();
            list.Items.Add(new FakeChoosableItem(list, "Feudal Inheritance"));
            list.Items.Add(new FakeChoosableItem(list, "Castle Charters"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Whatever", list);

            coordinator.MoveNext();
            Assert.Equal("Feudal Inheritance, selected, 1 of 2", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Castle Charters, selected, 2 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void FocusMethodFollowsTheArrows()
        {
            _registry.Register(
                typeof(FakeSelectableListViewModel).FullName!,
                new ScreenDescriptor("Selectable")
                {
                    ListPropertyName = "Items",
                    ItemTextProperty = "NameText",
                    ItemFocusMethod = "ExecuteSelection",
                });
            var vm = new FakeSelectableListViewModel();
            vm.Items.Add(new FakeSelectableItem { NameText = "First" });
            vm.Items.Add(new FakeSelectableItem { NameText = "Second" });
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Whatever", vm);

            coordinator.MoveNext();
            Assert.Equal(1, vm.Items[0].Selections);
            coordinator.MoveNext();
            Assert.Equal(1, vm.Items[1].Selections);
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
