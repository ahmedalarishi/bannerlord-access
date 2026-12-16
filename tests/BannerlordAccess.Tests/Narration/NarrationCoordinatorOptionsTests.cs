using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Tabbed options screens: attach announces screen + active tab, Tab/Shift+Tab drive the
    /// host VM's own category methods, Left/Right adjust the focused option, Enter toggles.
    /// </summary>
    public class NarrationCoordinatorOptionsTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void RegisterOptionsScreen()
        {
            _registry.Register(typeof(FakeOptionsHost).FullName!, new ScreenDescriptor("Options")
            {
                AttachHint = "Use Tab to switch categories.",
                AnnounceCurrentAfterActivate = true,
                TabbedOptions = new TabbedOptionsDescriptor(),
            });
        }

        private static FakeOptionsHost Host()
        {
            var gameplay = new FakeGroupedCategory("Gameplay");
            gameplay.BaseOptions.Add(new BooleanOptionDataVM { Name = "Show Blood", OptionValueAsBoolean = true });
            var audio = new FakeGroupedCategory("Audio");
            var volumes = new FakeOptionGroup("Volumes");
            volumes.Options.Add(new NumericOptionDataVM { Name = "Master Volume", OptionValue = 80, Min = 0, Max = 100, IsDiscrete = true });
            audio.Groups.Add(volumes);
            var host = new FakeOptionsHost();
            host.Categories.Add(gameplay);
            host.Categories.Add(audio);
            host.Categories.Add(new FakeOpaqueCategory());
            return host;
        }

        [Fact]
        public void Attach_AnnouncesScreenActiveTabAndHint()
        {
            RegisterOptionsScreen();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("Options", Host());

            Assert.Equal(
                "Options. Gameplay tab. Use Tab to switch categories.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void MoveNext_ReadsOptionWithTypeAndValue()
        {
            RegisterOptionsScreen();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", Host());

            coordinator.MoveNext();

            Assert.Equal("Show Blood, toggle, on, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void NextTab_DrivesHostMethod_AnnouncesNewTab_AndRebuildsList()
        {
            RegisterOptionsScreen();
            var host = Host();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", host);

            coordinator.NextTab();

            Assert.Equal(1, host.CategoryIndex);
            Assert.Equal("Audio tab", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Volumes group. Master Volume, slider, 80, 1 of 1", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// The game's Q and E turn the tab as well, with no key of the mod's (round 147): the
        /// screen's own tick calls the same two methods. The mod had said nothing, and had
        /// gone on reading the rows of the tab before.
        /// </summary>
        [Fact]
        public void TheGamesOwnKeys_TurnTheTabToo_AndTheNewTabIsSaidAndRead()
        {
            RegisterOptionsScreen();
            var host = Host();
            var coordinator = CreateCoordinator();
            host.Changed = property => coordinator.OnViewModelPropertyChanged(host, property);
            coordinator.OnMovieLoaded("Options", host);
            coordinator.MoveNext();
            int before = _screenReader.Announced.Count;

            host.SelectNextCategory();
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(before + 1, _screenReader.Announced.Count);
            Assert.Equal("Audio tab", _screenReader.Announced.Last().Text);
            Assert.Equal(AnnouncementPriority.Interrupt, _screenReader.Announced.Last().Priority);
            coordinator.MoveNext();
            Assert.Equal("Volumes group. Master Volume, slider, 80, 1 of 1", _screenReader.Announced.Last().Text);
            coordinator.AdjustCurrent(-1);
            Assert.Equal("79", _screenReader.Announced.Last().Text);

            host.SelectNextCategory();
            coordinator.Tick();
            Assert.Contains("Keybinds tab. Not narrated yet", _screenReader.Announced.Last().Text);
        }

        /// <summary>The change is reported for the mod's own key, too: the tab is still said once.</summary>
        [Fact]
        public void ATabTurnedWithTab_IsSaidOnce()
        {
            RegisterOptionsScreen();
            var host = Host();
            var coordinator = CreateCoordinator();
            host.Changed = property => coordinator.OnViewModelPropertyChanged(host, property);
            coordinator.OnMovieLoaded("Options", host);
            int before = _screenReader.Announced.Count;

            coordinator.NextTab();
            coordinator.Tick();

            Assert.Equal(before + 1, _screenReader.Announced.Count);
            Assert.Equal("Audio tab", _screenReader.Announced.Last().Text);
        }

        /// <summary>The game's changes are routed only from a screen that asks for them.</summary>
        [Fact]
        public void AnOptionsScreen_IsWatchedForItsTab()
        {
            RegisterOptionsScreen();

            Assert.True(CreateCoordinator().WantsPropertyChanges(Host()));
        }

        [Fact]
        public void PreviousTab_WrapsUsingHostMethod()
        {
            RegisterOptionsScreen();
            var host = Host();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", host);

            coordinator.PreviousTab();

            Assert.Equal(2, host.CategoryIndex);
        }

        [Fact]
        public void NonGroupedTab_AnnouncesNotSupported_AndArrowsSaySo()
        {
            RegisterOptionsScreen();
            var host = Host();
            host.CategoryIndex = 2;
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", host);

            Assert.Contains("Keybinds tab. Not narrated yet", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// The host gives no active category: its tab is named "Unknown", and its rows are not
        /// read (round 137, the words held before they move to their home).
        /// </summary>
        [Fact]
        public void ATabTheHostDoesNotGive_IsNamedUnknown()
        {
            RegisterOptionsScreen();
            var host = new FakeOptionsHost();
            host.Categories.Add(null!);
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("Options", host);

            Assert.Equal(
                "Options. Unknown tab. Not narrated yet. Use Tab to switch categories.",
                _screenReader.Announced.Last().Text);
        }

        /// <summary>A category without a name: its tab is named "Unnamed", and its rows are read.</summary>
        [Fact]
        public void ATabWithoutAName_IsNamedUnnamed()
        {
            RegisterOptionsScreen();
            var host = new FakeOptionsHost();
            var nameless = new FakeGroupedCategory(null!);
            nameless.BaseOptions.Add(new BooleanOptionDataVM { Name = "Show Blood", OptionValueAsBoolean = true });
            host.Categories.Add(nameless);
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("Options", host);

            Assert.Equal("Options. Unnamed tab. Use Tab to switch categories.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AdjustCurrent_ChangesValue_AndAnnouncesIt()
        {
            RegisterOptionsScreen();
            var host = Host();
            host.CategoryIndex = 1;
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", host);
            coordinator.MoveNext();

            coordinator.AdjustCurrent(+1);

            Assert.Equal("81", _screenReader.Announced.Last().Text);
            coordinator.AdjustCurrent(-1);
            Assert.Equal("80", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AdjustCurrent_BeforeAnyMove_DoesNothing()
        {
            RegisterOptionsScreen();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", Host());
            int before = _screenReader.Announced.Count;

            coordinator.AdjustCurrent(+1);

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void Activate_OnTabbedScreen_DoesNothing_EnterBelongsToTheGame()
        {
            // GauntletOptionsScreen maps Enter to ExecuteDone (save+close) and Escape to
            // ExecuteCancel (discard+close) natively — our Enter must not double-act.
            RegisterOptionsScreen();
            var host = Host();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", host);
            coordinator.MoveNext();
            int before = _screenReader.Announced.Count;

            coordinator.Activate();

            Assert.Equal(before, _screenReader.Announced.Count);
            Assert.True(((BooleanOptionDataVM)((FakeGroupedCategory)host.Categories[0]).BaseOptions[0]).OptionValueAsBoolean);
        }

        [Fact]
        public void ActivateCurrentItem_OnToggle_TogglesAndAnnouncesCurrentLine()
        {
            // Space is the item-activation key on tabbed screens (Enter is taken by the game).
            RegisterOptionsScreen();
            var host = Host();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Options", host);
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal("Show Blood, toggle, off, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ActivateCurrentItem_OnMenuScreen_AlsoActivates_SpaceIsUniversal()
        {
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Main menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemActivateMethod = "ExecuteAction",
            });
            var menu = new FakeMenuViewModel();
            menu.MenuOptions.Add(new FakeMenuOption("Campaign"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", menu);
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal(1, menu.MenuOptions[0].Activations);
        }

        [Fact]
        public void TabCalls_OnNonTabbedScreen_DoNothing()
        {
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Main menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
            });
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", new FakeMenuViewModel());
            int before = _screenReader.Announced.Count;

            coordinator.NextTab();
            coordinator.PreviousTab();

            Assert.Equal(before, _screenReader.Announced.Count);
        }
    }
}
