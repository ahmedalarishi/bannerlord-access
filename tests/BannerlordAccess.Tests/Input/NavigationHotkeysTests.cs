using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The screen key table, driven through the input seam against a real coordinator:
    /// every gesture-to-intent rule that used to be provable only in the game. The three
    /// latest field bugs (U as the fleet key, Ctrl+Space, Tab as the game's Leave key)
    /// were all rules of this table.
    /// </summary>
    public class NavigationHotkeysTests
    {
        private sealed class FakeListScreen
        {
        }

        private sealed class FakeTabbedScreen
        {
            public int Tab { get; private set; }

            public void SelectNextTab() => Tab++;

            public void SelectPreviousTab() => Tab--;
        }

        private sealed class FakeNotice
        {
            public bool IsShown { get; set; } = true;

            public int Closed { get; private set; }

            public void ExecuteClose() => Closed++;
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly List<int> _activated = new List<int>();
        private readonly List<int> _alternated = new List<int>();

        private string Last => _screenReader.Announced.Last().Text;

        private ListSource ThreeItems() => new ListSource(
            count: () => 3,
            textAt: index => $"Item {index + 1}",
            isDisabledAt: _ => false,
            isHiddenAt: _ => false,
            activateAt: index => _activated.Add(index),
            itemAt: index => $"item {index + 1}",
            alternateAt: index =>
            {
                _alternated.Add(index);
                return $"Alternate {index + 1}";
            });

        private NarrationCoordinator NewCoordinator() =>
            new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));

        private NavigationHotkeys OpenListScreen(Action<ScreenDescriptor>? configure = null)
        {
            var descriptor = new ScreenDescriptor("List")
            {
                CustomListSource = (vm, log) => ThreeItems(),
                ItemInspect = (item, log) => $"Details of {item}",
            };
            configure?.Invoke(descriptor);
            _registry.Register(typeof(FakeListScreen).FullName!, descriptor);
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("List", new FakeListScreen());
            return new NavigationHotkeys(coordinator, _input);
        }

        private void Tick(NavigationHotkeys hotkeys, params Key[] keys)
        {
            _input.Press(keys);
            hotkeys.Tick();
        }

        [Fact]
        public void ArrowsBrowseTheList_HomeReadsTheHeader_EndJumpsToTheLastItem()
        {
            NavigationHotkeys hotkeys = OpenListScreen();

            Tick(hotkeys, Key.Down);
            Assert.EndsWith("Item 1, 1 of 3", Last);
            Tick(hotkeys, Key.Down);
            Assert.EndsWith("Item 2, 2 of 3", Last);
            Tick(hotkeys, Key.Up);
            Assert.EndsWith("Item 1, 1 of 3", Last);
            Tick(hotkeys, Key.End);
            Assert.EndsWith("Item 3, 3 of 3", Last);
            Tick(hotkeys, Key.Home);
            Assert.StartsWith("List", Last);
        }

        [Fact]
        public void SpaceAndControlPressesLogTheModifierStateTheGameReports()
        {
            // Round 86 field diagnostic: a Ctrl+Space report where the game itself saw
            // no Ctrl. The log names the modifier state at every Space press.
            var sink = new FakeLogSink();
            _registry.Register(typeof(FakeListScreen).FullName!, new ScreenDescriptor("List")
            {
                CustomListSource = (vm, log) => ThreeItems(),
            });
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("List", new FakeListScreen());
            var hotkeys = new NavigationHotkeys(coordinator, _input, new LogService(sink));
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.LeftControl);
            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.Space);

            Assert.Contains(sink.Entries, e => e.Message == "Control key pressed.");
            Assert.Contains(sink.Entries, e => e.Message == "Space pressed: ctrl=True, shift=False.");
        }

        [Fact]
        public void SpaceActivates_AndCtrlSpaceRunsTheAlternateAction()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.Space);
            Assert.Equal(new[] { 0 }, _activated);
            Assert.Empty(_alternated);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.Space);
            Assert.Equal("Alternate 1", Last);
            Assert.Equal(new[] { 0 }, _alternated);
            Assert.Equal(new[] { 0 }, _activated);
        }

        [Fact]
        public void UIsTheAlternateAction_UnlessTheScreenLeavesItToTheGame()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.U);
            Assert.Equal("Alternate 1", Last);
        }

        [Fact]
        public void AScreenThatYieldsU_StillAnswersCtrlSpace()
        {
            NavigationHotkeys hotkeys = OpenListScreen(d => d.SuppressBareAlternateAction = true);
            Tick(hotkeys, Key.Down);
            int spoken = _screenReader.Announced.Count;

            Tick(hotkeys, Key.U);
            Assert.Empty(_alternated);
            Assert.Equal(spoken, _screenReader.Announced.Count);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.Space);
            Assert.Equal("Alternate 1", Last);
        }

        [Fact]
        public void PeriodInspects_AndCtrlPeriodOpensTheEncyclopedia()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.Period);
            Assert.Equal("Details of item 1", Last);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.Period);
            Assert.Contains("No encyclopedia entry", Last);
        }

        [Fact]
        public void TabAndShiftTabSwitchTabs()
        {
            var screen = new FakeTabbedScreen();
            _registry.Register(typeof(FakeTabbedScreen).FullName!, new ScreenDescriptor("Tabbed")
            {
                CustomListSource = (vm, log) => ThreeItems(),
                TabNextMethod = "SelectNextTab",
                TabPreviousMethod = "SelectPreviousTab",
                TabAnnounce = (vm, log) => $"Tab {((FakeTabbedScreen)vm).Tab}",
            });
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("Tabbed", screen);
            var hotkeys = new NavigationHotkeys(coordinator, _input);

            Tick(hotkeys, Key.Tab);
            Assert.Equal(1, screen.Tab);
            Assert.Contains("Tab 1", Last);

            _input.Hold(Key.LeftShift);
            Tick(hotkeys, Key.Tab);
            Assert.Equal(0, screen.Tab);
        }

        [Fact]
        public void ConversationsKeepBareSpace_AndDigitsChoose()
        {
            NavigationHotkeys hotkeys = OpenListScreen(d =>
            {
                d.SuppressBareSpaceActivation = true;
                d.DigitItemActivation = true;
            });
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.Space);
            Assert.Empty(_activated);

            Tick(hotkeys, Key.D2);
            Assert.Equal(new[] { 1 }, _activated);
        }

        [Fact]
        public void EnterActivates_UnlessTheGameOwnsIt()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);
            Tick(hotkeys, Key.Enter);
            Assert.Equal(new[] { 0 }, _activated);

            _activated.Clear();
            _registry.Register(typeof(FakeListScreen).FullName!, new ScreenDescriptor("Native")
            {
                CustomListSource = (vm, log) => ThreeItems(),
                SuppressEnterActivation = true,
            }, overwrite: true);
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("Native", new FakeListScreen());
            var native = new NavigationHotkeys(coordinator, _input);
            Tick(native, Key.Down);
            Tick(native, Key.NumpadEnter);
            Assert.Empty(_activated);
        }

        [Fact]
        public void CtrlOReviewsOverlays_EvenWithoutAScreen()
        {
            var hotkeys = new NavigationHotkeys(NewCoordinator(), _input);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.O);

            Assert.Contains("No objectives", Last);
        }

        [Fact]
        public void NothingHappensWithoutAScreen()
        {
            var hotkeys = new NavigationHotkeys(NewCoordinator(), _input);

            Tick(hotkeys, Key.Down);
            Tick(hotkeys, Key.Space);
            Tick(hotkeys, Key.Enter);

            Assert.Empty(_screenReader.Announced);
            Assert.Empty(_activated);
        }

        [Fact]
        public void EnterDismissesAShowingModalNotice_BeforeAnythingElse()
        {
            var notice = new FakeNotice();
            _registry.Register(typeof(FakeNotice).FullName!, new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "ExecuteClose",
                OverlayComposer = (vm, log) => "Notice. Press Enter to continue.",
            });
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("SceneNotification", notice);
            var hotkeys = new NavigationHotkeys(coordinator, _input);

            Tick(hotkeys, Key.Enter);

            Assert.Equal(1, notice.Closed);
        }
    }
}
