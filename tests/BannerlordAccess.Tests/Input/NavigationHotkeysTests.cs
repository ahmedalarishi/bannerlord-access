using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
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

        private NarrationCoordinator? _coordinator;

        private NarrationCoordinator NewCoordinator()
        {
            _coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            return _coordinator;
        }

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
            return KeyTables.Navigation(coordinator, _input);
        }

        /// <summary>One frame: the named keys go down, the keys of the frame before come up.</summary>
        private void Tick(NavigationHotkeys hotkeys, params Key[] keys)
        {
            _input.Press(keys);
            hotkeys.Tick(1f / 60f);
        }

        /// <summary>A tapped key: down in one frame, up in the next.</summary>
        private void Tap(NavigationHotkeys hotkeys, Key key)
        {
            Tick(hotkeys, key);
            Tick(hotkeys);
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
            var hotkeys = KeyTables.Navigation(coordinator, _input, new LogService(sink));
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

        /// <summary>
        /// Round 147, the owner's choice: where a stack can be moved, the game reads Ctrl as it
        /// reads Shift, so Ctrl plus Space is the same press as Space alone. The second action
        /// is on the letter then.
        /// </summary>
        [Fact]
        public void WhereAStackCanBeMoved_CtrlSpaceIsSpace_AndUIsTheSecondAction()
        {
            NavigationHotkeys hotkeys = OpenListScreen(d => d.CtrlSpaceMovesTheStack = true);
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.U);
            Assert.Equal(new[] { 0 }, _alternated);
            Assert.Empty(_activated);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.Space);
            Assert.Equal(new[] { 0 }, _activated);
            Assert.Equal(new[] { 0 }, _alternated);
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

        /// <summary>
        /// Round 164: on a row without a second action Ctrl plus Space says so. The letter says
        /// nothing there. Neither does Ctrl plus Space where the game has Space to itself, as its
        /// "continue" in a conversation: it takes no notice of Ctrl, so the press was its own.
        /// </summary>
        [Theory]
        [InlineData(false, "No second action here.")]
        [InlineData(true)]
        public void OnARowWithoutASecondAction_CtrlSpaceSaysSo(bool spaceIsTheGames, params string[] expected)
        {
            NavigationHotkeys hotkeys = OpenListScreen(d =>
            {
                d.CustomListSource = (vm, log) => PanelRow.ToSource(() => new List<PanelRow> { new PanelRow(() => "Item 1") });
                d.SuppressBareSpaceActivation = spaceIsTheGames;
            });
            Tick(hotkeys, Key.Down);
            _screenReader.Announced.Clear();

            Tick(hotkeys, Key.U);
            Assert.Empty(_screenReader.Announced);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.Space);
            Assert.Equal(expected, _screenReader.Announced.Select(said => said.Text));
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
            var hotkeys = KeyTables.Navigation(coordinator, _input);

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

        /// <summary>
        /// Round 96. The game reads Enter when the key comes up: on the campaign map and
        /// in a scene that release opens its event log. An Enter the mod acted on at
        /// key-down, where the action handed the keyboard back to the scene (a story
        /// notice dismissed, "Return to the Game" on the pause menu), then came up in the
        /// scene and opened the log. So the mod's own Enter acts at key-up, when the
        /// scene does not hold the keyboard yet and the key's edge is spent.
        /// </summary>
        [Fact]
        public void EnterActsWhenTheKeyComesUp()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.Enter);
            Assert.Empty(_activated); // down: nothing yet

            Tick(hotkeys);
            Assert.Equal(new[] { 0 }, _activated); // up: the row is activated, once

            Tick(hotkeys);
            Assert.Equal(new[] { 0 }, _activated);
        }

        /// <summary>
        /// The other direction: an Enter that went down where it is the game's (a save
        /// screen, a popup) closes that screen through the game, and comes up over the
        /// screen underneath. That screen must not take it as its own.
        /// </summary>
        [Fact]
        public void AnEnterThatWentDownOnAnotherScreen_DoesNotActivateTheOneUnderneath()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);
            _registry.Register(typeof(FakeTabbedScreen).FullName!, new ScreenDescriptor("Native")
            {
                CustomListSource = (vm, log) => ThreeItems(),
                SuppressEnterActivation = true,
            });
            var native = new FakeTabbedScreen();
            _coordinator!.OnMovieLoaded("Native", native);

            Tick(hotkeys, Key.Enter);             // down on the screen whose Enter is the game's
            _coordinator.OnMovieReleased(native); // the game closes it as the key comes up
            Tick(hotkeys);                        // and the key comes up over the list screen

            Assert.Empty(_activated);
        }

        /// <summary>
        /// Round 122: Shift plus Enter presses the screen's main row. Shift counts as Enter
        /// goes down, since a hand may let go of the two in either order.
        /// </summary>
        [Fact]
        public void ShiftCountsWhenEnterGoesDown()
        {
            NavigationHotkeys hotkeys = OpenListScreen(WithAMainRow);
            Tick(hotkeys, Key.Down);

            _input.Hold(Key.LeftShift);
            Tick(hotkeys, Key.Enter);
            _input.ReleaseAll();
            _input.Press(Key.Enter);
            Tick(hotkeys);
            Assert.Equal(new[] { 2 }, _activated);

            Tick(hotkeys, Key.Enter);
            _input.Hold(Key.RightShift);
            Tick(hotkeys);
            Assert.Equal(new[] { 2, 0 }, _activated);
        }

        /// <summary>The smithy's screens: the third row is the big button, and the screen says it has one.</summary>
        private void WithAMainRow(ScreenDescriptor descriptor)
        {
            descriptor.HasMainRow = true;
            descriptor.CustomListSource = (vm, log) => new ListSource(
                count: () => 3,
                textAt: index => $"Item {index + 1}",
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index => _activated.Add(index),
                marksAt: index => index == 2 ? RowMarks.MainAction : RowMarks.None);
        }

        /// <summary>
        /// A key a player chose for the main row (round 153) is the mod's alone where it is
        /// asked, so it is asked only where a screen has a main row: elsewhere it is the game's,
        /// and the mod does not even look at it. It acts as it comes up, as Enter does.
        /// </summary>
        [Fact]
        public void A_key_chosen_for_the_main_row_is_not_even_looked_at_where_a_screen_has_none()
        {
            OpenListScreen();
            NavigationHotkeys hotkeys = WithTheMainRowOnF();
            _input.AskedFor.Clear();

            Tap(hotkeys, Key.F);

            Assert.DoesNotContain(Key.F, _input.AskedFor);
            Assert.Empty(_activated);
        }

        [Fact]
        public void A_key_chosen_for_the_main_row_presses_it_as_it_comes_up_where_a_screen_has_one()
        {
            OpenListScreen(WithAMainRow);
            NavigationHotkeys hotkeys = WithTheMainRowOnF();

            Tick(hotkeys, Key.F);
            Assert.Empty(_activated);
            Tick(hotkeys);

            Assert.Equal(new[] { 2 }, _activated);
        }

        [Fact]
        public void A_key_chosen_for_the_main_row_presses_it_in_a_window_that_says_only_that_Enter_presses_it()
        {
            // The smithy's window with the finished weapon says that its Enter presses its main
            // row, and nothing more: it has a main row all the same.
            OpenListScreen(descriptor =>
            {
                WithAMainRow(descriptor);
                descriptor.HasMainRow = false;
                descriptor.EnterPressesMainRow = true;
            });
            NavigationHotkeys hotkeys = WithTheMainRowOnF();

            Tick(hotkeys, Key.F);
            Tick(hotkeys);

            Assert.Equal(new[] { 2 }, _activated);
        }

        /// <summary>The table of the screen open now, over keys a player chose: F for the main row.</summary>
        private NavigationHotkeys WithTheMainRowOnF()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(SmithyActions.MainRow.Slots[0], Key.F));
            return KeyTables.Navigation(_coordinator!, _input, bindings, new KeyModes { Use = KeyModeUse.InUse }, KeyTables.Claims(_input));
        }

        /// <summary>
        /// Round 122, the owner's choice for the smithy: F1 reads the numbers a sighted player
        /// has in view all the time, in one line, and the cursor stays. Elsewhere it is silent.
        /// </summary>
        [Fact]
        public void F1ReadsTheScreensNumbers_WhereItHasThem()
        {
            string? numbers = "Weight 1.25, Weapon Reach 105.";
            NavigationHotkeys hotkeys = OpenListScreen(descriptor => descriptor.ScreenSummary = (vm, log) => numbers);
            Tick(hotkeys, Key.Down);

            Tick(hotkeys, Key.F1);
            Assert.Equal(("Weight 1.25, Weapon Reach 105.", AnnouncementPriority.Interrupt), _screenReader.Announced.Last());

            numbers = null;
            Tick(hotkeys, Key.F1);
            Tick(hotkeys, Key.Down);
            Assert.Equal("Item 2, 2 of 3", Last);
            Assert.Single(_screenReader.Announced, said => said.Text.StartsWith("Weight", StringComparison.Ordinal));
        }

        [Fact]
        public void EnterActivates_UnlessTheGameOwnsIt()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            Tick(hotkeys, Key.Down);
            Tap(hotkeys, Key.Enter);
            Assert.Equal(new[] { 0 }, _activated);

            _activated.Clear();
            _registry.Register(typeof(FakeListScreen).FullName!, new ScreenDescriptor("Native")
            {
                CustomListSource = (vm, log) => ThreeItems(),
                SuppressEnterActivation = true,
            }, overwrite: true);
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("Native", new FakeListScreen());
            var native = KeyTables.Navigation(coordinator, _input);
            Tick(native, Key.Down);
            Tap(native, Key.NumpadEnter);
            Assert.Empty(_activated);
        }

        [Fact]
        public void CtrlOReviewsOverlays_EvenWithoutAScreen()
        {
            var hotkeys = KeyTables.Navigation(NewCoordinator(), _input);

            _input.Hold(Key.LeftControl);
            Tick(hotkeys, Key.O);

            Assert.Contains("No objectives", Last);
        }

        [Fact]
        public void NothingHappensWithoutAScreen()
        {
            var hotkeys = KeyTables.Navigation(NewCoordinator(), _input);

            Tick(hotkeys, Key.Down);
            Tick(hotkeys, Key.Space);
            Tap(hotkeys, Key.Enter);

            Assert.Empty(_screenReader.Announced);
            Assert.Empty(_activated);
        }

        private sealed class FakePopup
        {
            public bool IsVisible { get; set; }

            public string Title { get; } = "Assign as Scout";
        }

        private sealed class FakePopupHost
        {
            public FakePopup Popup { get; } = new FakePopup();
        }

        private NavigationHotkeys OpenPopupHost(FakePopupHost host)
        {
            _registry.Register(typeof(FakePopupHost).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Scout: not assigned",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => host.Popup.IsVisible = true),
                ActivationPopupProperty = "Popup",
                ActivationPopupDescriptor = new ScreenDescriptor("Selection")
                {
                    AnnounceProperties = new[] { "Title" },
                    CustomListSource = (vm, log) => ThreeItems(),
                    SuppressEnterActivation = true,
                    PopupConfirmedAnnouncement = "Done.",
                    PopupCanceledAnnouncement = "Canceled.",
                },
            });
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("ClanScreen", host);
            var hotkeys = KeyTables.Navigation(coordinator, _input);
            Tick(hotkeys, Key.Down);
            Tick(hotkeys, Key.Space); // opens the popup
            Assert.StartsWith("Selection. Assign as Scout", Last);
            return hotkeys;
        }

        /// <summary>
        /// Round 91: Escape and Enter stay the game's keys on the clan card popup — the
        /// game closes it on the release — so the press only tells the coordinator what
        /// the coming close means, and a later frame notices the close.
        /// </summary>
        [Fact]
        public void EscapeOnAPopup_ThenTheGameClosingIt_SaysCanceled()
        {
            var host = new FakePopupHost();
            NavigationHotkeys hotkeys = OpenPopupHost(host);

            Tick(hotkeys, Key.Escape);
            host.Popup.IsVisible = false; // the release
            Tick(hotkeys);

            Assert.Equal("Canceled.", Last);
        }

        [Fact]
        public void EnterOnAPopup_ThenTheGameClosingIt_SaysDone()
        {
            var host = new FakePopupHost();
            NavigationHotkeys hotkeys = OpenPopupHost(host);

            Tick(hotkeys, Key.Enter);
            Assert.Empty(_activated); // Enter stayed the game's
            host.Popup.IsVisible = false;
            Tick(hotkeys);

            Assert.Equal("Done.", Last);
        }

        /// <summary>
        /// Round 95 (the user's design): H and Shift+H step between a screen's headings.
        /// On a screen without headings the key says nothing at all: it also types an
        /// "h" into name fields.
        /// </summary>
        [Fact]
        public void HAndShiftHStepBetweenHeadings()
        {
            string[] rows = { "Finances", "Current Gold: 5", "Parties" };
            NavigationHotkeys hotkeys = OpenListScreen(descriptor => descriptor.CustomListSource = (vm, log) => new ListSource(
                count: () => rows.Length,
                textAt: index => rows[index],
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                marksAt: index => index == 1 ? RowMarks.None : RowMarks.Heading));

            Tick(hotkeys, Key.H);
            Assert.Equal("Finances, heading, 1 of 3", Last);
            Tick(hotkeys, Key.H);
            Assert.Equal("Parties, heading, 3 of 3", Last);
            Tick(hotkeys, Key.H);
            Assert.Equal("No more headings.", Last);

            _input.Hold(Key.LeftShift);
            Tick(hotkeys, Key.H);
            Assert.Equal("Finances, heading, 1 of 3", Last);
        }

        [Fact]
        public void HOnAScreenWithoutHeadingsSaysNothing()
        {
            NavigationHotkeys hotkeys = OpenListScreen();
            int before = _screenReader.Announced.Count;

            Tick(hotkeys, Key.H);

            Assert.Equal(before, _screenReader.Announced.Count);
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
            var hotkeys = KeyTables.Navigation(coordinator, _input);

            Tick(hotkeys, Key.Enter);
            Assert.Equal(0, notice.Closed); // down: the notice still owns the keyboard

            Tick(hotkeys);
            Assert.Equal(1, notice.Closed); // up: dismissed, and the scene never sees this Enter
        }

        /// <summary>A notice that appears while Enter is already down is not dismissed by that key coming up.</summary>
        [Fact]
        public void ANoticeThatAppearsWhileEnterIsDown_IsNotDismissedByThatKey()
        {
            var notice = new FakeNotice { IsShown = false };
            _registry.Register(typeof(FakeNotice).FullName!, new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "ExecuteClose",
                OverlayComposer = (vm, log) => "Notice. Press Enter to continue.",
            });
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("SceneNotification", notice);
            var hotkeys = KeyTables.Navigation(coordinator, _input);

            Tick(hotkeys, Key.Enter);
            notice.IsShown = true;
            Tick(hotkeys);
            Assert.Equal(0, notice.Closed);

            Tap(hotkeys, Key.Enter);
            Assert.Equal(1, notice.Closed);
        }

        /// <summary>
        /// An overlay that speaks once a frame (round 129) is spoken by the key table's own
        /// call, which runs every frame, and before it looks whether a screen is up: such an
        /// overlay floats over a scene, where no screen is.
        /// </summary>
        [Fact]
        public void AnOverlayThatSpeaksOncePerFrame_SpeaksAtTheNextTick_WithNoScreenUp()
        {
            var notice = new FakeNotice { IsShown = false };
            _registry.Register(typeof(FakeNotice).FullName!, new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                SpeaksOncePerFrame = true,
                ReannounceOnPropertyChange = new[] { "IsShown" },
                OverlayComposer = (vm, log) => ((FakeNotice)vm).IsShown ? "Panel is up." : null,
            });
            NarrationCoordinator coordinator = NewCoordinator();
            coordinator.OnMovieLoaded("Panel", notice);
            var hotkeys = KeyTables.Navigation(coordinator, _input);
            Assert.False(coordinator.HasActiveNavigation);

            notice.IsShown = true;
            coordinator.OnViewModelPropertyChanged(notice, "IsShown");
            Assert.Empty(_screenReader.Announced);

            Tick(hotkeys);
            Assert.Equal(("Panel is up.", AnnouncementPriority.Normal), _screenReader.Announced.Single());

            Tick(hotkeys);
            Assert.Single(_screenReader.Announced);
        }
    }
}
