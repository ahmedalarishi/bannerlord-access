using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The turn from a menu to the map's own keys, and back (round 158, the owner's word): Shift
    /// plus Tab does both, in every menu over the map, also in one that does not wait (round 159,
    /// the owner's answer to Q101). The game reads Tab there as well, takes no notice of Shift,
    /// and chooses the menu's way out with it, a siege's too (MapScreen.OnFrameTick, read from the
    /// game's code, v1.5.7). So a press goes here the way it goes in the game: the game looks for
    /// its Tab, through the filter in front of its keys, and then the mod's table has its turn.
    /// </summary>
    public class MapTurnTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";
        private const string TurnedToTheMap =
            "Map. The brackets, M and Period read the map around you. Space pauses or runs time. Shift plus Tab returns to the menu.";
        private const string TurnedWhereTimeStands =
            "Map. The brackets, M and Period read the map around you. Time stands still. Shift plus Tab returns to the menu.";
        private const string AtRest = "On the map. Shift plus Tab returns to the menu.";
        private const string StoryNoticeIsUp = "A story notice is up. Enter closes it.";
        private const string HintOfASiege =
            "Up and down browse options, Space selects. 1 pauses time, 2 and 3 run it. Shift plus Tab turns to the map.";
        private const string Assault = "Lead an assault, disabled: You need to wait for the siege equipment to be prepared, 1 of 2";

        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly KeyBindings _bindings = new KeyBindings(KeyActions.All);
        private readonly KeyModes _modes = new KeyModes { Use = KeyModeUse.InUse };
        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM();
        private readonly Panel _panel = new Panel();
        private readonly Cover _cover = new Cover();
        private readonly StoryNotice _story = new StoryNotice();
        private readonly FakeSceneNotification _question = new FakeSceneNotification();
        private readonly KeyClaims _claims;
        private readonly NarrationCoordinator _screens;
        private readonly NavigationHotkeys _table;

        /// <summary>Whether the game saw its Tab go down: it then leaves the menu.</summary>
        private bool _theGameLeft;

        /// <summary>What comes of the game's Tab, in the same frame and before the mod's turn: the menu's way out can lead into another menu.</summary>
        private Action? _theWayOut;

        /// <summary>The panel the game shows beside the menu, as far as the keys see it: a side panel with rows.</summary>
        private sealed class Panel
        {
            internal List<string> Rows { get; } = new List<string> { "Attackers", "Defenders" };

            internal int Activated { get; set; }
        }

        /// <summary>A screen that comes up over the menu.</summary>
        private sealed class Cover
        {
        }

        /// <summary>A panel beside that screen, and not beside the menu.</summary>
        private sealed class PanelOfTheCover
        {
        }

        /// <summary>A story notice of the game's, which waits for Enter over everything.</summary>
        private sealed class StoryNotice
        {
            public bool IsShown { get; set; }

            public string Text { get; set; } = "Vostrum has fallen.";

            public void ExecuteClose() => IsShown = false;
        }

        public MapTurnTests()
        {
            _claims = new KeyClaims(_keyboard, _bindings.OfAMode, Log);
            _bindings.Changed += () => _claims.Reset(_bindings.OfAMode);
            var keys = new KeyReader(_keyboard, _bindings, _modes, _claims);
            var catalog = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(
                catalog, new ModSettings(), noGame, noGame, noGame, noGame, keys: _bindings,
                keepsTheMapTurn: () => keys.IsTheModsAlone(MapActions.TurnToTheMap));
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeGameMenuVM).FullName!, catalog.Find(Screen)!);
            registry.Register(typeof(Panel).FullName!, new ScreenDescriptor("Encounter panel")
            {
                SidePanelOf = "Menu",
                TakesScreenKeys = true,
                CustomListSource = (viewModel, _) => new ListSource(
                    count: () => ((Panel)viewModel).Rows.Count,
                    textAt: index => ((Panel)viewModel).Rows[index],
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => ((Panel)viewModel).Activated++),
            });
            registry.Register(typeof(Cover).FullName!, new ScreenDescriptor("Inquiry")
            {
                CustomListSource = (_, _) => new ListSource(() => 1, _ => "Yes", _ => false, _ => false, _ => { }),
            });
            registry.Register(typeof(PanelOfTheCover).FullName!, new ScreenDescriptor("Another panel")
            {
                SidePanelOf = "Inquiry",
                CustomListSource = (_, _) => new ListSource(() => 1, _ => "A row", _ => false, _ => false, _ => { }),
            });
            registry.Register(typeof(StoryNotice).FullName!, new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "IsShown" },
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "ExecuteClose",
                OverlayComposer = (viewModel, _) => ((StoryNotice)viewModel).IsShown ? ((StoryNotice)viewModel).Text : null,
            });
            registry.Register(
                typeof(FakeSceneNotification).FullName!, catalog.Find("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")!);
            _screens = new NarrationCoordinator(_reader, registry, Log);
            _table = KeyTables.Navigation(_screens, _keyboard, _bindings, _modes, _claims);
            _question.Tell = property => _screens.OnViewModelPropertyChanged(_question, property);
        }

        // ---- the game's frames, and what is said in them ----

        /// <summary>One frame: the game reads its keyboard anew and looks for its Tab, and then the mod has its turn.</summary>
        private void Frame(params Key[] pressed)
        {
            _keyboard.Press(pressed);
            _claims.NextFrame();
            if (_claims.Tell(Key.Tab, _keyboard.IsKeyPressed(Key.Tab)))
            {
                _theGameLeft = true;
                _theWayOut?.Invoke();
            }

            _table.Tick(1f / 60f);
        }

        /// <summary>Everything said during this, and in the ten frames after it.</summary>
        private string[] Said(Action action)
        {
            int before = _reader.Announced.Count;
            action();
            for (int frame = 0; frame < 10; frame++)
            {
                Frame();
            }

            return _reader.Announced.Skip(before).Select(line => line.Text).ToArray();
        }

        /// <summary>Everything said at a key that is tapped with others held: they are let go after it.</summary>
        private string[] Tap(Key key, params Key[] held) => Said(() =>
        {
            _keyboard.Hold(held);
            Frame(key);
            Frame();
            _keyboard.ReleaseAll();
        });

        private string[] ShiftTab() => Tap(Key.Tab, Key.LeftShift);

        /// <summary>The siege's menu: a wait with two options, the first of them switched off. What it opened with.</summary>
        private string Siege(string title = "")
        {
            _menu.MenuId = FakeWaitMenu.Siege;
            _menu.TitleText = title;
            _menu.ContextText = "You are besieging Vostrum.";
            _menu.MenuContext.GameMenu.IsWaitActive = true;
            var assault = new FakeGameMenuItemVM("Lead an assault") { IsEnabled = false };
            assault.ItemHint.HintText = "You need to wait for the siege equipment to be prepared.";
            _menu.ItemList.Add(assault);
            _menu.ItemList.Add(new FakeGameMenuItemVM("Request a parley"));
            return TheMenuComesUp();
        }

        /// <summary>A town's first menu, as the player rides in: it does not wait, and its way out leaves the town. What it opened with.</summary>
        private string Town()
        {
            _menu.MenuId = "town";
            _menu.TitleText = "Town Center";
            _menu.ContextText = "You have arrived in Poros.";
            _menu.ItemList.Add(new FakeGameMenuItemVM("Go to the keep"));
            _menu.ItemList.Add(new FakeGameMenuItemVM("Leave", leaves: true));
            return TheMenuComesUp();
        }

        /// <summary>The menu comes up over the open map, and what it opened with.</summary>
        private string TheMenuComesUp() => Assert.Single(Said(() => _screens.OnMovieLoaded("GameMenu", _menu)));

        /// <summary>The panel comes up beside the menu, and the player goes into it.</summary>
        private void IntoThePanel()
        {
            _screens.OnMovieLoaded("the panel", _panel);
            Tap(Key.Slash);
        }

        /// <summary>The game turns the menu into another one: its name and its rows at once, and its text a frame later (GameMenuVM.Refresh and OnFrameTick, read from the game's code, v1.5.7).</summary>
        private void TurnInto(string id, string title, string text, bool waits, bool textAtOnce = false)
        {
            _menu.TitleText = title;
            _screens.OnViewModelPropertyChanged(_menu, "TitleText");
            _menu.MenuId = id;
            _screens.OnViewModelPropertyChanged(_menu, "MenuId");
            _menu.MenuContext.GameMenu.IsWaitActive = waits;
            _menu.ItemList.Clear();
            _menu.ItemList.Add(new FakeGameMenuItemVM("Attack!"));
            if (!textAtOnce)
            {
                Frame();
            }

            if (_menu.ContextText != text)
            {
                _menu.ContextText = text;
                _screens.OnViewModelPropertyChanged(_menu, "ContextText");
            }
        }

        // ---- there and back ----

        [Fact]
        public void The_hint_of_a_menu_that_waits_names_the_key_behind_the_time_keys()
        {
            Assert.Equal($"You are besieging Vostrum. {HintOfASiege}", Siege());
        }

        [Fact]
        public void Shift_plus_Tab_turns_to_the_map_and_back_to_the_option_the_player_was_on()
        {
            Siege();
            Assert.Equal(new[] { Assault }, Tap(Key.Down));

            Assert.Equal(new[] { TurnedToTheMap }, ShiftTab());
            Assert.Equal((MapKeysReach.TurnedTo, TimeKeysReach.Alone), (_screens.MapKeysReach, _screens.TimeKeysReach));

            Assert.Equal(new[] { Assault }, ShiftTab());
            Assert.Equal((MapKeysReach.Nothing, TimeKeysReach.BesideARow), (_screens.MapKeysReach, _screens.TimeKeysReach));
            Assert.False(_theGameLeft);
        }

        [Theory]
        [InlineData("", "You are besieging Vostrum.")]
        [InlineData("Siege Camp", "Siege Camp.")]
        public void With_the_cursor_on_the_text_the_way_back_says_the_title_or_the_text_where_there_is_none(string title, string said)
        {
            Siege(title);
            ShiftTab();

            Assert.Equal(new[] { said }, ShiftTab());
        }

        /// <summary>The option the cursor was on can be gone by then: the game fills the menu anew while it waits.</summary>
        [Fact]
        public void Where_the_option_is_gone_by_then_the_way_back_says_the_menu()
        {
            Siege();
            Tap(Key.End);
            ShiftTab();
            _menu.ItemList.RemoveAt(1);

            Assert.Equal(new[] { "You are besieging Vostrum." }, ShiftTab());
            Assert.Equal(TimeKeysReach.Alone, _screens.TimeKeysReach); // on the text, where Space is for time
            Assert.Equal(new[] { "Lead an assault, disabled: You need to wait for the siege equipment to be prepared, 1 of 1" }, Tap(Key.Down));
        }

        /// <summary>The owner's own example (Q101): in the first menu of Poros they hear who is near before they leave the town. Time stands still there, and the words promise no key for it.</summary>
        [Fact]
        public void In_a_menu_that_does_not_wait_the_first_press_turns_too_and_says_that_time_stands_still()
        {
            Assert.Equal(
                "Town Center. You have arrived in Poros. Up and down browse options, Space selects. Shift plus Tab turns to the map. Tab chooses Leave.",
                Town());

            Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
            Assert.Equal((MapKeysReach.TurnedTo, TimeKeysReach.TimeStands), (_screens.MapKeysReach, _screens.TimeKeysReach));

            Assert.Equal(new[] { "Town Center." }, ShiftTab());
            Assert.Equal((MapKeysReach.Nothing, TimeKeysReach.Nothing), (_screens.MapKeysReach, _screens.TimeKeysReach));
            Assert.Equal(new[] { "Go to the keep, 1 of 2" }, Tap(Key.Down));
            Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
            Assert.Equal(new[] { "Go to the keep, 1 of 2" }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        [Fact]
        public void A_menu_that_does_not_wait_and_has_nothing_to_choose_has_the_turn_too()
        {
            _menu.MenuId = "a menu without a wait";
            _menu.ContextText = "There is nothing to do here.";
            Assert.Equal("There is nothing to do here. Shift plus Tab turns to the map.", TheMenuComesUp());

            Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
            Assert.Equal(new[] { "There is nothing to do here." }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        /// <summary>The game can end a wait, or begin one, in the menu that is up. The player stays on the map, and only what is said of time changes.</summary>
        [Fact]
        public void Where_the_wait_ends_and_the_menu_stays_the_player_stays_on_the_map()
        {
            Siege();
            Tap(Key.Down);
            ShiftTab();

            Assert.Empty(Said(() => _menu.MenuContext.GameMenu.IsWaitActive = false));
            Assert.Equal((MapKeysReach.TurnedTo, TimeKeysReach.TimeStands), (_screens.MapKeysReach, _screens.TimeKeysReach));

            Assert.Empty(Said(() => _menu.MenuContext.GameMenu.IsWaitActive = true));
            Assert.Equal((MapKeysReach.TurnedTo, TimeKeysReach.Alone), (_screens.MapKeysReach, _screens.TimeKeysReach));
            Assert.Equal(new[] { Assault }, ShiftTab());
        }

        /// <summary>What a key of the player's brings cuts off what is being said. What the menu says by itself, once the turn is over, waits its turn.</summary>
        [Fact]
        public void The_answers_to_a_key_cut_in_and_the_menus_own_name_waits()
        {
            Siege("Siege Camp");
            AnnouncementPriority Last(Action act)
            {
                Said(act);
                return _reader.Announced.Last().Priority;
            }

            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => ShiftTab()));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => Tap(Key.Down)));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => ShiftTab()));
            Assert.Equal("Siege Camp.", _reader.Announced.Last().Text);

            ShiftTab();
            Assert.Equal(AnnouncementPriority.High, Last(TheKeyCannotBeKeptAnyLonger));
            Assert.Equal("Siege Camp", _reader.Announced.Last().Text);
        }

        [Fact]
        public void The_log_says_when_the_player_turned_and_when_they_turned_back()
        {
            Siege();
            ShiftTab();
            ShiftTab();

            Assert.Equal(
                new[]
                {
                    "The map's keys are on: the player turned from 'Menu' (menu_siege_strategies).",
                    "The map's keys are off: the player turned back.",
                },
                AboutTheTurn());
        }

        private string[] AboutTheTurn() => Logged("The map's keys are ");

        // ---- the game's Tab ----

        [Fact]
        public void Tab_alone_stays_the_games_on_the_menu_and_on_the_map()
        {
            Siege();
            Assert.Empty(Tap(Key.Tab));
            Assert.True(_theGameLeft);

            _theGameLeft = false;
            ShiftTab();
            Assert.False(_theGameLeft);
            Assert.Empty(Tap(Key.Tab));
            Assert.True(_theGameLeft);
        }

        [Fact]
        public void A_Shift_that_comes_after_Tab_turns_nothing()
        {
            Siege();

            Assert.Empty(Said(() =>
            {
                _keyboard.Hold(Key.Tab);
                Frame(Key.Tab);
                _keyboard.Hold(Key.LeftShift);
                Frame();
                Frame();
                _keyboard.ReleaseAll();
            }));
            Assert.True(_theGameLeft);
            Assert.False(_screens.IsTurnedToTheMap);
        }

        [Fact]
        public void A_Shift_that_is_let_go_before_Tab_leaves_the_game_no_half_key()
        {
            Siege();

            Assert.Equal(new[] { TurnedToTheMap }, Said(() =>
            {
                _keyboard.Hold(Key.LeftShift, Key.Tab);
                Frame(Key.Tab);
                _keyboard.ReleaseAll();
                _keyboard.Hold(Key.Tab);
                for (int frame = 0; frame < 20; frame++)
                {
                    Frame();
                    Assert.False(_claims.Tell(Key.Tab, _keyboard.IsKeyDown(Key.Tab)));
                }

                _keyboard.LetGo(Key.Tab);
            }));
            Assert.False(_theGameLeft);
        }

        /// <summary>
        /// The most important one. Where no key can be kept from the game, a press would turn to
        /// the map and leave the menu at once: so the turn is not offered, does nothing and is
        /// not named.
        /// </summary>
        [Theory]
        [InlineData("the modes are switched off", true)]
        [InlineData("the filter is not in its place", true)]
        [InlineData("the player gave its key away", true)]
        [InlineData("the modes are switched off", false)]
        [InlineData("the filter is not in its place", false)]
        [InlineData("the player gave its key away", false)]
        public void Where_the_key_cannot_be_kept_the_turn_is_not_named_and_the_press_is_the_games(string why, bool waits)
        {
            switch (why)
            {
                case "the modes are switched off":
                    _modes.Use = KeyModeUse.SwitchedOff;
                    break;
                case "the filter is not in its place":
                    _modes.Use = KeyModeUse.NotAvailable;
                    break;
                case "the player gave its key away":
                    _bindings.Choose(KeyChoices.None.WithNoKey(MapActions.TurnToTheMap.Slots[0]));
                    break;
            }

            _menu.MenuContext.GameMenu.IsWaitActive = waits;
            Assert.DoesNotContain("turns to the map", Town());

            Assert.Empty(ShiftTab());
            Assert.True(_theGameLeft);
            Assert.False(_screens.IsTurnedToTheMap);
            Assert.NotEqual(MapKeysReach.TurnedTo, _screens.MapKeysReach);
            Assert.Empty(AboutTheTurn());
        }

        /// <summary>
        /// A wait with nothing to choose, such as captivity's, has no turn: the map's keys reach
        /// there as it is. It keeps the key from the game too: the game's own Tab takes no notice
        /// of Shift, and would choose the way out of the very next menu. Tab alone stays the game's.
        /// </summary>
        [Fact]
        public void Where_the_map_has_its_keys_already_the_key_says_so_and_leaves_nothing()
        {
            _menu.MenuId = "prisoner_wait";
            _menu.ContextText = "You are taken captive by Deserters.";
            _menu.MenuContext.GameMenu.IsWaitActive = true;

            Assert.DoesNotContain("turns to the map", TheMenuComesUp());
            for (int press = 0; press < 3; press++)
            {
                Assert.Equal(new[] { "The map's keys work here already." }, ShiftTab());
                Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Last().Priority);
            }

            Assert.False(_theGameLeft);
            Assert.False(_screens.IsTurnedToTheMap);
            Assert.Empty(AboutTheTurn());

            Assert.Empty(Tap(Key.Tab));
            Assert.True(_theGameLeft);
        }

        /// <summary>
        /// How a siege would be lost: its way out asks first, and the question has a way out of
        /// its own, which ends the siege (SiegeEventCampaignBehavior, read from the game's code,
        /// v1.5.7). A player who wants one more look at the map before they answer, or who missed
        /// the Shift the first time, presses the key they know from the camp. It turns there too,
        /// and answers nothing.
        /// </summary>
        [Theory]
        [InlineData("the way out was chosen")]
        [InlineData("Tab without its Shift")]
        [InlineData("Tab without its Shift, on the map")]
        [InlineData("a Shift that came late")]
        public void After_the_camp_the_key_does_not_answer_the_question_whether_to_leave(string how)
        {
            Siege();
            _menu.ItemList.Add(new FakeGameMenuItemVM("Leave", leaves: true) { WhenRun = TheGameAsksWhetherToLeave });
            _theWayOut = TheGameAsksWhetherToLeave;
            switch (how)
            {
                case "the way out was chosen":
                    Tap(Key.End);
                    Tap(Key.Space);
                    break;
                case "Tab without its Shift, on the map":
                    ShiftTab();
                    Tap(Key.Tab);
                    break;
                case "Tab without its Shift":
                    Tap(Key.Tab);
                    break;
                case "a Shift that came late":
                    Said(() =>
                    {
                        _keyboard.Hold(Key.Tab);
                        Frame(Key.Tab);
                        _keyboard.Hold(Key.LeftShift);
                        Frame();
                        _keyboard.ReleaseAll();
                    });
                    break;
            }

            Assert.Equal("menu_siege_strategies_break_siege", _menu.MenuId);
            _theGameLeft = false;
            for (int times = 0; times < 3; times++)
            {
                Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
                Assert.Equal(new[] { "Your siege engines will be lost." }, ShiftTab());
            }

            Assert.False(_theGameLeft);
            Assert.Equal(new[] { 0, 0 }, _menu.ItemList.Select(option => option.Runs));

            // Tab alone is the game's there, as in every menu, and that is the one that ends the siege.
            _theWayOut = null;
            Assert.Empty(Tap(Key.Tab));
            Assert.True(_theGameLeft);
        }

        /// <summary>What the game asks before a siege is given up: a menu of its own, which does not wait.</summary>
        private void TheGameAsksWhetherToLeave()
        {
            TurnInto("menu_siege_strategies_break_siege", "", "Your siege engines will be lost.", waits: false, textAtOnce: true);
            _menu.ItemList.Clear();
            _menu.ItemList.Add(new FakeGameMenuItemVM("Return to siege"));
            _menu.ItemList.Add(new FakeGameMenuItemVM("Go on.", leaves: true));
        }

        [Fact]
        public void A_reason_that_cannot_be_read_leaves_no_press_without_an_answer()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(Cover).FullName!, new ScreenDescriptor("Wait")
            {
                SuppressTabFocusCycle = true,
                GameTimeKeys = (_, _) => true,
                MapTurn = new MapTurn(
                    (_, _) => "not now", (_, _) => "a wait", _ => "Map.", () => "On the map.", (_, _) => throw new InvalidOperationException("planted")),
            });
            var screens = new NarrationCoordinator(_reader, registry, Log);
            screens.OnMovieLoaded("Wait", _cover);

            screens.TurnToTheMapOrBack();

            Assert.Equal("No action here.", _reader.Announced.Last().Text);
            Assert.Contains("planted", Assert.Single(TakeErrors()));
        }

        /// <summary>Tab alone on the panel beside a menu: the game takes the way out, and the mod does nothing with the same press.</summary>
        [Fact]
        public void On_the_panel_beside_a_menu_Tab_alone_is_the_games_and_nothing_else()
        {
            Siege();
            IntoThePanel();

            Assert.Empty(Tap(Key.Tab));
            Assert.True(_theGameLeft);
        }

        /// <summary>A fault in the filter: from that press on every key is the game's.</summary>
        [Fact]
        public void A_filter_that_fails_as_the_key_goes_down_turns_nothing()
        {
            Siege();
            _claims.Claim(KeyChord.Shift(Key.Tab));
            Assert.False(_claims.IsBroken);

            int before = _reader.Announced.Count;
            _keyboard.Hold(Key.LeftShift);
            _keyboard.Press(Key.Tab);
            var broken = new KeyClaims(new FakeBrokenKeyboard(), _bindings.OfAMode, Log);
            broken.Claim(KeyChord.Shift(Key.Tab));
            Assert.True(broken.Tell(Key.Tab, keyboardSays: true));
            KeyTables.Navigation(_screens, _keyboard, _bindings, _modes, broken).Tick(1f / 60f);

            Assert.Equal(before, _reader.Announced.Count);
            Assert.False(_screens.IsTurnedToTheMap);
            Assert.Single(TakeErrors());
        }

        /// <summary>The key is the player's (round 153). The words name it, and Shift plus Tab is then the game's Tab again.</summary>
        [Fact]
        public void A_key_the_player_chose_for_it_is_named_and_does_it()
        {
            _bindings.Choose(KeyChoices.None.With(MapActions.TurnToTheMap.Slots[0], KeyChord.Ctrl(Key.F10)));

            Assert.EndsWith("2 and 3 run it. Ctrl plus F10 turns to the map.", Siege());
            Assert.EndsWith("Space pauses or runs time. Ctrl plus F10 returns to the menu.", Assert.Single(Tap(Key.F10, Key.LeftControl)));
            Assert.Equal(new[] { "On the map. Ctrl plus F10 returns to the menu." }, Tap(Key.Down));
            Assert.Equal(new[] { "You are besieging Vostrum." }, Tap(Key.F10, Key.LeftControl));
            _menu.MenuContext.GameMenu.IsWaitActive = false;
            Assert.EndsWith("Time stands still. Ctrl plus F10 returns to the menu.", Assert.Single(Tap(Key.F10, Key.LeftControl)));

            Assert.False(_theGameLeft);
            Assert.Empty(ShiftTab());
            Assert.True(_theGameLeft);
        }

        // ---- on the map ----

        /// <summary>A key of the menu's that rests says where the player is, and the cursor stays.</summary>
        [Fact]
        public void The_menus_own_keys_rest_and_say_where_the_player_is()
        {
            Siege();
            Tap(Key.Down);
            ShiftTab();

            foreach (Key key in new[] { Key.Down, Key.Up, Key.Left, Key.Right, Key.End, Key.H, Key.U })
            {
                Assert.Equal(new[] { AtRest }, Tap(key));
            }

            Assert.Equal(new[] { Assault }, ShiftTab());
        }

        /// <summary>
        /// Every key the mod can read, at the screens' table, with the player on the map: beside
        /// the menu's own keys, which rest, it answers none. The map's tables have the brackets, M,
        /// Period, Home and G, the notices' has Slash, the time keys have a table of their own, and
        /// Enter and Tab are the game's.
        /// </summary>
        [Theory]
        [InlineData(true, Assault)]
        [InlineData(false, "Go to the keep, 1 of 2")]
        public void EveryKey_AloneWithShiftWithCtrlAndWithBoth(bool waits, string row)
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    $"Tab: the game leaves the menu; Shift: {row}; Ctrl+Shift: {row}",
                    $"U: {AtRest}",
                    "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives.",
                    $"H: {AtRest}",
                    $"Up: {AtRest}",
                    $"Left: {AtRest}",
                    $"Right: {AtRest}",
                    $"End: {AtRest}",
                    $"Down: {AtRest}",
                },
                (key, held) =>
                {
                    var play = new MapTurnTests();
                    _ = waits ? play.Siege() : play.Town();
                    play.Tap(Key.Down);
                    play.ShiftTab();
                    IEnumerable<string> said = play.Tap(key, held);
                    return string.Join(" | ", play._theGameLeft ? said.Append("the game leaves the menu") : said);
                });
        }

        /// <summary>Space is the game's time key there, and no option is chosen with it, also where the game takes no time key.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Space_chooses_nothing_while_the_player_is_on_the_map(bool waits)
        {
            _ = waits ? Siege() : Town();
            Tap(Key.End);
            ShiftTab();

            Assert.Empty(Tap(Key.Space));
            Assert.Equal(0, _menu.ItemList[1].Runs);

            ShiftTab();
            Tap(Key.Space);
            Assert.Equal(1, _menu.ItemList[1].Runs);
        }

        /// <summary>
        /// Enter opens the game's event log on the map and on the menu alike, so it is the game's
        /// there. The panel beside the menu keeps it from the game, and gives it back meanwhile.
        /// </summary>
        [Fact]
        public void Enter_is_the_games_on_the_map_also_where_the_panel_had_it()
        {
            Siege();
            IntoThePanel();
            Tap(Key.Down);
            Assert.True(_screens.TakesScreenKeys);

            ShiftTab();
            Assert.False(_screens.TakesScreenKeys);
            Assert.Empty(Tap(Key.Enter));
            Assert.Equal(0, _panel.Activated);

            ShiftTab();
            Assert.True(_screens.TakesScreenKeys);
            Tap(Key.Enter);
            Assert.Equal(1, _panel.Activated);
        }

        /// <summary>Enter acts as it comes up, on what it went down on: that is out of reach once the player turned.</summary>
        [Fact]
        public void An_Enter_that_is_held_while_the_player_turns_does_nothing_as_it_comes_up()
        {
            Siege();
            IntoThePanel();
            Tap(Key.Down);
            _keyboard.Hold(Key.Enter);
            Frame(Key.Enter);
            _keyboard.Hold(Key.LeftShift);
            Frame(Key.Tab);
            _keyboard.ReleaseAll();
            _keyboard.LetGo(Key.Enter);
            Frame();

            Assert.True(_screens.IsTurnedToTheMap);
            Assert.Equal(0, _panel.Activated);
        }

        /// <summary>What the menu says by itself it still says: a new day of the wait.</summary>
        [Fact]
        public void The_menus_text_that_changes_is_said_on_the_map_too()
        {
            Siege();
            ShiftTab();
            _menu.ContextText = "You are besieging Vostrum. The camp is ready.";

            Assert.Equal(
                new[] { "You are besieging Vostrum. The camp is ready." },
                Said(() => _screens.OnViewModelPropertyChanged(_menu, "ContextText")));
            Assert.True(_screens.IsTurnedToTheMap);
        }

        /// <summary>The game brings up a story notice over whatever is there.</summary>
        private void AStoryNoticeComes()
        {
            _screens.OnMovieLoaded("SceneNotification", _story);
            _story.IsShown = true;
            Assert.Equal(new[] { _story.Text }, Said(() => _screens.OnViewModelPropertyChanged(_story, "IsShown")));
        }

        /// <summary>A story notice waits for Enter over the map as over the menu, and the player is on the map as it closes.</summary>
        [Fact]
        public void A_story_notice_is_closed_with_Enter_and_ends_nothing()
        {
            Siege();
            ShiftTab();
            AStoryNoticeComes();

            Tap(Key.Enter);

            Assert.False(_story.IsShown);
            Assert.True(_screens.IsTurnedToTheMap);
        }

        /// <summary>A notice with buttons names the screen behind it as it goes (round 159). A player who turned to the map is there still, and hears no menu's name.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_question_of_the_storys_is_answered_and_ends_nothing(bool isTurnedToTheMap)
        {
            Siege("Siege Camp");
            if (isTurnedToTheMap)
            {
                ShiftTab();
            }

            _screens.OnMovieLoaded("SceneNotification", _question);
            _question.ComesUp(new FakeSceneNotification.Words
            {
                Title = "Do you want to execute dey Tervagne?", Negative = "Forget It", Affirmative = "Execute Him",
            });

            Assert.Equal(isTurnedToTheMap ? Array.Empty<string>() : new[] { "Siege Camp" }, Tap(Key.Escape));

            Assert.Equal(new[] { "forgotten" }, _question.Did);
            Assert.Equal(isTurnedToTheMap, _screens.IsTurnedToTheMap);
        }

        /// <summary>
        /// Behind a story notice nothing turns, neither to the map nor back: the notice has the
        /// keyboard, and says so. Once it is closed the same key turns again.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Behind_a_story_notice_nothing_turns(bool isTurnedToTheMap)
        {
            Siege();
            Tap(Key.Down);
            if (isTurnedToTheMap)
            {
                ShiftTab();
            }

            AStoryNoticeComes();

            Assert.Equal(new[] { StoryNoticeIsUp }, ShiftTab());
            Assert.Equal(new[] { StoryNoticeIsUp }, Tap(Key.Down));
            Assert.Equal(isTurnedToTheMap, _screens.IsTurnedToTheMap);

            Tap(Key.Enter);
            Assert.Equal(new[] { isTurnedToTheMap ? Assault : TurnedToTheMap }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        /// <summary>Only the keys rest behind a story notice. What the menu says by itself is still said.</summary>
        [Fact]
        public void The_menus_text_that_changes_behind_a_story_notice_is_still_said()
        {
            Siege();
            AStoryNoticeComes();
            _menu.ContextText = "You are besieging Vostrum. The camp is ready.";

            Assert.Equal(
                new[] { "You are besieging Vostrum. The camp is ready." },
                Said(() => _screens.OnViewModelPropertyChanged(_menu, "ContextText")));
        }

        // ---- from the panel beside the menu ----

        [Theory]
        [InlineData(true, TurnedToTheMap)]
        [InlineData(false, TurnedWhereTimeStands)]
        public void From_the_panel_the_way_back_goes_to_the_panels_row(bool waits, string turned)
        {
            _ = waits ? Siege() : Town();
            IntoThePanel();
            Tap(Key.Down);
            Assert.Equal(new[] { "Defenders, 2 of 2" }, Tap(Key.Down));

            Assert.Equal(new[] { turned }, ShiftTab());
            Assert.Equal(new[] { AtRest }, Tap(Key.Down));
            Assert.Equal(new[] { "Defenders, 2 of 2" }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        /// <summary>The panel can go meanwhile, or have nobody left in it.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Where_the_panel_is_gone_by_then_the_way_back_says_the_menu(bool isReleased)
        {
            Siege();
            IntoThePanel();
            Tap(Key.Down);
            ShiftTab();
            if (isReleased)
            {
                _screens.OnMovieReleased(_panel);
            }
            else
            {
                _panel.Rows.Clear();
            }

            Assert.Equal(new[] { "You are besieging Vostrum." }, ShiftTab());
            Assert.Equal(new[] { Assault }, Tap(Key.Down));
        }

        /// <summary>What is not beside the menu keeps the keys to itself, as on every screen (round 122): here the panel of a screen whose own keys the game has taken away.</summary>
        [Fact]
        public void From_a_panel_that_is_not_the_menus_nothing_turns()
        {
            bool hasTheKeys = true;
            Siege();
            _screens.OnMovieLoaded("Inquiry", _cover, () => hasTheKeys, () => true);
            _screens.OnMovieLoaded("its panel", new PanelOfTheCover());
            hasTheKeys = false;

            Assert.Equal("No action here.", ShiftTab().Last());

            Assert.False(_theGameLeft);
            Assert.False(_screens.IsTurnedToTheMap);
            Assert.Empty(AboutTheTurn());
        }

        [Fact]
        public void From_the_panels_own_name_the_way_back_says_that_name()
        {
            Siege();
            IntoThePanel();
            ShiftTab();

            Assert.Equal(new[] { "Encounter panel." }, ShiftTab());
        }

        // ---- the turn ends by itself ----

        /// <summary>The filter in front of the game's keys fails, or is switched off: the way back could not be kept from the game, so there is no turn any more, and the menu stays.</summary>
        private void TheKeyCannotBeKeptAnyLonger() => _modes.Use = KeyModeUse.NotAvailable;

        /// <summary>It is judged at every question: from the moment the menu is not that menu any more, the map's keys are off.</summary>
        [Theory]
        [InlineData("closes", "'Menu' closed")]
        [InlineData("is covered", "'Menu' is not in front any more")]
        [InlineData("is buried", "'Menu' is not in front any more")]
        [InlineData("is another", "'Menu' shows encounter now")]
        [InlineData("has no option left", "the wait has nothing to choose, and leaves the map its keys")]
        [InlineData("cannot keep its key", "their key cannot be kept from the game")]
        public void It_ends_by_itself_and_the_log_says_why(string how, string why)
        {
            bool isThere = true;
            Siege();
            _screens.OnMovieReleased(_menu);
            _screens.OnMovieLoaded("GameMenu", _menu, () => isThere, () => true);
            Frame();
            ShiftTab();
            Assert.Equal(MapKeysReach.TurnedTo, _screens.MapKeysReach);

            switch (how)
            {
                case "closes":
                    _screens.OnMovieReleased(_menu);
                    break;
                case "is covered":
                    _screens.OnMovieLoaded("Inquiry", _cover);
                    break;
                case "is buried":
                    isThere = false;
                    break;
                case "is another":
                    _menu.MenuId = "encounter";
                    break;
                case "has no option left":
                    _menu.ItemList.Clear();
                    break;
                case "cannot keep its key":
                    TheKeyCannotBeKeptAnyLonger();
                    break;
            }

            Assert.NotEqual(MapKeysReach.TurnedTo, _screens.MapKeysReach);
            Assert.False(_screens.IsTurnedToTheMap);
            Assert.Equal($"The map's keys are off: {why}.", AboutTheTurn().Last());
        }

        [Fact]
        public void Where_the_same_menu_stays_it_says_its_name_and_its_keys_are_on_again()
        {
            Siege("Siege Camp");
            Tap(Key.Down);
            ShiftTab();

            Assert.Equal(new[] { "Siege Camp" }, Said(TheKeyCannotBeKeptAnyLonger));
            Assert.Equal(new[] { Assault }, Tap(Key.Down));
        }

        /// <summary>The menu's name comes a few frames after the turn has ended. What the player does by then is answered in its place.</summary>
        [Fact]
        public void A_key_that_is_pressed_before_the_menu_said_its_name_is_answered_instead()
        {
            Siege("Siege Camp");
            ShiftTab();
            TheKeyCannotBeKeptAnyLonger();

            Assert.Equal(new[] { Assault }, Tap(Key.Down));
        }

        [Fact]
        public void A_dialog_that_comes_before_the_menu_said_its_name_is_said_alone()
        {
            Siege("Siege Camp");
            ShiftTab();
            TheKeyCannotBeKeptAnyLonger();
            Assert.False(_screens.IsTurnedToTheMap);

            Assert.Equal(new[] { "Inquiry" }, Said(() => _screens.OnMovieLoaded("Inquiry", _cover)));
        }

        /// <summary>The turn ended by itself and the menu stayed. The player knows nothing of it yet, and their key was meant for the way back.</summary>
        [Fact]
        public void The_first_press_after_that_reads_the_menu_once_and_the_next_one_turns()
        {
            Siege("Siege Camp");
            ShiftTab();
            TheKeyCannotBeKeptAnyLonger();
            Assert.False(_screens.IsTurnedToTheMap);
            _modes.Use = KeyModeUse.InUse;

            Assert.Equal(new[] { "Siege Camp. You are besieging Vostrum." }, ShiftTab());
            Assert.Equal(new[] { TurnedToTheMap }, ShiftTab());
        }

        /// <summary>Whether the turn still holds is judged at every question, this one too.</summary>
        [Fact]
        public void A_key_that_rests_says_nothing_once_the_turn_is_over()
        {
            Siege();
            ShiftTab();
            TheKeyCannotBeKeptAnyLonger();
            int before = _reader.Announced.Count;

            _screens.SayTheScreenRests();

            Assert.Equal(before, _reader.Announced.Count);
        }

        /// <summary>
        /// Space runs time on the map and chooses on a row. Where the turn ended without a key of
        /// the player's, the next Space may still be meant for time: the cursor is on the menu's
        /// text by then, where it is that in a menu that waits, and chooses nothing in any.
        /// </summary>
        [Theory]
        [InlineData("the key could not be kept")]
        [InlineData("another menu came")]
        [InlineData("a dialog came and went")]
        public void A_Space_that_comes_just_after_the_turn_ended_chooses_nothing(string how)
        {
            Siege();
            Tap(Key.End);
            FakeGameMenuItemVM parley = _menu.ItemList[1];
            ShiftTab();
            switch (how)
            {
                case "the key could not be kept":
                    Said(TheKeyCannotBeKeptAnyLonger);
                    break;
                case "another menu came":
                    Said(() => TurnInto("encounter", "", "The garrison sallies out.", waits: false));
                    _menu.ItemList.Add(parley);
                    break;
                case "a dialog came and went":
                    Said(() => _screens.OnMovieLoaded("Inquiry", _cover));
                    Said(() => _screens.OnMovieReleased(_cover));
                    Assert.Equal(TimeKeysReach.Alone, _screens.TimeKeysReach);
                    break;
            }

            Assert.False(_screens.IsTurnedToTheMap);
            Tap(Key.Space);

            Assert.Equal(new[] { 0, 0 }, _menu.ItemList.Select(option => option.Runs));
        }

        /// <summary>
        /// The game writes the new menu's text a frame after the menu itself: the old text is not
        /// said for it, and the new one is said once, as ever. Both can also come between two
        /// turns of the mod's.
        /// </summary>
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void Where_the_menu_turns_into_another_one_that_ones_words_say_so(bool fromThePanel, bool atOnce)
        {
            Siege();
            if (fromThePanel)
            {
                IntoThePanel();
            }

            ShiftTab();

            Assert.Equal(
                new[] { "The garrison sallies out." },
                Said(() => TurnInto("encounter", "", "The garrison sallies out.", waits: false, textAtOnce: atOnce)));
            Assert.Equal(new[] { "Attack! 1 of 1" }, Tap(Key.Down));
        }

        /// <summary>The rare case: the new menu has the old one's text, and the game reports no change.</summary>
        [Fact]
        public void Where_the_new_menu_has_no_words_of_its_own_its_name_is_said()
        {
            Siege("Siege Camp");
            ShiftTab();

            Assert.Equal(
                new[] { "Vostrum" },
                Said(() => TurnInto("encounter", "Vostrum", "You are besieging Vostrum.", waits: false)));
        }

        /// <summary>A screen over the menu says itself, and its close names the menu, as ever. The turn is over then.</summary>
        [Fact]
        public void After_a_screen_that_came_over_it_the_player_is_at_the_menu()
        {
            Siege();
            Tap(Key.Down);
            ShiftTab();

            Assert.Equal(new[] { "Inquiry" }, Said(() => _screens.OnMovieLoaded("Inquiry", _cover)));
            Assert.Equal(new[] { "You are besieging Vostrum." }, Said(() => _screens.OnMovieReleased(_cover)));
            Assert.Equal(new[] { Assault }, Tap(Key.Down));
        }

        /// <summary>Nothing of it is kept for the next menu, which offers it anew.</summary>
        [Fact]
        public void The_next_menu_that_waits_begins_with_its_own_keys()
        {
            Siege();
            ShiftTab();
            Said(() => TurnInto("town_wait_menus", "", "You are waiting in Vostrum.", waits: true));

            Assert.Equal(MapKeysReach.Nothing, _screens.MapKeysReach);
            Assert.Equal(new[] { "Attack! 1 of 1" }, Tap(Key.Down));
            Assert.Equal(new[] { TurnedToTheMap }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        // ---- a press that comes a moment too late ----

        public static IEnumerable<object[]> WhereThePlayerWas =>
            from place in new[] { "on the menu's text", "on an option", "in the panel", "on the map", "just turned", "just turned back" }
            from waits in new[] { true, false }
            select new object[] { place, waits };

        /// <summary>
        /// The game puts another menu in place on its own schedule, as when a raid is over
        /// (VillageHostileActionCampaignBehavior, read from the game's code, v1.5.7). A player on
        /// the map who presses the key just then means the way back, and one in the menu has just
        /// cut off the words of the new one. So the first press reads the menu that came, and
        /// leaves nothing; the next one turns.
        /// </summary>
        [Theory]
        [MemberData(nameof(WhereThePlayerWas))]
        public void A_menu_that_the_game_put_there_by_itself_is_read_first_and_the_next_press_turns(string place, bool waits)
        {
            Siege();
            Tap(Key.Down);
            switch (place)
            {
                case "on the menu's text":
                    Tap(Key.Home);
                    break;
                case "in the panel":
                    IntoThePanel();
                    break;
                case "on the map":
                case "just turned back":
                    ShiftTab();
                    break;
            }

            bool rightBehindATurn = place.StartsWith("just", StringComparison.Ordinal);
            if (rightBehindATurn)
            {
                _keyboard.Hold(Key.LeftShift);
                Frame(Key.Tab);
                _keyboard.ReleaseAll();
            }

            Said(() => TurnInto("encounter", "Vostrum", "The garrison sallies out.", waits, textAtOnce: rightBehindATurn));

            Assert.Equal(new[] { "Vostrum. The garrison sallies out." }, ShiftTab());
            Assert.False(_screens.IsTurnedToTheMap);
            Assert.Equal(new[] { waits ? TurnedToTheMap : TurnedWhereTimeStands }, ShiftTab());
            Assert.False(_theGameLeft);
            Assert.Single(Logged("The key for the map read 'Menu' (encounter)"));
        }

        /// <summary>And again where the next one comes right behind the press that read: that press put no menu there.</summary>
        [Fact]
        public void Another_one_that_comes_right_behind_that_press_is_read_too()
        {
            Siege();
            Said(() => TurnInto("encounter", "Vostrum", "The garrison sallies out.", waits: false));
            _keyboard.Hold(Key.LeftShift);
            Frame(Key.Tab);
            _keyboard.ReleaseAll();
            Said(() => TurnInto("menu_siege_strategies_won", "", "The garrison is beaten.", waits: false, textAtOnce: true));

            Assert.Equal(new[] { "The garrison is beaten." }, ShiftTab());
            Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
        }

        /// <summary>A menu that the player chose is where they wanted to be, and its words are heard or cut off by their own will: the first press turns.</summary>
        [Theory]
        [InlineData("with Space on its option")]
        [InlineData("with the game's Tab")]
        public void In_a_menu_that_the_player_chose_the_first_press_turns(string how)
        {
            Town();
            void IntoTheWait() => TurnInto("town_wait_menus", "", "You are waiting in Poros.", waits: true, textAtOnce: true);
            _menu.ItemList[0].WhenRun = IntoTheWait;
            _theWayOut = IntoTheWait;
            Tap(Key.Down);

            Assert.Equal(
                new[] { "You are waiting in Poros. 1 pauses time, 2 and 3 run it." }, Tap(how == "with the game's Tab" ? Key.Tab : Key.Space));
            _theGameLeft = false;
            Assert.Equal(new[] { TurnedToTheMap }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        [Fact]
        public void Once_the_player_has_pressed_a_key_on_the_new_menu_the_first_press_turns()
        {
            Siege();
            ShiftTab();
            Said(() => TurnInto("encounter", "Vostrum", "The garrison sallies out.", waits: false));
            Tap(Key.Down);

            Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
            Assert.False(_theGameLeft);
        }

        /// <summary>
        /// The menu closes and the map is open again, and the player rides on. What comes up from
        /// there is a menu of its own, such as a town's as they arrive: the first press turns,
        /// however the last turn ended.
        /// </summary>
        [Fact]
        public void In_a_menu_that_came_up_from_the_open_map_the_first_press_turns()
        {
            Siege();
            ShiftTab();
            Said(() => _screens.OnMovieReleased(_menu));
            Assert.Equal(MapKeysReach.Everything, _screens.MapKeysReach);

            var next = new FakeGameMenuVM { MenuId = "town", TitleText = "Town Center", ContextText = "You have arrived in Poros." };
            Said(() => _screens.OnMovieLoaded("GameMenu", next));

            Assert.Equal(new[] { TurnedWhereTimeStands }, ShiftTab());
        }

        /// <summary>
        /// Something came over the menu and went again, as the game's own screens do at their keys,
        /// which the mod does not see. Its close names the menu, so the player knows where they
        /// are: the first press turns, whatever was before.
        /// </summary>
        [Theory]
        [InlineData("in the menu")]
        [InlineData("on the map")]
        [InlineData("in a menu that the game put there by itself")]
        public void After_a_screen_that_came_over_the_menu_the_first_press_turns(string where)
        {
            Siege();
            bool isAnother = where.Contains("by itself");
            if (where == "on the map")
            {
                ShiftTab();
            }
            else if (isAnother)
            {
                Said(() => TurnInto("encounter", "Vostrum", "The garrison sallies out.", waits: false));
            }

            Said(() => _screens.OnMovieLoaded("Inquiry", _cover));
            Said(() => _screens.OnMovieReleased(_cover));

            Assert.Equal(new[] { isAnother ? TurnedWhereTimeStands : TurnedToTheMap }, ShiftTab());
            Assert.False(_theGameLeft);
        }
    }
}
