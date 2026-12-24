using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests
{
    /// <summary>
    /// The root (round 132, step 7 of docs/PLAN-2026-12.md): the one place that builds the mod's
    /// parts from the seams the start hands it, and runs them frame by frame. Here it is built
    /// from fakes, as the start builds it from the game's side.
    /// </summary>
    public class ModRootTests : IDisposable
    {
        private const string FleetRefusal = "The fleet cannot be shown here.";
        private const float Frame = 0.016f;

        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();
        private readonly FakeSpeechProvider _speech = new FakeSpeechProvider();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeKeyboardFilter _filter = new FakeKeyboardFilter();
        private readonly FakeGameKeyBindings _gameKeys = new FakeGameKeyBindings();
        private readonly FakeGameLocation _location = new FakeGameLocation();
        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeModalHost _modalHost = new FakeModalHost();
        private readonly FakeGameScreens _screens = new FakeGameScreens();
        private readonly FakeKeyPressTiming _timing = new FakeKeyPressTiming();
        private readonly FakeGameActions _game = new FakeGameActions();
        private readonly FakeTroopPopup _troops = new FakeTroopPopup();
        private readonly FakeMapTravelProvider _travel = new FakeMapTravelProvider();
        private readonly FakeMapLookupProvider _camera = new FakeMapLookupProvider();
        private readonly FakeWaitMenu _waitMenu = new FakeWaitMenu();
        private readonly FakePlayerSiege _siege = new FakePlayerSiege();
        private readonly FakeMapNotices _onTheMap = new FakeMapNotices();
        private readonly FakeArmyPanel _army = new FakeArmyPanel();
        private readonly FakeEngineConsole _engineConsole = new FakeEngineConsole();
        private readonly FakeTextCaret _caret = new FakeTextCaret();
        private readonly FakeConsoleGame _console;
        private readonly FakeGameKeyOptions _gameKeyOptions;
        private readonly Dictionary<string, string> _variables = new Dictionary<string, string>();
        private readonly List<string> _renderings = new List<string>();
        private ModSettings _file = new ModSettings();
        private Exception? _unreadable;

        /// <summary>keys.txt as it is now: null where there is none.</summary>
        private string? _keys;

        /// <summary>Why keys.txt cannot be read, where it cannot.</summary>
        private Exception? _keysUnreadable;
        private ModRoot? _root;

        public ModRootTests()
        {
            _game.Texts[SceneMessageMutes.FleetRefusalTextId] = FleetRefusal;
            _console = new FakeConsoleGame(() => Root.Coordinator);
            _gameKeyOptions = new FakeGameKeyOptions(_gameKeys);
        }

        public void Dispose() => _root?.Dispose();

        private ModRoot Root => _root ??= new ModRoot(
            new LogService(_sink),
            _clock,
            new OutputCost(),
            _speech,
            () => _unreadable == null ? _file : throw _unreadable,
            saved => _file = saved,
            () => _keysUnreadable == null ? _keys : throw _keysUnreadable,
            written => _keys = written,
            _input,
            _filter,
            _gameKeys,
            _gameKeyOptions,
            _location,
            new FakeCampaignStatus(),
            _travel,
            _camera,
            _onTheMap,
            _army,
            new FakeStuckLockSentry(),
            _waitMenu,
            _siege,
            rendering =>
            {
                _renderings.Add(rendering);
                return _device;
            },
            _modalHost,
            _screens,
            _timing,
            _game,
            new FakeItemPopup(),
            _troops,
            new FakeGameTooltips(),
            new FakeSmithyGame(),
            new KnownScreens.NoGame(),
            new FakeNameDialog(),
            _caret,
            _engineConsole,
            _console,
            name => _variables.TryGetValue(name, out string? value) ? value : null,
            runElsewhere: work => work());

        private List<string> Spoken => _speech.Spoken.Select(line => line.Text).ToList();

        private List<string> Logged(LogLevel level) =>
            _sink.Entries.Where(entry => entry.Level == level).Select(entry => entry.Message).ToList();

        /// <summary>Ctrl plus F11, the options screen's key, and the frame it is read in.</summary>
        private void PressTheOptionsKey()
        {
            _input.Hold(Key.LeftControl);
            _input.Press(Key.F11);
            NextFrame();
        }

        /// <summary>One frame, a second after the last: past the time in which a repeated line is left unsaid. The game reads its keyboard in it before the mod's turn comes.</summary>
        private void NextFrame()
        {
            _clock.Advance(TimeSpan.FromSeconds(1));
            _filter.Frame();
            Root.Tick(Frame);
        }

        /// <summary>The frames of so many seconds, and one more.</summary>
        private void Wait(float seconds)
        {
            for (float passed = 0f; passed < seconds + Frame; passed += Frame)
            {
                NextFrame();
            }
        }

        /// <summary>A key goes down in one frame, and comes up in the next.</summary>
        private void Tap(Key key)
        {
            _input.Press(key);
            NextFrame();
            _input.Press();
            NextFrame();
        }

        private sealed class AViewOfTheMap
        {
        }

        /// <summary>Round 160: an Escape that opens the game's menu over a screen ends in the map's own call, once.</summary>
        [Fact]
        public void Escape_that_opens_the_games_menu_over_a_screen_reaches_the_game()
        {
            var screen = new AViewOfTheMap();
            Root.Catalog.Register(typeof(AViewOfTheMap).FullName!, new ScreenDescriptor("An offer") { Escape = ScreenEscape.OpensTheGamesMenu(("A.View", "HandleInput")) });
            Root.Coordinator.OnMovieLoaded("An offer", screen);
            NextFrame();

            _input.Press(Key.Escape);
            NextFrame();
            Assert.Equal(0, _game.MenusOpened);

            Assert.True(Root.Coordinator.NoteEscapeReleasedOn(screen));
            Assert.Equal(1, _game.MenusOpened);
        }

        /// <summary>Round 149: a line that came by itself under a held key was cut off, and is said again when the key is up.</summary>
        [Fact]
        public void A_line_under_a_held_key_is_said_again_when_the_key_is_up()
        {
            var objective = new FakeNoticeViewModel { NoticeContentText = "Go to trainer." };
            Root.Catalog.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Objective")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayComposer = (viewModel, log) => "Objective. " + ((FakeNoticeViewModel)viewModel).NoticeContentText,
            });
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("objectives", objective);
            _input.Press(Key.H);
            NextFrame();
            _input.Hold(Key.H);
            for (int frame = 0; frame < 20; frame++)
            {
                _input.Press();
                NextFrame();
            }

            objective.NoticeContentText = "Defend from left.";
            Root.Coordinator.OnViewModelPropertyChanged(objective, "NoticeContentText");
            NextFrame();
            Assert.Equal(1, Spoken.Count(line => line == "Objective. Defend from left."));

            _input.ReleaseAll();
            NextFrame();
            NextFrame();
            Assert.Equal(2, Spoken.Count(line => line == "Objective. Defend from left."));
        }

        /// <summary>Round 149: an arrow goes on by the time it is held, and the length of a frame is the game's to say.</summary>
        [Fact]
        public void A_held_arrow_is_told_how_long_the_frames_take()
        {
            Root.BeforeInitialScreen();
            PressTheOptionsKey();
            _input.ReleaseAll();
            _input.Press(Key.Down);
            NextFrame();
            int afterThePress = Spoken.Count;

            _input.Hold(Key.Down);
            _input.Press();
            for (float held = 0f; held < 0.45f; held += Frame)
            {
                NextFrame();
            }

            Assert.Equal(afterThePress, Spoken.Count);
            for (float held = 0f; held < 0.1f; held += Frame)
            {
                NextFrame();
            }

            Assert.Equal(afterThePress + 1, Spoken.Count);
        }

        // ---- the game's time keys (round 158) ----

        private FakeGameMenuVM? _menu;

        /// <summary>The siege's menu, up on the campaign map with time running, its first option in focus.</summary>
        private FakeGameMenuItemVM OnTheFirstOptionOfASiege(bool isEnabled)
        {
            _location.IsOnCampaignMap = true;
            _waitMenu.IsASiege("UnstoppablePlay");
            _travel.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: false);
            FakeGameMenuVM menu = _menu = new FakeGameMenuVM { MenuId = FakeWaitMenu.Siege, ContextText = "You are besieging Vostrum." };
            menu.MenuContext.GameMenu.IsWaitActive = true;
            var option = new FakeGameMenuItemVM("Lead an assault") { IsEnabled = isEnabled };
            option.ItemHint.HintText = "You need to wait for the siege equipment to be prepared.";
            menu.ItemList.Add(option);
            Root.Catalog.Register(
                typeof(FakeGameMenuVM).FullName!, Root.Catalog.Find("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM")!);
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("GameMenu", menu);
            Tap(Key.Down);
            return option;
        }

        /// <summary>
        /// Space goes down in the siege's menu, and the game has the key before the mod's turn in
        /// that frame (Module.OnApplicationTick, read from the game's code, v1.5.7): where it
        /// sees the press, it stops time or runs it again. What is said until well after it.
        /// </summary>
        private List<string> SpokenAfterSpaceInTheSiege()
        {
            int before = Spoken.Count;
            _input.Press(Key.Space);
            _clock.Advance(TimeSpan.FromSeconds(1));
            _filter.Frame();
            if (_filter.Judge?.Tell(Key.Space, keyboardSays: true) ?? true)
            {
                bool stops = _waitMenu.Now?.TimeMode != "Stop";
                _waitMenu.IsASiege(stops ? "Stop" : "UnstoppablePlay");
                _travel.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: stops);
            }

            Root.Tick(Frame);
            _input.Press();
            for (int frame = 0; frame < 20; frame++)
            {
                NextFrame();
            }

            return Spoken.Skip(before).ToList();
        }

        /// <summary>The owner's choice: Space there just chooses, or says why it cannot, and time stays as it is.</summary>
        [Fact]
        public void In_a_siege_Space_on_an_option_that_is_off_says_why_and_leaves_time_alone()
        {
            FakeGameMenuItemVM option = OnTheFirstOptionOfASiege(isEnabled: false);

            Assert.Equal(new[] { "Lead an assault, disabled: You need to wait for the siege equipment to be prepared" }, SpokenAfterSpaceInTheSiege());
            Assert.Equal("UnstoppablePlay", _waitMenu.Now!.Value.TimeMode);
            Assert.Equal(0, option.Runs);
        }

        /// <summary>The game's time key takes no notice of a Ctrl: the press for a second action is kept from it as well, and an option has none (round 164).</summary>
        [Fact]
        public void In_a_siege_Ctrl_plus_Space_on_an_option_leaves_time_alone_too()
        {
            OnTheFirstOptionOfASiege(isEnabled: false);
            _input.Hold(Key.LeftControl);

            Assert.Equal(new[] { "No second action here." }, SpokenAfterSpaceInTheSiege());
            Assert.Equal("UnstoppablePlay", _waitMenu.Now!.Value.TimeMode);
        }

        /// <summary>On the menu's own text there is no row for Space: it is the game's time key, with a Ctrl or without, and answered as that alone.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void In_a_siege_Space_on_the_menus_text_is_the_games_and_the_mod_says_what_time_does(bool withCtrl)
        {
            OnTheFirstOptionOfASiege(isEnabled: false);
            Tap(Key.Home);
            NextFrame();
            NextFrame();
            if (withCtrl)
            {
                _input.Hold(Key.LeftControl);
            }

            Assert.Equal(new[] { "Paused." }, SpokenAfterSpaceInTheSiege());
            Assert.Equal(new[] { "Playing." }, SpokenAfterSpaceInTheSiege());
        }

        /// <summary>Off equals today: without the filter Space chooses and flips time at once, and that is said behind the option's own words.</summary>
        [Fact]
        public void In_a_siege_without_the_filter_Space_on_an_option_flips_time_too_and_says_so()
        {
            _file.Set(ModSettings.CombatModeKey, "false");
            OnTheFirstOptionOfASiege(isEnabled: false);

            Assert.Equal(
                new[] { "Lead an assault, disabled: You need to wait for the siege equipment to be prepared", "Paused." },
                SpokenAfterSpaceInTheSiege());
        }

        /// <summary>The root gives the menu the siege to ask: its text ends with how far the camp is.</summary>
        [Fact]
        public void In_a_siege_the_menus_text_ends_with_how_far_the_camp_is()
        {
            _siege.CampIsAt(0.4f);
            OnTheFirstOptionOfASiege(isEnabled: false);
            int before = Spoken.Count;

            Tap(Key.Home);

            Assert.Equal(new[] { "You are besieging Vostrum. Building Siege Camp: 40%." }, Spoken.Skip(before));
        }

        /// <summary>The root watches the siege in every frame: what becomes ready is said without a key, and once.</summary>
        [Fact]
        public void In_a_siege_what_becomes_ready_is_said_by_itself()
        {
            _siege.CampIsAt(0.9f);
            OnTheFirstOptionOfASiege(isEnabled: false);
            Wait(SiegeWatch.LookEverySeconds);
            int before = Spoken.Count;

            _siege.CampIsAt(1f);
            Wait(SiegeWatch.LookEverySeconds);
            _siege.Finish("Battering Ram");
            Wait(4 * SiegeWatch.LookEverySeconds);

            Assert.Equal(new[] { "Siege camp ready.", "Battering Ram ready." }, Spoken.Skip(before));
        }

        /// <summary>
        /// The claim on Space outside a scene: it holds while an option has the focus and lapses
        /// a few frames after, the digits stay the game's all the time, and the log counts what
        /// was kept.
        /// </summary>
        [Fact]
        public void While_an_option_of_a_wait_has_the_focus_Space_is_kept_from_the_game_and_counted()
        {
            OnTheFirstOptionOfASiege(isEnabled: false);
            NextFrame();
            foreach (Key digit in new[] { Key.D1, Key.D2, Key.D3 })
            {
                Assert.True(TheGameSees(digit));
            }

            _input.Press(Key.Space);
            _filter.Frame();
            Assert.False(TheGameSees(Key.Space));
            Root.Tick(Frame);
            _input.Press();
            NextFrame();

            Tap(Key.Home);
            for (int frame = 0; frame < KeyClaims.FramesAClaimHolds; frame++)
            {
                NextFrame();
            }

            Assert.True(TheGameSees(Key.Space));

            // A scene comes: the count of what was asked outside one is written.
            _location.IsInScene = true;
            NextFrame();
            Assert.Contains(Logged(LogLevel.Info), line => line.StartsWith(KeyFilterKeeper.AskedLine + " outside a scene", StringComparison.Ordinal)
                && line.EndsWith("Kept from it: Space 1.", StringComparison.Ordinal));
        }

        /// <summary>
        /// The choice is made in the frame of the press, and what comes of it is all there is to
        /// say. The press was the mod's, so the game gets no half of it either: not the key that
        /// is still down in the next menu, and not its release. The next press is the game's.
        /// </summary>
        [Fact]
        public void In_a_siege_the_Space_that_chose_a_way_out_of_it_is_the_mods_until_it_is_up()
        {
            FakeGameMenuItemVM option = OnTheFirstOptionOfASiege(isEnabled: true);
            option.WhenRun = () =>
            {
                _waitMenu.Now = null;
                _menu!.MenuContext.GameMenu.IsWaitActive = false;
            };
            int before = Spoken.Count;

            _input.Hold(Key.Space);
            _input.Press(Key.Space);
            _filter.Frame();
            Assert.False(TheGameSees(Key.Space));
            Root.Tick(Frame);
            Assert.Equal(1, option.Runs);

            _input.Press();
            for (int frame = 0; frame < 2 * KeyClaims.FramesAClaimHolds; frame++)
            {
                NextFrame();
                Assert.False(TheGameSees(Key.Space));
            }

            _input.LetGo(Key.Space);
            _input.Press();
            NextFrame();
            Assert.False(TheGameSees(Key.Space));

            _input.Press();
            NextFrame();
            Assert.True(TheGameSees(Key.Space));
            Assert.Equal(before, Spoken.Count);
        }

        /// <summary>
        /// A key is for what was in front as it went down. The time table looks before the
        /// screens' keys are acted on: else the Space that closes a screen over the map would
        /// find the map bare, and be answered as a time key.
        /// </summary>
        [Fact]
        public void The_Space_that_closes_a_screen_over_the_map_is_no_time_key()
        {
            _location.IsOnCampaignMap = true;
            var screen = new FakeNoticeViewModel { NoticeContentText = "Game paused." };
            bool isUp = true;
            Root.Catalog.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Escape menu")
            {
                CustomListSource = (viewModel, log) => new ListSource(
                    count: () => 1, textAt: _ => "Return to the Game", isDisabledAt: _ => false, isHiddenAt: _ => false, activateAt: _ => isUp = false),
            });
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("EscapeMenu", screen, isAlive: () => isUp);
            Tap(Key.Down);
            int before = Spoken.Count;

            Tap(Key.Space);
            for (int frame = 0; frame < 20; frame++)
            {
                NextFrame();
            }

            Assert.False(isUp);
            Assert.Equal(before, Spoken.Count);
        }

        // ---- the siege's engines (round 163) ----

        /// <summary>The siege's menu with the map's view of the siege behind it, whose engines the player commands, and the cursor on the menu's last row.</summary>
        private FakeMapSiege OnTheMenusRowForTheEngines()
        {
            _siege.CampIsAt(0.4f);
            _siege.PlayerCommands = true;
            OnTheFirstOptionOfASiege(isEnabled: false);
            var view = new FakeMapSiege(new FakeSiegeInTheCampaign(playerDefends: false));
            Root.Catalog.Register(typeof(FakeMapSiege).FullName!, Root.Catalog.Find("SandBox.ViewModelCollection.MapSiege.MapSiegeVM")!);
            Root.Coordinator.OnMovieLoaded("MapSiegeOverlay", view);
            Tap(Key.Down);
            Assert.Equal("Siege engines, 2 of 2", Spoken.Last());
            return view;
        }

        /// <summary>
        /// The root puts the row into the menu, gives the list the map's view of the siege, and runs
        /// its keys: from the menu's row to an engine on its place and back. The Space that opens it is
        /// the row's alone, so the siege's time goes on as it did.
        /// </summary>
        [Fact]
        public void In_a_siege_the_menus_last_row_opens_the_engines_and_Left_leads_back_to_the_menu()
        {
            FakeMapSiege view = OnTheMenusRowForTheEngines();

            Assert.StartsWith("Siege engines. Up and Down browse. Space on a place of yours", Assert.Single(SpokenAfterSpaceInTheSiege()));
            Assert.Equal("UnstoppablePlay", _waitMenu.Now!.Value.TimeMode);
            Assert.True(_modalHost.IsHeld);

            Tap(Key.Down);
            Tap(Key.Down);
            Assert.Equal("Ram's place: Empty, 2 of 16", Spoken.Last());
            Tap(Key.Space);
            Assert.Equal("Battering Ram, 2 of 2", Spoken.Last());
            Tap(Key.Space);
            Assert.Same(FakeSiegeEngineType.Ram, view.Siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0)?.SiegeEngine);

            int before = Spoken.Count;
            Tap(Key.Left);
            NextFrame();
            Assert.False(_modalHost.IsHeld);
            Assert.Equal(new[] { "Siege engines closed.", "You are besieging Vostrum." }, Spoken.Skip(before));
            Tap(Key.Up);
            Assert.StartsWith("Lead an assault, disabled", Spoken.Last());
            Assert.Equal("UnstoppablePlay", _waitMenu.Now!.Value.TimeMode);
        }

        /// <summary>The question before "Cancel" has the mod's keys to itself, and its answer reaches the list.</summary>
        [Fact]
        public void In_a_siege_Cancel_asks_and_Enter_answers()
        {
            FakeMapSiege view = OnTheMenusRowForTheEngines();
            view.Siege.Put(FakeSiegePlaceType.AttackerRamSiegeMachine, 0, new FakeSiegeEngine(FakeSiegeEngineType.Ram, progress: 0.4f));
            Tap(Key.Space);
            Tap(Key.Down);
            Tap(Key.Down);
            Tap(Key.Space);

            Tap(Key.Space);
            Assert.Equal("This throws away the Battering Ram, 40% built. Enter does it, Escape keeps it.", Spoken.Last());
            Tap(Key.Enter);
            NextFrame();

            Assert.Null(view.Siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
            Assert.True(_modalHost.IsHeld);
            Assert.Equal("Ram's place: Empty, 2 of 16", Spoken.Last());
        }

        [Fact]
        public void The_options_do_not_open_over_the_sieges_engines_and_say_so()
        {
            OnTheMenusRowForTheEngines();
            Tap(Key.Space);

            PressTheOptionsKey();

            Assert.Equal("Close the siege engines first.", Spoken.Last());
            Assert.Equal(1, _modalHost.Taken);
        }

        /// <summary>The game leaves the map with a choice open: nothing of the list is left behind the mod.</summary>
        [Fact]
        public void At_the_end_the_sieges_engines_close_with_the_choice_that_is_open()
        {
            FakeMapSiege view = OnTheMenusRowForTheEngines();
            Tap(Key.Space);
            Tap(Key.Down);
            Tap(Key.Down);
            Tap(Key.Space);
            Assert.True(view.ProductionController.IsEnabled);

            Root.CloseScreens();

            Assert.False(_modalHost.IsHeld);
            Assert.False(view.ProductionController.IsEnabled);
        }

        // ---- from a menu to the map's keys (rounds 158 and 159) ----

        private const string SiegesReason = "You cannot perform this action while you are in a siege.";

        /// <summary>The first option of a siege's menu, after the game has run for a while: whether a key can be kept from it is known by then.</summary>
        private void OnAnOptionOfASiegeAfterAWhile()
        {
            Root.BeforeInitialScreen();
            for (int frame = 0; frame < 20; frame++)
            {
                NextFrame();
            }

            OnTheFirstOptionOfASiege(isEnabled: false);
        }

        /// <summary>
        /// The key for the turn, held with Ctrl, as it goes in the game: the game looks for its own
        /// keys before the mod's turn comes. Whether it saw this one, and what the mod said at it.
        /// </summary>
        private (bool TheGameSawIt, string[] Said) TurnKey(Key key = Key.M)
        {
            int before = Spoken.Count;
            _input.Hold(Key.LeftControl);
            _input.Press(key);
            _clock.Advance(TimeSpan.FromSeconds(1));
            _filter.Frame();
            bool sees = _filter.Judge?.Tell(key, keyboardSays: true) ?? true;
            Root.Tick(Frame);
            _input.ReleaseAll();
            _input.Press();
            NextFrame();
            return (sees, Spoken.Skip(before).ToArray());
        }

        private const string TurnedInASiege =
            "Map. The brackets, M and Period read the map around you. Space pauses or runs time. Ctrl plus M returns to the menu.";

        /// <summary>Each press says its one line: the map's own M, which repeats the destination, does not answer it as well.</summary>
        [Fact]
        public void In_a_siege_Ctrl_plus_M_turns_to_the_maps_keys_and_back()
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            _travel.MapActionRefusalText = SiegesReason;
            OnAnOptionOfASiegeAfterAWhile();
            Assert.Contains(Spoken, line => line.Contains("1 pauses time, 2 and 3 run it. Ctrl plus M turns to the map."));
            Assert.False(TheGameSees(Key.Space));

            Assert.Equal(new[] { TurnedInASiege }, TurnKey().Said);

            Tap(Key.CloseBraces);
            Assert.Equal("Poros, north, about 2 hours away, 1 of 1.", Spoken.Last());
            foreach (Key moves in new[] { Key.G, Key.Home })
            {
                Tap(Key.M);
                Tap(moves);
                Assert.Equal(SiegesReason, Spoken.Last());
            }

            Tap(Key.Down);
            Assert.Equal("On the map. Ctrl plus M returns to the menu.", Spoken.Last());

            // Space is the game's time key there, and the mod says what it did.
            Assert.True(TheGameSees(Key.Space));
            Assert.Equal(new[] { "Paused." }, SpokenAfterSpaceInTheSiege());

            Assert.StartsWith("Lead an assault, disabled", Assert.Single(TurnKey().Said), StringComparison.Ordinal);
            NextFrame();
            Assert.False(TheGameSees(Key.Space));
            Assert.True(TheGameSees(Key.Tab));
            Assert.Empty(_travel.TravelRequests);
        }

        /// <summary>
        /// The game reads M nowhere there (round 162): so the turn is there without a filter in
        /// front of the game's keys, also where the player switched it off. F5 is the game's quick
        /// save, in a menu too and whatever is held (MapScreen.AfterTick, read from the game's code,
        /// v1.5.7). Where the player gave the turn that key, one press would turn to the map and
        /// save the game: so nothing of the turn is there then.
        /// </summary>
        [Theory]
        [InlineData("the filter cannot be put in", Key.M, true)]
        [InlineData("the filter cannot be put in", Key.F5, false)]
        [InlineData("the combat mode is switched off", Key.M, true)]
        [InlineData("the combat mode is switched off", Key.F5, false)]
        public void Where_no_key_can_be_kept_from_the_game_the_turn_is_there_only_on_a_key_that_the_game_does_not_read(
            string why, Key key, bool isThere)
        {
            _keys = $"Map.TurnToTheMap=Ctrl+{key}\r\n";
            if (why == "the filter cannot be put in")
            {
                _filter.CannotBePutIn = true;
            }
            else
            {
                _file.Set(ModSettings.CombatModeKey, "false");
            }

            OnAnOptionOfASiegeAfterAWhile();
            Assert.Contains(Spoken, line => line.Contains("1 pauses time, 2 and 3 run it."));
            Assert.Equal(isThere, Spoken.Any(line => line.Contains("turns to the map")));

            (bool theGameSawIt, string[] said) = TurnKey(key);
            Assert.True(theGameSawIt);
            Assert.Equal(isThere ? new[] { TurnedInASiege } : Array.Empty<string>(), said);
            Assert.Equal(isThere ? MapKeysReach.TurnedTo : MapKeysReach.Nothing, Root.Coordinator.MapKeysReach);
        }

        /// <summary>
        /// Round 159, the owner's own example: in a town's first menu, which does not wait, they
        /// hear who is near before they leave the town. Time stands still there: the game takes no
        /// time key, and moves neither the party nor the camera, and each of those keys says so.
        /// </summary>
        [Fact]
        public void In_a_towns_first_menu_Ctrl_plus_M_turns_to_the_map_and_time_stands_still_there()
        {
            _travel.Destinations.Add(new MapDestination("sagora", "Sagora", 0f, 20f, MapDestinationCategories.Towns));
            Root.BeforeInitialScreen();
            for (int frame = 0; frame < 20; frame++)
            {
                NextFrame();
            }

            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());
            NextFrame();
            Assert.Equal(
                "Town Center. You have arrived. Up and down browse options, Space selects. Ctrl plus M turns to the map. Tab chooses Leave.",
                Spoken.Last());

            Assert.Equal(
                new[] { "Map. The brackets, M and Period read the map around you. Time stands still. Ctrl plus M returns to the menu." },
                TurnKey().Said);

            Tap(Key.CloseBraces);
            Assert.Equal("Sagora, north, about 2 hours away, 1 of 1.", Spoken.Last());
            foreach (Key takesTime in new[] { Key.Space, Key.D1, Key.D2, Key.D3 })
            {
                Tap(Key.M);
                Tap(takesTime);
                Assert.Equal("Time stands still in this menu.", Spoken.Last());
            }

            foreach (Key moves in new[] { Key.G, Key.Home })
            {
                Tap(Key.M);
                Tap(moves);
                Assert.Equal("Not while a menu is open.", Spoken.Last());
            }

            Tap(Key.M);
            _input.Hold(Key.LeftShift);
            Tap(Key.G);
            _input.ReleaseAll();
            Assert.Equal("Not while a menu is open.", Spoken.Last());
            Assert.Empty(_travel.TravelRequests);

            Assert.Equal(new[] { "Town Center." }, TurnKey().Said);
            Assert.True(TheGameSees(Key.Tab));
        }

        /// <summary>
        /// The game stops asking the filter for its keys, as after a fault. Where it reads the key
        /// for the way back too, a press would act twice from then on: so the menu's own keys are
        /// back at once. With Ctrl plus M the player stays where they are.
        /// </summary>
        [Theory]
        [InlineData(Key.M)]
        [InlineData(Key.F5)]
        public void Where_the_keys_can_be_kept_no_longer_the_player_is_back_at_the_menu_if_the_game_reads_the_turns_key(Key key)
        {
            _keys = $"Map.TurnToTheMap=Ctrl+{key}\r\n";
            OnAnOptionOfASiegeAfterAWhile();
            Assert.False(TurnKey(key).TheGameSawIt);
            Assert.Equal(MapKeysReach.TurnedTo, Root.Coordinator.MapKeysReach);
            int before = Spoken.Count;

            for (int frame = 0; frame < 40; frame++)
            {
                _clock.Advance(TimeSpan.FromSeconds(1));
                Root.Tick(Frame);
            }

            if (key == Key.M)
            {
                Assert.Equal(before, Spoken.Count);
                Assert.Equal(MapKeysReach.TurnedTo, Root.Coordinator.MapKeysReach);
                return;
            }

            Assert.Equal(MapKeysReach.Nothing, Root.Coordinator.MapKeysReach);
            Assert.Contains(
                "The map's keys are off: the turn has no key that the mod alone would act on.", Logged(LogLevel.Info));
            Assert.StartsWith("You are besieging Vostrum.", Spoken.Last(), StringComparison.Ordinal);
        }

        /// <summary>The owner's answer to Q100: in the camp of a siege the player hears who comes, on an option of its menu as on the map that they turned to.</summary>
        [Fact]
        public void In_a_menu_that_waits_who_comes_into_sight_is_said_on_its_options_and_on_the_map_behind_it()
        {
            OnTheCampaignMap();
            OnTheFirstOptionOfASiege(isEnabled: false);
            Wait(1.5f);

            ComesIntoSight("derthert", "Derthert's Army", PartyType.Enemy);
            Wait(1.5f);
            Assert.Equal("Hostile Derthert's Army in sight.", Spoken.Last());

            TurnKey();
            ComesIntoSight("looters_1", "Looters", PartyType.Enemy);
            Wait(1.5f);
            Assert.Equal("Hostile Looters in sight.", Spoken.Last());
            Assert.Equal(2, Spoken.Count(line => line.Contains("in sight")));
        }

        /// <summary>As on the open map. The list is a screen of its own, so the player is at the menu once it closes.</summary>
        [Fact]
        public void On_the_map_that_the_player_turned_to_Slash_opens_the_notices_and_their_close_names_the_menu()
        {
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            OnAnOptionOfASiegeAfterAWhile();
            TurnKey();

            Tap(Key.Slash);
            Assert.True(_modalHost.IsHeld);
            Assert.StartsWith("Notices. 1 notice. Up and Down browse.", Spoken.Last(), StringComparison.Ordinal);

            Tap(Key.Escape);
            NextFrame();
            Assert.False(_modalHost.IsHeld);
            Assert.StartsWith("You are besieging Vostrum.", Spoken.Last(), StringComparison.Ordinal);
            Assert.Equal(MapKeysReach.Nothing, Root.Coordinator.MapKeysReach);
        }

        // ---- the settings ----

        [Fact]
        public void Settings_that_cannot_be_read_start_the_mod_with_its_defaults_and_say_so()
        {
            _file.Set(ModSettings.EnableAchievementsKey, "true");
            _unreadable = new IOException("planted");

            Assert.False(Root.SettingsAtStart.EnableAchievements);
            Assert.Contains(Logged(LogLevel.Error), line => line.StartsWith(
                "settings.txt could not be read; the mod starts with its defaults, and the file is left as it is.", StringComparison.Ordinal));
        }

        // ---- keys.txt (round 153) ----

        [Fact]
        public void The_keys_in_keys_txt_hold_from_the_start_and_the_log_names_them()
        {
            _keys = "Scene.TurnToPath=none\r\nScene.NextTarget=F10\r\n";

            Assert.Equal("F10", string.Join(", ", Root.Bindings.Of(SceneActions.NextTarget.Slots[0])));
            Assert.Contains("keys.txt: Scene.NextTarget=F10, Scene.TurnToPath=none.", Logged(LogLevel.Info));
        }

        [Fact]
        public void A_line_of_keys_txt_that_cannot_be_used_is_logged_and_said_once_after_ready()
        {
            _keys = "Scene.NextTarget=F11\r\nScene.TurnToPath=F10\r\n";

            Root.BeforeInitialScreen();
            Root.BeforeInitialScreen();

            Assert.Equal(1, Spoken.Count(line => line == "keys.txt has a line the mod cannot use; the log names it."));
            Assert.True(Spoken.IndexOf("Bannerlord Access ready.") < Spoken.IndexOf("keys.txt has a line the mod cannot use; the log names it."));
            Assert.Contains(
                "keys.txt, line 1, Scene.NextTarget=F11: the mod never keeps F11 from the game; the line is passed over.", Logged(LogLevel.Warning));
            Assert.Equal("F10", string.Join(", ", Root.Bindings.Of(SceneActions.TurnToPath.Slots[0])));
            Assert.Equal("Scene.NextTarget=F11\r\nScene.TurnToPath=F10\r\n", _keys);
        }

        [Fact]
        public void Keys_txt_that_cannot_be_read_leaves_every_key_its_default_and_says_so()
        {
            _keys = "Scene.NextTarget=F10\r\n";
            _keysUnreadable = new IOException("planted");

            Root.BeforeInitialScreen();

            Assert.Equal(0, Root.Bindings.Choices.Count);
            Assert.Contains("keys.txt could not be read; every key has its default.", Spoken);
            Assert.Contains(Logged(LogLevel.Error), line => line.StartsWith(
                "keys.txt could not be read; every key has its default, and the file is left as it is.", StringComparison.Ordinal));
        }

        [Fact]
        public void Without_keys_txt_nothing_is_said_of_it()
        {
            Root.BeforeInitialScreen();

            Assert.DoesNotContain(Spoken, line => line.StartsWith("keys.txt", StringComparison.Ordinal));
            Assert.Null(_keys);
        }

        [Fact]
        public void A_key_chosen_on_the_Controls_tab_is_written_into_keys_txt()
        {
            Root.BeforeInitialScreen();
            OpenTheControlsTabAt("Next target");

            Tap(Key.Enter);
            Tap(Key.F10);

            Assert.Equal("Next target: F10.", Spoken.Last());
            Assert.Contains("Scene.NextTarget=F10", _keys);
        }

        /// <summary>Round 153: where a chosen key is one the game reads, the Controls tab names the game's action as the game's own options do.</summary>
        [Fact]
        public void A_key_the_game_reads_is_named_on_the_Controls_tab_in_the_games_words()
        {
            _gameKeys.Names[GameKeyId.DropWeapon] = "Let the weapon fall"; // no name the game's code could give
            Root.BeforeInitialScreen();
            OpenTheControlsTabAt("Next target");

            Tap(Key.Enter);
            Tap(Key.G);

            Assert.StartsWith("G is the game's in a scene, for Let the weapon fall. ", Spoken.Last(), StringComparison.Ordinal);
        }

        /// <summary>The options screen opened, its Controls tab turned to, and Down until the row that begins with these words is read.</summary>
        private void OpenTheControlsTabAt(string rowBegins)
        {
            PressTheOptionsKey();
            _input.ReleaseAll();
            _input.Press();
            NextFrame();
            for (int presses = 0; !Spoken.Last().StartsWith("Controls tab", StringComparison.Ordinal); presses++)
            {
                Assert.True(presses < 5, "No Controls tab. The last line: " + Spoken.Last());
                Tap(Key.Tab);
            }

            for (int presses = 0; !Spoken.Last().StartsWith(rowBegins, StringComparison.Ordinal); presses++)
            {
                Assert.True(presses < 80, "No row of " + rowBegins + ". The last line: " + Spoken.Last());
                Tap(Key.Down);
            }
        }

        [Fact]
        public void The_settings_at_the_start_are_what_the_file_says()
        {
            _file.Set(ModSettings.EnableAchievementsKey, "true");

            Assert.True(Root.SettingsAtStart.EnableAchievements);
        }

        [Fact]
        public void A_sound_rendering_that_is_not_the_default_is_named_and_handed_to_the_device()
        {
            _file.Set(ModSettings.SoundRenderingKey, SoundRendering.Stereo);

            _ = Root;

            Assert.Equal(new[] { SoundRendering.Stereo }, _renderings);
            Assert.Contains("Sound rendering: Stereo (SoundRendering in settings.txt).", Logged(LogLevel.Info));
        }

        [Fact]
        public void The_default_rendering_goes_to_the_device_unnamed()
        {
            _ = Root;

            Assert.Equal(new[] { SoundRendering.Library }, _renderings);
            Assert.DoesNotContain(Logged(LogLevel.Info), line => line.StartsWith("Sound rendering:", StringComparison.Ordinal));
        }

        [Fact]
        public void The_beacons_switch_reaches_the_beacon()
        {
            Assert.False(Root.PathBeacon.IsOn);

            Root.Settings.Set(ModOptions.PathBeacon, "true");

            Assert.True(Root.PathBeacon.IsOn);
        }

        [Fact]
        public void The_beacons_sounds_reach_the_beacon()
        {
            _ = Root;

            Root.Settings.Set(ModOptions.BeaconBehindSound, CueSounds.ChimeName);

            Assert.Contains("Path beacon sounds: Tick on course, Tick off course, Chime behind.", Logged(LogLevel.Info));
        }

        [Fact]
        public void A_sweep_sound_reaches_the_sweep()
        {
            KeyValuePair<ModOption, SweepKind> hostile = ModOptions.SweepSounds.First(sound => sound.Value == SweepKind.Hostile);
            string cue = new[] { CueSounds.ChimeName, CueSounds.CooName }.First(name => name != hostile.Key.DefaultValue);
            _ = Root;

            Root.Settings.Set(hostile.Key, cue);

            Assert.Contains(Logged(LogLevel.Info), line =>
                line.StartsWith("Sweep sound for ", StringComparison.Ordinal) && line.EndsWith(": " + cue + ".", StringComparison.Ordinal));
        }

        [Fact]
        public void A_sweep_sound_is_the_sound_of_that_kinds_pulse_too()
        {
            KeyValuePair<ModOption, SweepKind> hostile = ModOptions.SweepSounds.First(sound => sound.Value == SweepKind.Hostile);
            _ = Root;

            Root.Settings.Set(hostile.Key, CueSounds.ChimeName);

            Assert.Contains("Pulse sound for hostile: Chime.", Logged(LogLevel.Info));
        }

        [Fact]
        public void A_sweep_sound_from_the_file_is_the_sound_of_that_kinds_pulse_from_the_start()
        {
            _file.Set(ModSettings.SweepNeutralSoundKey, CueSounds.TickName);

            _ = Root;

            Assert.Contains("Pulse sound for neutral: Tick.", Logged(LogLevel.Info));
        }

        [Fact]
        public void Pulses_are_off_until_their_switch_reaches_them()
        {
            Assert.False(Root.Pulses.IsOn);
            Assert.DoesNotContain(Logged(LogLevel.Info), line => line.StartsWith("Pulses", StringComparison.Ordinal));

            Root.Settings.Set(ModOptions.Pulses, "true");

            Assert.True(Root.Pulses.IsOn);
            Assert.Contains("Pulses on (from the options).", Logged(LogLevel.Info));

            Root.Settings.Set(ModOptions.Pulses, "false");

            Assert.False(Root.Pulses.IsOn);
        }

        [Fact]
        public void The_mods_pulses_keep_the_calm_pace_for_people_who_are_no_enemies()
        {
            // Round 145, the owner's word. Until then everyone went by the distance.
            Assert.True(Root.Pulses.Pace.KeepsOnePace(SweepKind.Friendly));
            Assert.True(Root.Pulses.Pace.KeepsOnePace(SweepKind.Neutral));
            Assert.False(Root.Pulses.Pace.KeepsOnePace(SweepKind.Hostile));

            // With nothing in the file its length is the mod's own.
            Assert.Equal(PaceOfSomeone(PulsePace.Calm), PaceOfSomeone(Root.Pulses.Pace));
        }

        /// <summary>From one sound to the next for one person who is no enemy, at a pace.</summary>
        private static double PaceOfSomeone(PulsePace pace) => pace.SecondsFor(SweepKind.Neutral, 0.3);

        [Fact]
        public void The_calm_pace_of_pulses_is_set_from_the_file_and_follows_a_change_at_once()
        {
            // Round 146: the options screen's row for it.
            _file.Set(ModSettings.PulsesCalmSecondsKey, "2");

            Assert.Equal(2.0, PaceOfSomeone(Root.Pulses.Pace));

            Root.Settings.Set(ModOptions.PulsesCalmPace, "1");

            Assert.Equal(1.0, PaceOfSomeone(Root.Pulses.Pace));
            Assert.True(Root.Pulses.Pace.KeepsOnePace(SweepKind.Friendly));
            Assert.Equal(0.3, Root.Pulses.Pace.SecondsFor(SweepKind.Hostile, 0.3)); // an enemy's pace is not the row's

            Root.Settings.Set(ModOptions.PulsesCalmPace, "1.5");

            Assert.Equal(1.5, PaceOfSomeone(Root.Pulses.Pace));
        }

        [Theory]
        [InlineData("2", "Pulses keep a calm pace of 2 seconds (PulsesCalmSeconds in settings.txt).")]
        [InlineData("1", "Pulses keep a calm pace of 1 second (PulsesCalmSeconds in settings.txt).")]
        public void A_calm_pace_of_the_file_that_is_not_the_mods_own_is_said_in_the_log_at_the_start(string stored, string line)
        {
            // A session's log has to say at which pace it was heard: the owner judges the pace by ear.
            _file.Set(ModSettings.PulsesCalmSecondsKey, stored);

            _ = Root;

            Assert.Contains(line, Logged(LogLevel.Info));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("1.5")]
        public void The_mods_own_calm_pace_needs_no_line_at_the_start(string? stored)
        {
            if (stored != null)
            {
                _file.Set(ModSettings.PulsesCalmSecondsKey, stored);
            }

            _ = Root;

            Assert.DoesNotContain(Logged(LogLevel.Info), logged => logged.Contains("calm pace"));
        }

        [Fact]
        public void Pulses_that_are_on_in_the_file_start_on_and_the_log_says_so_and_nothing_is_opened_for_them()
        {
            _file.Set(ModSettings.PulsesKey, "true");

            Assert.True(Root.Pulses.IsOn);
            Assert.Contains("Pulses are on (Pulses in settings.txt).", Logged(LogLevel.Info));
            Assert.Equal(0, _device.OpenCalls);
        }

        [Fact]
        public void Pulses_whose_sound_output_does_not_open_are_switched_off_in_the_settings_too()
        {
            _file.Set(ModSettings.PulsesKey, "true");
            _device.FailureOnOpen = "planted";
            Assert.True(Root.Pulses.IsOn);

            Root.Pulses.EnsureOutput(); // what a scene does in its first frame
            NextFrame();

            Assert.False(Root.Pulses.IsOn);
            Assert.False(Root.Settings.IsOn(ModOptions.Pulses));
            Assert.Equal("false", _file.Get(ModSettings.PulsesKey));
            Assert.Contains("Pulses off: the sound output did not open.", Logged(LogLevel.Warning));
        }

        // ---- the sound output at the main menu (round 145) ----

        private const string OpenedAtTheMenu =
            "The sound output is opened at the main menu, for the sound cues that are on (SoundOutputAtMainMenu in settings.txt).";

        /// <summary>The game shows its main menu, speech is ready, and one frame has passed there.</summary>
        private void ArriveAtTheMainMenu()
        {
            Root.BeforeInitialScreen();
            _location.IsAtMainMenu = true;
            NextFrame();
        }

        /// <summary>
        /// The owner's word in round 145: the mechanism is built and left inactive, until
        /// it is understood why an opening in the first scene is slow.
        /// </summary>
        [Fact]
        public void At_the_main_menu_nothing_is_opened_for_the_cues_that_are_on_unless_the_file_asks_for_it()
        {
            _file.Set(ModSettings.PulsesKey, "true");
            _file.Set(ModSettings.PathBeaconKey, "true");

            ArriveAtTheMainMenu();
            NextFrame();

            Assert.Equal(0, _device.OpenCalls);
            Assert.DoesNotContain(OpenedAtTheMenu, Logged(LogLevel.Info));
        }

        [Theory]
        [InlineData(ModSettings.PulsesKey)]
        [InlineData(ModSettings.PathBeaconKey)]
        public void Asked_for_in_the_file_the_output_is_opened_at_the_main_menu_for_a_cue_that_is_on(string cue)
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(cue, "true");

            ArriveAtTheMainMenu();

            Assert.Equal(1, _device.OpenCalls);
            Assert.Single(Logged(LogLevel.Info), line => line == OpenedAtTheMenu);
        }

        [Fact]
        public void Asked_for_in_the_file_it_is_opened_once_for_both_cues_and_said_once()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PulsesKey, "true");
            _file.Set(ModSettings.PathBeaconKey, "true");

            ArriveAtTheMainMenu();
            NextFrame();
            NextFrame();

            Assert.Equal(1, _device.OpenCalls);
            Assert.True(_device.IsOpen);
            Assert.Single(Logged(LogLevel.Info), line => line == OpenedAtTheMenu);
        }

        /// <summary>The line says what comes: it is in the log before the device is asked, and so before whatever the opening writes.</summary>
        [Fact]
        public void At_the_main_menu_the_log_says_that_the_output_is_opened_before_it_is()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PulsesKey, "true");
            _device.ThrowOnOpen = new InvalidOperationException("planted");

            ArriveAtTheMainMenu();

            List<string> lines = _sink.Entries.Select(entry => entry.Message).ToList();
            int asked = lines.FindIndex(line => line.StartsWith("Opening the sound device threw.", StringComparison.Ordinal));
            Assert.InRange(lines.IndexOf(OpenedAtTheMenu), 0, asked - 1);
        }

        /// <summary>Nothing is loaded until the player switches a cue on: the file's wish alone opens nothing.</summary>
        [Fact]
        public void Asked_for_in_the_file_nothing_is_opened_while_no_cue_is_on()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");

            ArriveAtTheMainMenu();

            Assert.Equal(0, _device.OpenCalls);
            Assert.DoesNotContain(OpenedAtTheMenu, Logged(LogLevel.Info));
        }

        // ---- a key a player chose, while they type (round 153) ----

        [Fact]
        public void While_a_text_field_of_the_games_has_the_keyboard_a_key_chosen_without_Ctrl_is_typed_and_acts_once_it_is_gone()
        {
            Root.BeforeInitialScreen();
            Root.Bindings.Choose(KeyChoices.None.With(AnywhereActions.SoundCheck.Slots[0], Key.F10));
            _caret.Field = new CaretState("Rhagaea", 3);

            _input.Press(Key.F10);
            NextFrame();
            _input.Press();
            NextFrame();

            Assert.Equal(0, _device.OpenCalls);

            _caret.Field = null;
            _input.Press(Key.F10);
            NextFrame();

            Assert.Equal(1, _device.OpenCalls);
        }

        // ---- the game's keys as the main menu comes up (round 153) ----

        [Fact]
        public void As_the_main_menu_comes_up_the_log_reads_one_of_the_games_keys_and_where_the_mods_keys_meet_the_games()
        {
            _gameKeys.Keys[GameKeyCheck.Sample] = Key.G;
            _gameKeys.Names[GameKeyCheck.Sample] = "Let the weapon fall"; // no name the game's code could give

            ArriveAtTheMainMenu();
            NextFrame();

            Assert.Single(Logged(LogLevel.Debug), line => line.StartsWith(GameKeyCheck.ReadLine, StringComparison.Ordinal));
            Assert.Contains($"The game's keys are read: {GameKeyCheck.Sample} is on G; the game's texts name it \"Let the weapon fall\".", Logged(LogLevel.Debug));
            Assert.Single(Logged(LogLevel.Debug), line => line == GameKeyClashes.Opening + " none.");
        }

        /// <summary>Round 164: which keys are said with another word than the manual's, by the keyboard's layout. The start sets the layout and no test does, and the line says that.</summary>
        [Fact]
        public void As_the_main_menu_comes_up_the_log_says_which_keys_the_players_keyboard_names_otherwise()
        {
            ArriveAtTheMainMenu();
            NextFrame();

            Assert.Single(Logged(LogLevel.Debug), line => line == KeyNames.NoLayout);
        }

        [Fact]
        public void At_the_main_menu_the_games_keys_are_read_as_it_comes_up_and_not_in_every_frame()
        {
            ArriveAtTheMainMenu();
            int reads = _gameKeys.Reads;

            NextFrame();
            NextFrame();

            Assert.True(reads > 0);
            Assert.Equal(reads, _gameKeys.Reads);
        }

        [Fact]
        public void A_key_of_the_games_moved_onto_one_of_the_mods_is_in_the_log_when_the_main_menu_comes_up_again()
        {
            ArriveAtTheMainMenu();
            _location.IsAtMainMenu = false;
            NextFrame();
            _gameKeys.Keys[GameKeyId.Cheer] = Key.M;

            _location.IsAtMainMenu = true;
            NextFrame();

            Assert.Contains(
                Logged(LogLevel.Debug),
                line => line.StartsWith(GameKeyClashes.Opening + " Scene.", StringComparison.Ordinal) && line.Contains("CombatHotKeyCategory Cheer in Scene"));
        }

        [Fact]
        public void Away_from_the_main_menu_the_files_wish_opens_nothing()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PulsesKey, "true");

            Root.BeforeInitialScreen();
            _location.IsAtMainMenu = false;
            NextFrame();

            Assert.Equal(0, _device.OpenCalls);
            Assert.DoesNotContain(OpenedAtTheMenu, Logged(LogLevel.Info));
        }

        [Fact]
        public void While_the_main_menu_still_loads_nothing_is_opened_and_it_is_once_the_load_is_over()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PulsesKey, "true");
            _screens.IsLoading = true;

            ArriveAtTheMainMenu();

            Assert.Equal(0, _device.OpenCalls);
            Assert.DoesNotContain(OpenedAtTheMenu, Logged(LogLevel.Info));

            _screens.IsLoading = false;
            NextFrame();

            Assert.Equal(1, _device.OpenCalls);
            Assert.Single(Logged(LogLevel.Info), line => line == OpenedAtTheMenu);
        }

        [Fact]
        public void Before_speech_is_ready_nothing_is_opened()
        {
            // A device that does not open is said aloud, and that needs speech.
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PulsesKey, "true");

            _location.IsAtMainMenu = true;
            NextFrame();

            Assert.Equal(0, _device.OpenCalls);
            Assert.DoesNotContain(OpenedAtTheMenu, Logged(LogLevel.Info));
        }

        [Fact]
        public void An_output_that_does_not_open_at_the_main_menu_switches_the_cue_off_and_is_not_asked_for_again()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PulsesKey, "true");
            _device.FailureOnOpen = "planted";

            ArriveAtTheMainMenu();
            NextFrame();
            NextFrame();

            Assert.Equal(1, _device.OpenCalls);
            Assert.False(Root.Pulses.IsOn);
            Assert.Contains("Pulses off: the sound output did not open.", Logged(LogLevel.Warning));
        }

        [Fact]
        public void Each_kind_of_pulses_starts_as_the_file_has_it_and_follows_its_switch()
        {
            _file.Set(ModSettings.PulsesThingsKey, "true");
            _file.Set(ModSettings.PulsesFriendlyKey, "false");

            Assert.True(Root.Pulses.IsOnFor(SweepKind.Thing));
            Assert.False(Root.Pulses.IsOnFor(SweepKind.Friendly));
            Assert.True(Root.Pulses.IsOnFor(SweepKind.Hostile));
            Assert.True(Root.Pulses.IsOnFor(SweepKind.Neutral));

            ModOption neutral = ModOptions.PulseKinds.First(kind => kind.Value == SweepKind.Neutral).Key;
            Root.Settings.Set(neutral, "false");

            Assert.False(Root.Pulses.IsOnFor(SweepKind.Neutral));
            Assert.True(Root.Pulses.IsOnFor(SweepKind.Hostile));

            Root.Settings.Set(neutral, "true");

            Assert.True(Root.Pulses.IsOnFor(SweepKind.Neutral));
        }

        [Fact]
        public void With_nothing_in_the_file_the_people_pulse_and_things_do_not()
        {
            Assert.True(Root.Pulses.IsOnFor(SweepKind.Hostile));
            Assert.True(Root.Pulses.IsOnFor(SweepKind.Friendly));
            Assert.True(Root.Pulses.IsOnFor(SweepKind.Neutral));
            Assert.False(Root.Pulses.IsOnFor(SweepKind.Thing));
        }

        [Fact]
        public void Whether_a_sweep_leaves_the_beacon_on_follows_its_setting()
        {
            bool before = Root.Sweep.LeavesGuidanceOn;

            Root.Settings.Set(ModOptions.BeaconDuringSweep, before ? "false" : "true");

            Assert.Equal(!before, Root.Sweep.LeavesGuidanceOn);
        }

        [Fact]
        public void The_arrow_turn_is_set_from_the_file_and_follows_a_change()
        {
            _file.Set(ModSettings.ArrowTurnStepKey, "30");

            Assert.Equal(30.0, Root.ArrowTurn.StepRadians * 180.0 / Math.PI, 3);

            Root.Settings.Set(ModOptions.ArrowTurnStep, "45");

            Assert.Equal(45.0, Root.ArrowTurn.StepRadians * 180.0 / Math.PI, 3);
        }

        // ---- the game's message log ----

        [Fact]
        public void A_message_is_spoken_in_its_turn_and_interrupts_nothing()
        {
            Root.BeforeInitialScreen();

            Root.OnMessage("Your relation with the town rose.");

            Assert.Contains(_speech.Spoken, line => line.Text == "Your relation with the town rose." && !line.Interrupt);
        }

        /// <summary>
        /// Round 162: what the game says of a press, in its message log or with a notice on its map,
        /// is heard whole, and what the mod says of it comes behind. A notice of a proposal was cut
        /// off 35 milliseconds after it began.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void What_the_game_says_about_a_press_is_not_cut_off_by_the_mods_answer(bool asANotice)
        {
            OpenTheShortList(goDown: 2);
            var army = (FakeArmyOverlay)_army.OnTheMap!;
            army.LedByThePlayer();
            army.AsItIsTaken = _ =>
            {
                if (asANotice)
                {
                    Root.OnMapNotice(new MapNotice("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived."), fromALoad: false);
                }
                else
                {
                    Root.OnMessage("Derthert's Party has left Ira's Army.");
                }
            };
            Tap(Key.Space);
            Tap(Key.Home);
            for (int row = 0; row < 5; row++)
            {
                Tap(Key.Down);
            }

            Tap(Key.Space);
            Assert.EndsWith("Dismiss from Army, 6 of 10", Spoken.Last(), StringComparison.Ordinal);
            int before = _speech.Spoken.Count;
            int cutOff = _speech.SilenceCalls;

            Tap(Key.Space);

            List<(string Text, bool Interrupt)> said = _speech.Spoken.Skip(before).ToList();
            Assert.Equal(cutOff + 1, _speech.SilenceCalls);
            Assert.Equal(2, said.Count);
            Assert.Equal((asANotice ? "Peace Offer. A courier has arrived." : "Derthert's Party has left Ira's Army.", false), said[0]);
            Assert.False(said[1].Interrupt, said[1].Text);
        }

        [Fact]
        public void The_fleet_keys_refusal_is_left_unspoken_in_a_scene_and_spoken_on_the_map()
        {
            Root.BeforeInitialScreen();

            _location.IsInScene = true;
            Root.OnMessage(FleetRefusal);

            Assert.DoesNotContain(FleetRefusal, Spoken);

            _location.IsInScene = false;
            Root.OnMessage(FleetRefusal);

            Assert.Contains(FleetRefusal, Spoken);
        }

        [Fact]
        public void The_setting_brings_the_fleet_keys_refusal_back_from_the_start()
        {
            _file.Set(ModSettings.SpeakFleetRefusalInScenesKey, "true");
            _location.IsInScene = true;
            Root.BeforeInitialScreen();

            Root.OnMessage(FleetRefusal);

            Assert.Contains(FleetRefusal, Spoken);
        }

        [Fact]
        public void The_setting_brings_the_fleet_keys_refusal_back_when_it_changes()
        {
            _location.IsInScene = true;
            Root.BeforeInitialScreen();

            Root.Settings.Set(ModOptions.FleetRefusalInScenes, "true");
            Root.OnMessage(FleetRefusal);

            Assert.Contains(FleetRefusal, Spoken);
        }

        // ---- the notices of the campaign map ----

        [Fact]
        public void A_notice_of_the_map_is_in_the_log_with_its_kind_its_title_and_its_text()
        {
            Root.OnMapNotice(new MapNotice("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived."), fromALoad: false);
            Root.OnMapNotice(new MapNotice("RansomOfferMapNotification", "Ransom Offer", "A courier waits."), fromALoad: true);

            Assert.Equal(
                new[]
                {
                    "Map notice [PeaceOfferMapNotification]: Peace Offer. A courier has arrived.",
                    "Map notice, put up again by the load [RansomOfferMapNotification]: Ransom Offer. A courier waits.",
                },
                Logged(LogLevel.Info).Where(line => line.StartsWith("Map notice", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_notice_of_the_map_is_spoken_in_its_turn_and_interrupts_nothing()
        {
            Root.BeforeInitialScreen();

            Root.OnMapNotice(new MapNotice("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived."), fromALoad: false);

            Assert.Contains(_speech.Spoken, line => line.Text == "Peace Offer. A courier has arrived." && !line.Interrupt);
        }

        /// <summary>The map makes its picture on the same event, after the mod.</summary>
        [Fact]
        public void A_notice_that_fails_in_the_mod_does_not_stop_the_games_own()
        {
            Root.OnMapNotice(null!, fromALoad: false);

            Assert.Contains(Logged(LogLevel.Error), line => line.StartsWith("The narration of a map notice failed.", StringComparison.Ordinal));
        }

        /// <summary>The player's own key in the line, as the map's first line has it: both come after a load.</summary>
        [Fact]
        public void After_a_load_the_maps_first_line_is_followed_by_how_many_notices_stand()
        {
            _onTheMap.Add("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived.");
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            Root.Bindings.Choose(KeyChoices.None.With(MapActions.Notices.Slots[0], Key.N));
            Root.BeforeInitialScreen();

            Root.MapScreenPushed();
            NextFrame();

            Assert.StartsWith("Campaign map. ", Spoken[Spoken.Count - 2]);
            Assert.Equal("2 notices. N opens them.", Spoken.Last());
            Assert.False(_speech.Spoken.Last().Interrupt);
            NextFrame();
            Assert.Equal(1, Spoken.Count(line => line == "2 notices. N opens them."));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Without_a_notice_the_maps_first_line_stands_alone(bool theyCanBeRead)
        {
            _onTheMap.CanBeRead = theyCanBeRead;
            Root.BeforeInitialScreen();

            Root.MapScreenPushed();
            NextFrame();

            Assert.StartsWith("Campaign map. ", Spoken.Last());
        }

        /// <summary>The list of the map's notices, open over two of them.</summary>
        private void OpenTheNotices()
        {
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _onTheMap.Add("RansomOfferMapNotification", "Ransom Offer", "A courier waits.");
            _location.IsOnCampaignMap = true;
            Root.BeforeInitialScreen();
            Tap(Key.Slash);
        }

        /// <summary>Round 162: the place of a notice reaches the map's keys, and is said as the list closes. A notice that gives none has the ground said where the camera goes.</summary>
        [Theory]
        [InlineData("castle_S5", "Sestadaim Castle. Steppe, north, about 3 hours away.")]
        [InlineData(null, "Steppe, north, about 3 hours away.")]
        public void A_notice_that_turns_the_camera_to_a_place_says_where_it_goes(string? placeId, string said)
        {
            _travel.Destinations.Add(new MapDestination("castle_S5", "Sestadaim Castle", 0f, 30f, MapDestinationCategories.Castles));
            _camera.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);
            _onTheMap.Then = () => _camera.Camera = new MapCameraPoint(0f, 32f, isLockedToParty: false, isSent: true);
            OpenTheNotices();
            _onTheMap.Add("SettlementOwnerChangedMapNotification", "New owner", "Sestadaim Castle is yours.").PlaceId = placeId;
            Tap(Key.Home);
            Tap(Key.Down);

            Tap(Key.Space);
            NextFrame();

            Assert.Equal(new[] { "New owner" }, _onTheMap.Opened);
            Assert.Equal(new[] { "Notices closed.", said }, Spoken.Skip(Spoken.Count - 2));
            Assert.False(_speech.Spoken.Last().Interrupt);
            Wait(2f);
            Assert.Equal(said, Spoken.Last());
            Assert.Single(Spoken, said);
        }

        private sealed class ASheet
        {
        }

        /// <summary>Round 162: the character sheet that a trait's notice opens begins at its traits.</summary>
        [Fact]
        public void The_notice_of_a_trait_opens_the_sheet_at_its_traits()
        {
            Root.Catalog.Register(typeof(ASheet).FullName!, new ScreenDescriptor("Character sheet")
            {
                CustomListSource = (sheet, log) => new ListSource(
                    () => 2, row => new[] { "Hero: Ira", "Traits" }[row], _ => false, _ => false, _ => { }, marksAt: row => row == 1 ? RowMarks.Heading : RowMarks.None),
            });
            OpenTheNotices();
            _onTheMap.Add("TraitChangedMapNotification", "Trait Gained", "Ira has gained a trait.");
            _onTheMap.Then = () => Root.Coordinator.OnMovieLoaded("CharacterDeveloper", new ASheet());
            Tap(Key.Home);
            Tap(Key.Down);

            Tap(Key.Space);

            Assert.Equal("Traits, heading, 2 of 2", Spoken.Last());
        }

        [Fact]
        public void On_the_map_Slash_opens_the_notices_and_Escape_gives_the_game_its_keyboard_back()
        {
            OpenTheNotices();
            Assert.True(_modalHost.IsHeld);
            Assert.Equal("Notices. 2, the newest first. Up and Down browse. Space opens a notice, U puts it away. Escape closes.", Spoken.Last());

            Tap(Key.Down);
            Assert.Equal("Ransom Offer. A courier waits. 1 of 2", Spoken.Last());

            Tap(Key.Escape);
            Assert.False(_modalHost.IsHeld);
            Assert.Equal("Notices closed.", Spoken.Last());
        }

        /// <summary>By the time the game gets its click, it has its keyboard and its time back.</summary>
        [Fact]
        public void Space_in_the_list_is_the_games_click_after_the_list_has_closed()
        {
            OpenTheNotices();
            Tap(Key.Down);
            bool? heldAsItOpened = null;
            _onTheMap.Then = () => heldAsItOpened = _modalHost.IsHeld;

            Tap(Key.Space);

            Assert.Equal(new[] { "Ransom Offer" }, _onTheMap.Opened);
            Assert.False(heldAsItOpened);
        }

        [Fact]
        public void U_in_the_list_asks_before_an_offer_is_put_away_and_the_answer_does_nothing_else()
        {
            OpenTheNotices();
            Tap(Key.Down);

            Tap(Key.U);
            Assert.Equal("Putting this away declines the offer. Enter puts it away, Escape keeps it.", Spoken.Last());
            Tap(Key.Enter);
            NextFrame();

            Assert.Equal(new[] { "Ransom Offer" }, _onTheMap.PutAwayOnes);
            Assert.Empty(_onTheMap.Opened);
            Assert.True(_modalHost.IsHeld);
            Assert.Equal("Declaration of War. War was declared. 1 of 1", Spoken.Last());
        }

        /// <summary>A menu that covers the map, with its way out.</summary>
        private static FakeGameMenuVM ATownsMenu()
        {
            var menu = new FakeGameMenuVM { TitleText = "Town Center", ContextText = "You have arrived." };
            menu.ItemList.Add(new FakeGameMenuItemVM("Leave", leaves: true));
            return menu;
        }

        private const string GameMenu = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";

        /// <summary>The screens' own table opens the list there, with the same key, and that press is not the one that closes it.</summary>
        [Fact]
        public void Under_a_menu_Slash_opens_the_notices_too_and_their_close_names_the_menu()
        {
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());
            Assert.Equal(
                "Town Center. You have arrived. Up and down browse options, Space selects. Ctrl plus M turns to the map. "
                    + "Slash opens the notices. Tab chooses Leave.",
                Spoken.Last());

            Tap(Key.Slash);
            Assert.True(_modalHost.IsHeld);
            Assert.StartsWith("Notices. 1 notice. Up and Down browse.", Spoken.Last());

            Tap(Key.Slash);
            NextFrame();
            Assert.False(_modalHost.IsHeld);
            Assert.Equal(new[] { "Notices closed.", "Town Center" }, Spoken.Skip(Spoken.Count - 2));
        }

        /// <summary>A key the player chose for the map's list is the map's: a menu still goes on to it with Slash, and the same key leads back.</summary>
        [Fact]
        public void Under_a_menu_Slash_opens_and_closes_the_notices_whatever_their_key_on_the_map_is()
        {
            Root.Bindings.Choose(KeyChoices.None.With(MapActions.Notices.Slots[0], Key.N));
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());

            Tap(Key.Slash);
            Assert.True(_modalHost.IsHeld);

            Tap(Key.Slash);
            Assert.False(_modalHost.IsHeld);
        }

        [Fact]
        public void Under_a_menu_without_notices_Slash_does_what_it_did()
        {
            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());
            Assert.Equal(
                "Town Center. You have arrived. Up and down browse options, Space selects. Ctrl plus M turns to the map. Tab chooses Leave.",
                Spoken.Last());
            int spoken = Spoken.Count;

            Tap(Key.Slash);

            Assert.False(_modalHost.IsHeld);
            Assert.Equal(spoken, Spoken.Count);
        }

        /// <summary>Captivity's wait has no row to choose, and the map's keys reach under it in part: the notices are reached there all the same.</summary>
        [Fact]
        public void In_a_wait_without_a_row_Slash_opens_the_notices()
        {
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _location.IsOnCampaignMap = true;
            ThePlayerIsTakenPrisoner();

            Tap(Key.Slash);

            Assert.True(_modalHost.IsHeld);
            Assert.StartsWith("Notices. 1 notice. Up and Down browse.", Spoken.Last());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Off_the_map_Slash_opens_no_notices(bool isInAnArmy)
        {
            OpenTheNotices();
            Tap(Key.Escape);
            _location.IsOnCampaignMap = false;
            _army.OnTheMap = isInAnArmy ? new FakeArmyOverlay() : null;

            Tap(Key.Slash);

            Assert.False(_modalHost.IsHeld);
            Assert.Equal("Notices closed.", Spoken.Last());
        }

        /// <summary>Enter closes a story notice, so the list does not come between, nor the short one of an army.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void The_notices_do_not_open_over_a_story_notice_and_say_so(bool isInAnArmy)
        {
            _army.OnTheMap = isInAnArmy ? new FakeArmyOverlay() : null;
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _location.IsOnCampaignMap = true;
            Root.BeforeInitialScreen();
            AStoryNoticeComes();

            Tap(Key.Slash);

            Assert.False(_modalHost.IsHeld);
            Assert.Equal(AStoryNoticeIsUp, Spoken.Last());
        }

        [Fact]
        public void The_options_do_not_open_over_the_notices_and_say_so()
        {
            OpenTheNotices();

            PressTheOptionsKey();

            Assert.Equal("Close the notices first.", Spoken.Last());
            Assert.Equal(1, _modalHost.Taken);
        }

        // ---- Slash in an army (round 160) ----

        private const string TheShortList = "Notices or army. Up and Down browse, Space opens. Escape closes.";

        /// <summary>The player's party is in an army, and two notices stand on the map: Slash, and then as many presses of Down.</summary>
        private void OpenTheShortList(int goDown = 0)
        {
            _army.OnTheMap = new FakeArmyOverlay();
            OpenTheNotices();
            Assert.Equal(TheShortList, Spoken.Last());
            for (int down = 0; down < goDown; down++)
            {
                Tap(Key.Down);
            }
        }

        [Fact]
        public void In_an_army_Slash_opens_a_short_list_whose_first_row_is_the_notices()
        {
            OpenTheShortList(goDown: 1);
            Assert.Equal("Notices, 2, 1 of 2", Spoken.Last());
            int before = Spoken.Count;

            Tap(Key.Space);
            NextFrame();

            Assert.Equal(
                new[] { "Notices. 2, the newest first. Up and Down browse. Space opens a notice, U puts it away. Escape closes." }, Spoken.Skip(before));
            Assert.True(_modalHost.IsHeld);
            Tap(Key.Escape);
            NextFrame();
            Assert.False(_modalHost.IsHeld);
            Assert.Equal("Notices closed.", Spoken.Last());
        }

        [Theory]
        [InlineData(Key.Slash)]
        [InlineData(Key.Escape)]
        public void Its_second_row_is_the_armys_panel_and_from_there_the_way_out_is_the_map(Key wayOut)
        {
            OpenTheShortList(goDown: 2);
            Assert.Equal("Army, 2 of 2", Spoken.Last());
            int before = Spoken.Count;

            Tap(Key.Enter);
            NextFrame();

            Assert.StartsWith("Army panel. Browse the army's numbers and parties. ", Assert.Single(Spoken.Skip(before)));
            Assert.True(_modalHost.IsHeld);
            Tap(wayOut);
            NextFrame();
            Assert.False(_modalHost.IsHeld);
            Assert.Equal("Army panel closed.", Spoken.Last());
        }

        [Theory]
        [InlineData(Key.Slash)]
        [InlineData(Key.Escape)]
        public void Slash_and_Escape_close_the_short_list_and_nothing_else_opens(Key key)
        {
            OpenTheShortList();
            int before = Spoken.Count;

            Tap(key);
            NextFrame();

            Assert.False(_modalHost.IsHeld);
            Assert.Equal(new[] { "Closed." }, Spoken.Skip(before));
        }

        [Fact]
        public void Out_of_the_army_again_Slash_opens_the_notices_at_once()
        {
            OpenTheShortList();
            Tap(Key.Escape);
            _army.OnTheMap = null;

            Tap(Key.Slash);

            Assert.StartsWith("Notices. 2, the newest first. ", Spoken.Last());
        }

        /// <summary>
        /// The game shows the army's panel under a menu too, and a member of an army is in one
        /// nearly all the time, the wait with the army. So Slash there goes on to the short list,
        /// with a notice or without.
        /// </summary>
        [Fact]
        public void In_an_army_a_menus_Slash_goes_on_to_the_short_list_and_what_it_opened_leads_back_to_the_menu()
        {
            _army.OnTheMap = new FakeArmyOverlay();
            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());
            Assert.Equal(
                "Town Center. You have arrived. Up and down browse options, Space selects. Ctrl plus M turns to the map. "
                    + "Slash opens the notices or the army. Tab chooses Leave.",
                Spoken.Last());

            Tap(Key.Slash);
            Assert.Equal(TheShortList, Spoken.Last());
            Tap(Key.Down);
            Assert.Equal("Notices, none, 1 of 2", Spoken.Last());
            Tap(Key.Space);
            Assert.Equal("No notices.", Spoken.Last());
            Tap(Key.Down);
            Tap(Key.Space);
            Assert.StartsWith("Army panel. ", Spoken.Last());

            Tap(Key.Slash);
            NextFrame();
            Assert.False(_modalHost.IsHeld);
            Assert.Equal(new[] { "Army panel closed.", "Town Center" }, Spoken.Skip(Spoken.Count - 2));
        }

        /// <summary>The key that leads there from a menu leads back too, where the player gave the map's own another place.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void In_an_army_a_menus_Slash_closes_what_it_opened_whatever_the_key_on_the_map_is(int row)
        {
            Root.Bindings.Choose(KeyChoices.None.With(MapActions.Notices.Slots[0], Key.N));
            _army.OnTheMap = new FakeArmyOverlay();
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());
            Tap(Key.Slash);
            for (int down = 0; down < row; down++)
            {
                Tap(Key.Down);
            }

            if (row > 0)
            {
                Tap(Key.Space);
            }

            Assert.True(_modalHost.IsHeld);

            Tap(Key.Slash);
            NextFrame();

            Assert.False(_modalHost.IsHeld);
        }

        /// <summary>The line stays true: the key opens the short list there, and not the notices at once.</summary>
        [Fact]
        public void After_a_load_in_an_army_the_line_on_the_notices_names_the_army_too()
        {
            _army.OnTheMap = new FakeArmyOverlay();
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            Root.BeforeInitialScreen();

            Root.MapScreenPushed();
            NextFrame();

            Assert.Equal("1 notice. Slash opens it or the army.", Spoken.Last());
        }

        /// <summary>One screen of the mod's own at a time has the keyboard.</summary>
        [Theory]
        [InlineData(0, "Close this list first.")]
        [InlineData(1, "Close the notices first.")]
        [InlineData(2, "Close the army panel first.")]
        public void The_options_do_not_open_over_what_Slash_opened_in_an_army(int row, string refusal)
        {
            OpenTheShortList(goDown: row);
            if (row > 0)
            {
                Tap(Key.Space);
            }

            PressTheOptionsKey();

            Assert.Equal(refusal, Spoken.Last());
            Assert.True(_modalHost.IsHeld);
        }

        /// <summary>Each of the three goes when the game brings up a screen of its own, so that there is one screen and the keys are that screen's.</summary>
        [Theory]
        [InlineData(0, "Closed.")]
        [InlineData(1, "Notices closed.")]
        [InlineData(2, "Army panel closed.")]
        public void What_Slash_opened_in_an_army_goes_when_the_game_puts_a_screen_over_it(int row, string said)
        {
            OpenTheShortList(goDown: row);
            if (row > 0)
            {
                Tap(Key.Space);
            }

            int before = Spoken.Count;
            TheGameLoads(GameMenu, ATownsMenu());
            NextFrame();

            Assert.False(_modalHost.IsHeld);
            Assert.Contains(said, Spoken.Skip(before));
        }

        /// <summary>The game holds its time still while a party's popup is open: none is left open behind the mod.</summary>
        [Fact]
        public void At_the_end_the_armys_panel_closes_with_the_popup_that_is_open_on_it()
        {
            OpenTheShortList(goDown: 2);
            Tap(Key.Space);
            Tap(Key.End);
            Tap(Key.Space);
            var army = (FakeArmyOverlay)_army.OnTheMap!;
            Assert.True(army.TimeHeld);

            Root.CloseScreens();

            // Before any further frame: in one, a screen without the keyboard would close by itself.
            Assert.False(_modalHost.IsHeld);
            Assert.False(army.TimeHeld);
            Assert.Contains("Army panel closed.", Logged(LogLevel.Info));
        }

        [Fact]
        public void At_the_end_the_short_list_closes()
        {
            OpenTheShortList();

            Root.CloseScreens();

            Assert.False(_modalHost.IsHeld);
            Assert.Equal("Closed.", Spoken.Last());
        }

        // ---- one press, one line (round 158) ----

        /// <summary>The game's menu for it: a wait that offers nothing to choose.</summary>
        private void ThePlayerIsTakenPrisoner()
        {
            var wait = new FakeGameMenuVM { ContextText = "You are taken captive by Deserters." };
            wait.MenuContext.GameMenu.IsWaitActive = true;
            TheGameLoads(GameMenu, wait);
        }

        /// <summary>
        /// In a wait that offers nothing to choose the menu's own keys and the map's are both
        /// asked, and some of them are the same key. Home is the map's there, by the owner's word
        /// of round 152: the camera follows the captor, and it says the game's reason.
        /// </summary>
        [Fact]
        public void In_captivity_no_key_says_two_lines_and_Home_says_the_games_reason()
        {
            const string Reason = "You cannot perform this action while you are imprisoned.";
            _travel.MapActionRefusalText = Reason;
            OnTheCampaignMap();
            ThePlayerIsTakenPrisoner();

            Problems.AssertNone(KeysOfScreensAndOfTheMap
                .Select(press => (press.Key, press.Held, Said: SaidAt(press.Key, press.Held)))
                .Where(press => press.Said.Count > 1)
                .Select(press => $"{string.Join("+", press.Held.Append(press.Key))}: {string.Join(" | ", press.Said)}"));

            Assert.Equal(new[] { Reason }, SaidAt(Key.Home));
            Assert.StartsWith("You are taken captive by Deserters.", Assert.Single(SaidAt(Key.Up)));
        }

        // ---- a story notice has the keyboard (round 158) ----

        private const string AStoryNoticeIsUp = "A story notice is up. Enter closes it.";

        private static readonly Key[] Alone = { };
        private static readonly Key[] WithShift = { Key.LeftShift };
        private static readonly Key[] WithCtrl = { Key.LeftControl };

        /// <summary>The keys of the screens and of the map, each with what is held with it. The game's time keys are among them.</summary>
        private static readonly (Key Key, Key[] Held)[] KeysOfScreensAndOfTheMap =
        {
            (Key.Space, Alone), (Key.Space, WithCtrl), (Key.U, Alone), (Key.Up, Alone), (Key.Down, Alone), (Key.Left, Alone), (Key.Right, Alone),
            (Key.Home, Alone), (Key.End, Alone), (Key.H, Alone), (Key.Slash, Alone), (Key.Period, Alone), (Key.Period, WithCtrl),
            (Key.D1, Alone), (Key.D2, Alone), (Key.D3, Alone), (Key.D4, Alone), (Key.G, Alone), (Key.G, WithShift),
            (Key.CloseBraces, Alone), (Key.OpenBraces, Alone), (Key.CloseBraces, WithShift), (Key.M, Alone), (Key.M, WithCtrl),
            (Key.PageUp, Alone), (Key.PageDown, Alone), (Key.Tab, Alone), (Key.Tab, WithShift), (Key.BackSpace, Alone),
        };

        /// <summary>What is said at a key that is tapped with others held, and for as long after it as an answer can be owed.</summary>
        private List<string> SaidAt(Key key, params Key[] held)
        {
            int before = Spoken.Count;
            _input.Hold(held);
            Tap(key);
            _input.ReleaseAll();
            Wait(2 * MapTimeHotkeys.AMoment * Frame);
            return Spoken.Skip(before).ToList();
        }

        /// <summary>The player is somewhere on the campaign map, with a place chosen by the brackets. Each of the keys does something there, or says why not.</summary>
        private void OnTheCampaignMapAt(string where)
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            OnTheCampaignMap();
            Assert.Equal(new[] { "Poros, north, about 2 hours away, 1 of 1." }, SaidAt(Key.CloseBraces));
            switch (where)
            {
                case "the open map":
                    break;
                case "an option of a siege":
                    OnTheFirstOptionOfASiege(isEnabled: true);
                    break;
                case "the map that they turned to from a siege":
                    OnTheFirstOptionOfASiege(isEnabled: true);
                    TurnKey();
                    Assert.True(Root.Coordinator.IsTurnedToTheMap);
                    break;
                case "captivity":
                    ThePlayerIsTakenPrisoner();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(where), where, "Nothing is known of it.");
            }
        }

        /// <summary>
        /// By the game's code a story notice's layer takes the keyboard and the mouse, and the
        /// map's state stands still: a sighted player can do nothing behind it, and the game takes
        /// none of its time keys there. So each key says one line, and nothing happens behind the
        /// notice. F1 to F4 only read, and go on.
        /// </summary>
        [Theory]
        [InlineData("the open map")]
        [InlineData("an option of a siege")]
        [InlineData("the map that they turned to from a siege")]
        [InlineData("captivity")]
        public void While_a_story_notice_is_up_every_key_behind_it_rests_and_says_so_once(string where)
        {
            OnTheCampaignMapAt(where);
            bool isTurnedToTheMap = Root.Coordinator.IsTurnedToTheMap;
            AStoryNoticeComes();

            Problems.AssertNone(KeysOfScreensAndOfTheMap
                .Select(press => (press.Key, press.Held, Said: SaidAt(press.Key, press.Held)))
                .Where(press => !press.Said.SequenceEqual(new[] { AStoryNoticeIsUp }))
                .Select(press => $"{string.Join("+", press.Held.Append(press.Key))}: {(press.Said.Count == 0 ? "nothing" : string.Join(" | ", press.Said))}"));

            Assert.Empty(_travel.TravelRequests);
            Assert.Empty(_travel.PointTravelRequests);
            Assert.False(_modalHost.IsHeld);
            Assert.Equal(0, _menu?.ItemList.Sum(option => option.Runs) ?? 0);
            Assert.Equal(isTurnedToTheMap, Root.Coordinator.IsTurnedToTheMap);
            Assert.Single(SaidAt(Key.F1), line => line != AStoryNoticeIsUp);
        }

        /// <summary>The map's keys that only read go on, each with its one line, also where a player gave one of them another key.</summary>
        [Fact]
        public void While_a_story_notice_is_up_the_date_and_the_rest_are_still_read()
        {
            OnTheCampaignMapAt("the open map");
            Root.Bindings.Choose(KeyChoices.None.With(MapActions.DateAndTime.Slots[0], Key.F10));
            AStoryNoticeComes();

            foreach (Key key in new[] { Key.F10, Key.F2, Key.F3, Key.F4 })
            {
                Assert.NotEqual(AStoryNoticeIsUp, Assert.Single(SaidAt(key)));
            }
        }

        /// <summary>The press that was refused comes to nothing later either: the player is where they were, and hears where that is (round 161).</summary>
        [Fact]
        public void Once_Enter_has_closed_the_story_notice_the_keys_act_again()
        {
            FakeGameMenuItemVM option = OnTheFirstOptionOfASiege(isEnabled: true);
            AStoryNoticeComes();
            Assert.Equal(new[] { AStoryNoticeIsUp }, SaidAt(Key.Space));

            Assert.Equal(new[] { "You are besieging Vostrum." }, SaidAt(Key.Enter));
            Assert.Equal(0, option.Runs);

            SaidAt(Key.Space);
            Assert.Equal(1, option.Runs);
        }

        /// <summary>Their rows would rest there as every screen's do, so they stay shut, as the console and the list of the notices do.</summary>
        [Fact]
        public void The_options_do_not_open_over_a_story_notice_and_say_so()
        {
            Root.BeforeInitialScreen();
            AStoryNoticeComes();

            PressTheOptionsKey();

            Assert.Equal(AStoryNoticeIsUp, Spoken.Last());
            Assert.Equal(0, _modalHost.Taken);
        }

        // ---- the start and the frame ----

        [Fact]
        public void Speech_is_made_ready_once_and_says_so()
        {
            Root.BeforeInitialScreen();
            Root.BeforeInitialScreen();

            Assert.True(_speech.IsInitialized);
            Assert.Contains("Bannerlord Access ready.", Spoken);
            Assert.Single(Logged(LogLevel.Info), line => line == "Speech initialized; readiness announced.");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_sound_check_runs_by_itself_when_the_start_asks_for_it(bool asked)
        {
            if (asked)
            {
                _variables[ModRoot.SoundCheckAtStartVariable] = "1";
            }

            Root.BeforeInitialScreen();

            Assert.Equal(asked ? 1 : 0, _device.OpenCalls);
            Assert.Equal(asked, Logged(LogLevel.Info).Contains("Sound check asked for at start (BANNERLORDACCESS_SOUNDCHECK)."));
        }

        [Fact]
        public void The_map_is_announced_in_the_frame_after_it_came()
        {
            Root.BeforeInitialScreen();

            Root.MapScreenPushed();

            Assert.DoesNotContain(Spoken, line => line.StartsWith("Campaign map.", StringComparison.Ordinal));

            NextFrame();

            Assert.Contains("Campaign map. F1 date, F2 gold and party, F3 location, F4 character. Brackets choose destinations, G travels.", Spoken);
        }

        /// <summary>Round 153: the map's first line names the keys the player chose.</summary>
        [Fact]
        public void The_maps_line_names_the_keys_the_player_chose()
        {
            Root.Bindings.Choose(Root.Bindings.Choices.With(MapActions.Travel.Slots[0], KeyChord.Ctrl(Key.G)));
            Root.BeforeInitialScreen();

            Root.MapScreenPushed();
            NextFrame();

            Assert.Contains(
                "Campaign map. F1 date, F2 gold and party, F3 location, F4 character. "
                + "Next destination: right bracket. Previous destination: left bracket. Travel: Ctrl plus G.",
                Spoken);
        }

        /// <summary>Round 153: the root gives the path beacon the player's keys.</summary>
        [Fact]
        public void The_path_beacon_names_the_key_the_player_chose_to_track()
        {
            Root.Bindings.Choose(Root.Bindings.Choices.With(SceneActions.Track.Slots[0], KeyChord.Ctrl(Key.T)));
            Root.BeforeInitialScreen();

            Root.PathBeacon.Toggle(tracking: false);

            Assert.Contains("Path beacon on. Choose a target and press Ctrl plus T to track it.", Spoken);
        }

        /// <summary>Round 153: the root gives the sound check the player's keys, and the check answers its new key.</summary>
        [Fact]
        public void The_sound_check_names_the_key_the_player_chose_for_it()
        {
            Root.Bindings.Choose(Root.Bindings.Choices.With(AnywhereActions.SoundCheck.Slots[0], KeyChord.Ctrl(Key.F10)));
            Root.BeforeInitialScreen();

            _input.Hold(Key.LeftControl);
            _input.Press(Key.F10);
            NextFrame();
            _input.Press(); // the key comes up
            NextFrame();
            _input.ReleaseAll();

            Assert.Contains(Spoken, line => line.StartsWith("Sound check ready, ", StringComparison.Ordinal)
                && line.EndsWith(" Press Ctrl plus F10 again for a tick on the left, then one on the right.", StringComparison.Ordinal));
        }

        /// <summary>Round 153: the root gives the screens the player's keys.</summary>
        [Fact]
        public void The_screens_name_the_keys_the_player_chose()
        {
            Root.Bindings.Choose(Root.Bindings.Choices.With(SmithyActions.MainRow.Slots[0], Key.F10));

            ScreenDescriptor smithy = Root.Catalog.Find(SmithyTypes.Root + "CraftingVM")!;

            Assert.Contains("F10 forges, smelts or refines at once.", smithy.DynamicAttachHint!(new object(), new LogService(_sink)), StringComparison.Ordinal);
        }

        [Fact]
        public void A_destination_chosen_in_the_campaign_before_is_gone_when_a_campaigns_map_comes()
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            _location.IsOnCampaignMap = true;
            Root.BeforeInitialScreen();
            _input.Press(Key.CloseBraces);
            NextFrame();
            Assert.StartsWith("Poros", Spoken.Last());

            _input.Press();
            Root.MapScreenPushed();
            NextFrame();
            _input.Press(Key.G);
            NextFrame();

            Assert.Equal("No destination selected.", Spoken.Last());
            Assert.Empty(_travel.TravelRequests);
        }

        // ---- parties in sight on the campaign map (round 158) ----

        /// <summary>The campaign map is up and has been the player's for a while: whoever comes into sight now is new.</summary>
        private void OnTheCampaignMap()
        {
            Root.BeforeInitialScreen();
            _location.IsOnCampaignMap = true;
            Root.MapScreenPushed();
            for (int frame = 0; frame < 100; frame++)
            {
                NextFrame();
            }
        }

        private void ComesIntoSight(string id, string name, PartyType type)
        {
            _travel.Parties[id] = new MapParty(name, type, isInAnArmy: false);
            _travel.InSight.Add(id);
        }

        /// <summary>An enemy cuts off a line of the message log, and waits behind the answer to a key, also to one of the same frame.</summary>
        [Fact]
        public void An_enemy_that_comes_into_sight_cuts_off_the_message_log_and_waits_behind_a_keys_answer()
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            OnTheCampaignMap();
            Root.OnMessage("Vlandia has declared war on Battania, and the lords of both realms call their men to arms.");
            ComesIntoSight("looters_1", "Looters", PartyType.Enemy);
            NextFrame();
            Assert.Equal(("Hostile Looters in sight.", true), _speech.Spoken.Last());

            _input.Press(Key.CloseBraces);
            ComesIntoSight("looters_2", "Looters", PartyType.Enemy);
            NextFrame();
            Assert.Equal(
                new[] { ("Poros, north, about 2 hours away, 1 of 1.", true), ("Hostile Looters in sight.", false) },
                _speech.Spoken.Skip(_speech.Spoken.Count - 2));
        }

        /// <summary>The options hold at once, and what they say is the settings file's.</summary>
        [Fact]
        public void Which_parties_are_said_as_they_come_into_sight_is_in_the_settings()
        {
            _file.Set(ModSettings.EnemiesInSightKey, "false");
            OnTheCampaignMap();
            ComesIntoSight("looters_1", "Looters", PartyType.Enemy);
            ComesIntoSight("caravan_1", "Caravan of Zimena the Freedwoman", PartyType.Caravan);
            NextFrame();
            Assert.DoesNotContain(Spoken, line => line.Contains("in sight"));

            Root.Settings.Set(ModOptions.InSight(PartyType.Enemy), "true");
            Root.Settings.Set(ModOptions.InSight(PartyType.Caravan), "true");
            ComesIntoSight("looters_2", "Looters", PartyType.Enemy);
            ComesIntoSight("caravan_2", "Caravan of Zimena the Freedwoman", PartyType.Caravan);
            NextFrame();
            Assert.Equal(
                new[] { "Hostile Looters in sight.", "Caravan of Zimena the Freedwoman in sight." },
                Spoken.Where(line => line.Contains("in sight")));
        }

        /// <summary>The party the player chose with the brackets is said once more when it is lost.</summary>
        [Fact]
        public void A_party_chosen_with_the_brackets_is_said_to_be_out_of_sight()
        {
            OnTheCampaignMap();
            ComesIntoSight("temion", "Temion's Party", PartyType.LordOrArmy);
            _travel.Destinations.Add(new MapDestination("party:temion", "Temion's Party", 0f, 20f, MapDestinationCategories.Parties, partyId: "temion"));
            _input.Press(Key.CloseBraces);
            NextFrame();
            Assert.StartsWith("Temion's Party, north", Spoken.Last(), StringComparison.Ordinal);
            _input.Press();

            _travel.InSight.Clear();
            _travel.Destinations.Clear();
            for (int frame = 0; Spoken.Last() != "Temion's Party out of sight."; frame++)
            {
                Assert.True(frame < 200, "The last line: " + Spoken.Last());
                NextFrame();
            }

            // It is said once, so an enemy that comes right after it waits for its end.
            ComesIntoSight("looters", "Looters", PartyType.Enemy);
            NextFrame();
            Assert.Equal(("Hostile Looters in sight.", false), _speech.Spoken.Last());
        }

        /// <summary>A story notice waits for its Enter and is being read: the mod keeps quiet beside it, on the open map as in a menu that waits.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Beside_a_story_notice_nobody_is_said_to_come_into_sight(bool inASiege)
        {
            OnTheCampaignMap();
            if (inASiege)
            {
                OnTheFirstOptionOfASiege(isEnabled: false);
                Wait(1.5f);
            }

            AStoryNoticeComes();
            ComesIntoSight("looters_1", "Looters", PartyType.Enemy);
            Wait(1.5f);

            Assert.DoesNotContain(Spoken, line => line.Contains("in sight"));
        }

        /// <summary>A campaign's map that comes up begins anew: who is in sight there is no news. A screen over the map keeps the mod quiet.</summary>
        [Fact]
        public void Who_is_in_sight_as_a_map_comes_up_is_no_news_and_under_a_screen_the_mod_is_quiet()
        {
            OnTheCampaignMap();
            ComesIntoSight("looters_1", "Looters", PartyType.Enemy);
            Root.MapScreenPushed();
            for (int frame = 0; frame < 100; frame++)
            {
                NextFrame();
            }

            Assert.DoesNotContain(Spoken, line => line.Contains("in sight"));

            PressTheOptionsKey();
            _input.ReleaseAll();
            ComesIntoSight("looters_2", "Looters", PartyType.Enemy);
            for (int frame = 0; frame < 100; frame++)
            {
                NextFrame();
            }

            Assert.DoesNotContain(Spoken, line => line.Contains("in sight"));
        }

        [Fact]
        public void The_frames_key_work_is_timed_and_named_by_the_screen_on_top_and_the_tour_comes_after()
        {
            _screens.TopScreenName = "GauntletInventoryScreen";
            var tour = new FailingTourGame(() => _timing.Calls.Add("tour"));
            Root.StartTour(tour);

            Root.Tick(Frame);

            Assert.Equal(new[] { "start", "on GauntletInventoryScreen", "tour" }, _timing.Calls);
        }

        [Fact]
        public void A_tour_whose_course_fails_is_named_and_left_alone()
        {
            var tour = new FailingTourGame(() => { });
            Root.StartTour(tour);

            Root.Tick(Frame);

            Assert.Equal(1, tour.Reads);
            Assert.Contains(Logged(LogLevel.Error), line => line.StartsWith(TourCourse.StoppedLine + " its course failed.", StringComparison.Ordinal));

            NextFrame();

            Assert.Equal(1, tour.Reads);
        }

        [Fact]
        public void The_quizs_keys_rest_while_the_options_screen_is_open()
        {
            const string AwayFromTheMenu = "The hearing quiz opens at the main menu.";
            Root.BeforeInitialScreen();

            _input.Hold(Key.LeftControl, Key.LeftShift);
            _input.Press(Key.F11);
            NextFrame();

            Assert.Single(Spoken, line => line == AwayFromTheMenu);

            _input.ReleaseAll();
            PressTheOptionsKey();

            Assert.True(_modalHost.IsHeld);

            _input.Hold(Key.LeftShift);
            _input.Press(Key.F11);
            NextFrame();

            Assert.Single(Spoken, line => line == AwayFromTheMenu);
            Assert.True(_modalHost.IsHeld);
        }

        // ---- the filter in front of the game's keys ----

        [Fact]
        public void The_filter_is_put_in_front_of_the_games_keys_in_the_first_frame_and_taken_out_at_the_end()
        {
            // Not as the mod loads: the game may have no keyboard by then.
            _ = Root;
            Assert.Equal(0, _filter.TimesPutIn);

            NextFrame();
            Assert.NotNull(_filter.Judge);

            NextFrame();
            Assert.Contains(Logged(LogLevel.Info), line => line.StartsWith("The filter in front of the game's keys is in place.", StringComparison.Ordinal));

            Root.Dispose();
            Assert.Null(_filter.Judge);
        }

        [Fact]
        public void The_mods_own_keys_work_where_the_filter_cannot_be_put_in()
        {
            _filter.CannotBePutIn = true;
            Root.BeforeInitialScreen();

            PressTheOptionsKey();

            Assert.True(_modalHost.IsHeld);
            Assert.Single(Logged(LogLevel.Error));
        }

        [Fact]
        public void What_the_game_asks_in_a_scene_is_counted_apart()
        {
            for (int frame = 0; frame < 5; frame++)
            {
                NextFrame();
            }

            _location.IsInScene = true;
            for (int frame = 0; frame < 5; frame++)
            {
                NextFrame();
            }

            Root.Dispose();

            Assert.Equal(
                new[] { "outside a scene", "in a scene" },
                Logged(LogLevel.Info)
                    .Where(line => line.StartsWith("What the game asked of its keys, ", StringComparison.Ordinal))
                    .Select(line => line.Split(',', ':')[1].Trim()));
        }

        // ---- the combat mode ----

        /// <summary>
        /// One frame of a fight, as the scene's behavior and the combat patch have it: the mode
        /// follows the game's mark, and the fight's keys are asked for.
        /// </summary>
        private CombatKeys FightingFrame()
        {
            NextFrame();
            Root.CombatMode.Follow(SceneMark.Battle, inPhotoMode: false, keysAreLive: true);
            return CombatHotkeys.Held(Root.Keys);
        }

        [Fact]
        public void In_a_fight_the_mode_comes_on_and_the_filter_keeps_the_fights_letters_from_the_game()
        {
            Root.BeforeInitialScreen();
            NextFrame();
            Root.CombatMode.BeginScene(isUnmarkedFight: false);
            FightingFrame();

            _input.Press(Key.J);
            CombatKeys fought = FightingFrame();

            Assert.Contains(CombatMode.OnLine, Spoken);
            Assert.Equal(CombatKeys.SwingLeft, fought);
            Assert.False(_filter.Judge!.Tell(Key.J, keyboardSays: true));
            Assert.True(_filter.Judge!.Tell(Key.W, keyboardSays: true));
        }

        [Fact]
        public void Where_the_filter_cannot_be_put_in_the_letters_fight_beside_the_game_and_the_mod_says_so()
        {
            _filter.CannotBePutIn = true;
            Root.BeforeInitialScreen();
            NextFrame();
            Root.CombatMode.BeginScene(isUnmarkedFight: false);

            _input.Press(Key.J);

            Assert.Equal(CombatKeys.SwingLeft, FightingFrame());
            Assert.Contains(CombatMode.NotAvailableLine, Spoken);
        }

        /// <summary>Off equals today: the filter never stands there, and the letters fight beside the game without a word.</summary>
        [Fact]
        public void Switched_off_in_the_settings_the_filter_is_not_put_in_and_the_keys_act_as_before_it()
        {
            _file.Set(ModSettings.CombatModeKey, "false");
            Root.BeforeInitialScreen();
            NextFrame();
            Root.CombatMode.BeginScene(isUnmarkedFight: false);
            int spoken = Spoken.Count;

            _input.Press(Key.J);

            Assert.Equal(CombatKeys.SwingLeft, FightingFrame());
            Assert.Equal(0, _filter.TimesPutIn);
            Assert.Equal(spoken, Spoken.Count);
            Assert.Contains(ModRoot.CombatModeOffLine, Logged(LogLevel.Info));
        }

        [Fact]
        public void Without_its_line_in_the_settings_the_filter_is_in_place_and_nothing_is_logged_of_it()
        {
            NextFrame();

            Assert.NotNull(_filter.Judge);
            Assert.DoesNotContain(ModRoot.CombatModeOffLine, Logged(LogLevel.Info));
        }

        // ---- a screen that takes keys from the game ----

        /// <summary>The deployment screen of a battle, with the members its list and its flag read.</summary>
        [StandsFor("SandBox.ViewModelCollection.SPOrderOfBattleVM")]
        private sealed class FakeDeployment
        {
            public bool IsEnabled { get; set; }

            public bool IsPlayerGeneral { get; set; } = true;

            public bool CanStartMission { get; set; } = true;

            public string BeginMissionText { get; set; } = "Ready";

            public string AutoDeployText { get; set; } = "Auto Deploy";

            public List<object> FormationsFirstHalf { get; } = new List<object>();

            public List<object> FormationsSecondHalf { get; } = new List<object>();

            public List<object> UnassignedHeroes { get; } = new List<object>();
        }

        private bool TheGameSees(Key key) => _filter.Judge!.Tell(key, keyboardSays: true);

        /// <summary>
        /// Round 150, the owner's choice (F8): on a battle's deployment screen Enter on Ready
        /// began the battle and also opened the game's event log, which the game opens on the
        /// release of Enter in every fight. While the screen is shown, Enter is the mod's alone.
        /// The game loads the screen hidden for every battle and shows it only where the player
        /// deploys: hidden, it takes nothing. T and Y stay the game's.
        /// </summary>
        [Fact]
        public void While_the_deployment_screen_is_shown_Enter_is_kept_from_the_game()
        {
            var deployment = new FakeDeployment();
            TheGameLoads("SandBox.ViewModelCollection.SPOrderOfBattleVM", deployment);
            NextFrame();
            Assert.True(TheGameSees(Key.Enter));

            deployment.IsEnabled = true;
            Root.Coordinator.OnViewModelPropertyChanged(deployment, "IsEnabled");
            NextFrame();
            NextFrame();
            Assert.False(TheGameSees(Key.Enter));
            Assert.False(TheGameSees(Key.NumpadEnter));
            Assert.True(TheGameSees(Key.T));
            Assert.True(TheGameSees(Key.Y));

            deployment.IsEnabled = false;
            Root.Coordinator.OnViewModelPropertyChanged(deployment, "IsEnabled");
            for (int frame = 0; frame < 10; frame++)
            {
                NextFrame();
            }

            Assert.True(TheGameSees(Key.Enter));
        }

        private const string PanelsBesideAMenu = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.";

        /// <summary>The settlement's panel with its one row that is always there, the name.</summary>
        [StandsFor(PanelsBesideAMenu + "SettlementMenuOverlayVM")]
        private sealed class FakeSettlementPanel
        {
            public string SettlementNameLbl { get; set; } = "Vostrum";
        }

        /// <summary>The encounter's panel, whose list always has its two sides.</summary>
        [StandsFor(PanelsBesideAMenu + "EncounterMenuOverlayVM")]
        private sealed class FakeEncounterPanel
        {
            public string AttackerPartyCountLbl { get; set; } = "40";

            public string DefenderPartyCountLbl { get; set; } = "812";
        }

        /// <summary>The panel comes up beside the menu, as the game loads it after the menu.</summary>
        private void ThePanelComesUp(string panel)
        {
            object viewModel = panel == "the settlement's" ? (object)new FakeSettlementPanel() : new FakeEncounterPanel();
            TheGameLoads(PanelsBesideAMenu + (panel == "the settlement's" ? "SettlementMenuOverlayVM" : "EncounterMenuOverlayVM"), viewModel);
        }

        /// <summary>
        /// Round 158, the owner's answer to Q56: on the panel beside a menu Enter acted on the row,
        /// and the game opened its event log with the same press. While the panel has the keys Enter
        /// is the mod's alone. On the menu itself it stays the game's, and T and Y do in both.
        /// </summary>
        [Theory]
        [InlineData("the settlement's")]
        [InlineData("the encounter's")]
        public void While_the_panel_beside_a_menu_has_the_keys_Enter_is_kept_from_the_game(string panel)
        {
            _location.IsOnCampaignMap = true;
            TheGameLoads(GameMenu, ATownsMenu());
            ThePanelComesUp(panel);
            NextFrame();
            Assert.True(TheGameSees(Key.Enter));

            Tap(Key.Slash);
            NextFrame();
            Assert.False(TheGameSees(Key.Enter));
            Assert.False(TheGameSees(Key.NumpadEnter));
            Assert.True(TheGameSees(Key.T));
            Assert.True(TheGameSees(Key.Y));

            // The panel's first row is the settlement's name, or the attackers: nothing to do on either.
            NextFrame();
            Tap(Key.Down);
            Tap(Key.Enter);
            Assert.Equal("No action here.", Spoken.Last());

            Tap(Key.Slash);
            for (int frame = 0; frame < 10; frame++)
            {
                NextFrame();
            }

            Assert.Equal("Town Center.", Spoken.Last());
            Assert.True(TheGameSees(Key.Enter));
        }

        /// <summary>A screen that the game closes with Enter, as it does the kingdom's and the clan's.</summary>
        private sealed class AScreenThatEnterCloses
        {
            public int Pressed { get; set; }
        }

        /// <summary>
        /// Round 162, the owner's choice for the kingdom and the clan screen: Enter presses the row
        /// in focus, and the game, which would close the screen with it, never hears the key. Where
        /// no key can be kept from the game, or the player switched that off, Enter stays the
        /// game's, and the row is left alone.
        /// </summary>
        [Theory]
        [InlineData("the filter is in place", 1)]
        [InlineData("the filter cannot be put in", 0)]
        [InlineData("it is switched off", 0)]
        public void On_a_screen_that_the_game_closes_with_Enter_the_row_has_the_key_where_it_can_be_kept(string filter, int pressed)
        {
            _filter.CannotBePutIn = filter == "the filter cannot be put in";
            if (filter == "it is switched off")
            {
                _file.Set(ModSettings.CombatModeKey, "false");
            }

            var screen = new AScreenThatEnterCloses();
            Root.Catalog.Register(typeof(AScreenThatEnterCloses).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (_, _) => new ListSource(() => 1, _ => "Talk", _ => false, _ => false, _ => screen.Pressed++),
                SuppressEnterActivation = true,
                TakesScreenKeys = true,
            });
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("ClanScreen", screen);
            NextFrame();
            NextFrame();
            Tap(Key.Down);

            Tap(Key.Enter);

            Assert.Equal(pressed, screen.Pressed);
            Assert.Equal(pressed == 0, _filter.Judge?.Tell(Key.Enter, keyboardSays: true) ?? true);
        }

        // ---- what an overlay asks the scene ----

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.BoundaryCrossingVM")]
        private sealed class FakeEdgeWindow
        {
            public bool Show { get; set; }

            public string WarningText { get; set; } = "You are leaving the area!";

            public int Countdown { get; set; } = 10;
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM")]
        private sealed class FakeOrderBar
        {
            public FakeTroopController TroopController { get; } = new FakeTroopController();
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderTroopControllerVM")]
        private sealed class FakeTroopController
        {
            public bool IsTransferActive { get; set; }
        }

        private void TheGameLoads(string screen, object viewModel)
        {
            Root.Catalog.Register(viewModel.GetType().FullName!, Root.Catalog.Find(screen)!);
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("a scene's part", viewModel);
            NextFrame();
        }

        [Fact]
        public void The_way_back_over_the_edge_of_an_area_is_asked_of_the_scene()
        {
            var window = new FakeEdgeWindow();
            TheGameLoads("TaleWorlds.MountAndBlade.ViewModelCollection.BoundaryCrossingVM", window);
            _game.AreaEdge = AreaEdge.Outside(0f, -3f, headingX: 0f, headingY: 1f);

            window.Show = true;
            Root.Coordinator.OnViewModelPropertyChanged(window, "Show");
            NextFrame();

            Assert.Equal("You are leaving the area! 10 seconds. Back: behind you, 3 meters", Spoken.Last());
            Assert.Empty(Logged(LogLevel.Warning));
        }

        [Fact]
        public void The_formations_of_the_battle_orders_are_asked_of_the_scene()
        {
            _game.OrderPanel = new OrderPanel(
                new[] { new FormationCard("1", new[] { ("Infantry", 5) }, 5, morale: 60, ammunitionPercent: null, captain: null, selected: true) },
                new[] { ("F1", "Movement") });

            TheGameLoads("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM", new FakeOrderBar());

            Assert.StartsWith("Battle orders. 1: Infantry 5, morale 60. F1 Movement.", Spoken.Last());
            Assert.Empty(Logged(LogLevel.Warning));
        }

        /// <summary>Round 164: no part of the recruiting screen holds the popup of a troop. It is the game's to make, and the start hands in who asks for it.</summary>
        [Fact]
        public void The_popup_of_a_volunteer_is_asked_of_the_game()
        {
            var recruiting = new FakeRecruitment();
            var notable = new FakeNotable(recruiting, "Bryn the Smith", "Imperial Recruit");
            recruiting.VolunteerList.Add(notable);
            _troops.StatsOf[notable.Troops[0].Character!] = "Tier 1";
            TheGameLoads("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitmentVM", recruiting);

            Tap(Key.Down);
            Tap(Key.Period);

            Assert.Equal("Infantry. Tier 1", Spoken.Last());
            Assert.Empty(Logged(LogLevel.Warning));
        }

        // ---- a search (round 169) ----

        /// <summary>A bar over a page, which holds what is searched for.</summary>
        private sealed class ABar
        {
            public string Query { get; set; } = string.Empty;
        }

        private sealed class APage
        {
        }

        /// <summary>A search is typed into the game's own field. Only the game can give that the keyboard, so the root hands in who asks for it.</summary>
        [Fact]
        public void The_games_search_field_has_the_keyboard_while_a_search_is_open()
        {
            Root.Catalog.Register(typeof(ABar).FullName!, new ScreenDescriptor("Bar") { CompanionName = "Bar" });
            Root.Catalog.Register(typeof(APage).FullName!, new ScreenDescriptor("Page")
            {
                BackCompanionName = "Bar",
                BackMethod = "ExecuteBack",
                Search = new ScreenDescriptor("Search") { TextEchoProperty = nameof(ABar.Query) },
            });
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("a bar", new ABar());
            Root.Coordinator.OnMovieLoaded("a page", new APage());
            NextFrame();
            Assert.False(_game.SearchFieldFocused);

            Tap(Key.Slash);
            Assert.True(_game.SearchFieldFocused);

            Tap(Key.Escape);
            Assert.False(_game.SearchFieldFocused);
            Assert.Empty(Logged(LogLevel.Warning));
        }

        // ---- the game's text field ----

        /// <summary>
        /// Round 150, by the owner's word: in the game's text field the arrows move its cursor,
        /// and the mod says where it went. Home puts it at the start (round 151). The dialog's
        /// row gives way to them: Home does not read the dialog again.
        /// </summary>
        [Fact]
        public void In_the_games_text_field_a_key_of_the_field_says_where_its_cursor_went()
        {
            TheGameLoads(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM",
                new FakeTextDialog((vm, name) => { }) { TitleText = "Change Name", InputText = "Rhagaea" });
            _caret.Field = new CaretState("Rhagaea", 7);
            NextFrame();
            int before = Spoken.Count;

            _input.Press(Key.Left);
            _caret.Field = new CaretState("Rhagaea", 6);
            NextFrame();
            _input.Press(Key.Home);
            NextFrame();
            _input.Press();
            NextFrame();
            NextFrame();

            Assert.Equal(new[] { "a", "R" }, Spoken.Skip(before));
            Assert.Equal(0, _caret.Field!.Cursor);
        }

        /// <summary>
        /// Round 151, the owner's answer to Q79: the game's own Home and End move one letter
        /// first, and jump only right after an arrow or at a high frame rate. While a text field
        /// has the keyboard they are the mod's alone, which puts the cursor at an end itself; the
        /// arrows stay the game's. Once no field has it, the game has them back.
        /// </summary>
        [Fact]
        public void While_a_text_field_has_the_keyboard_Home_and_End_are_kept_from_the_game()
        {
            TheGameLoads(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM",
                new FakeTextDialog((vm, name) => { }) { TitleText = "Change Name", InputText = "Rhagaea" });
            NextFrame();
            Assert.True(TheGameSees(Key.Home));

            _caret.Field = new CaretState("Rhagaea", 3);
            NextFrame();
            NextFrame();
            Assert.False(TheGameSees(Key.Home));
            Assert.False(TheGameSees(Key.End));
            Assert.True(TheGameSees(Key.Left));
            Assert.True(TheGameSees(Key.Right));

            _caret.Field = null;
            for (int frame = 0; frame < 10; frame++)
            {
                NextFrame();
            }

            Assert.True(TheGameSees(Key.Home));
        }

        /// <summary>
        /// Round 155, the owner's answer to Q82: the game's taunt wheel is on O and takes no
        /// notice of Ctrl, so it opened with the mod's Ctrl plus O. That is the mod's alone now,
        /// and a plain O stays the game's.
        /// </summary>
        [Fact]
        public void Ctrl_plus_O_is_kept_from_the_game_and_a_plain_O_is_the_games()
        {
            NextFrame();
            Assert.True(TheGameSees(Key.O));
            NextFrame();

            _input.Hold(Key.LeftControl);
            NextFrame();
            Assert.False(TheGameSees(Key.O));
            NextFrame();

            _input.ReleaseAll();
            NextFrame();
            Assert.True(TheGameSees(Key.O));
        }

        // ---- the console ----

        /// <summary>The narration knows the fake of the game's dialog for a text as it knows the game's own, and speech is ready.</summary>
        private void BeforeTheConsolesKey()
        {
            Root.Catalog.Register(
                typeof(FakeTextDialog).FullName!,
                Root.Catalog.Find("TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM")!);
            Root.BeforeInitialScreen();
            NextFrame();
        }

        /// <summary>Alt plus Tilde, held until it is sure what that did. The engine's window opens and shuts with it, and hides the keys while it is open.</summary>
        private void PressTheConsolesKey()
        {
            _engineConsole.Frame(Key.LeftAlt, Key.Tilde);
            for (int frame = 0; frame < EngineConsoleWatch.FramesToBeSure; frame++)
            {
                NextFrame();
            }

            _engineConsole.Frame();
            NextFrame();
        }

        [Fact]
        public void The_consoles_key_brings_up_the_mods_console_in_the_place_of_the_engines_window()
        {
            BeforeTheConsolesKey();

            PressTheConsolesKey();

            Assert.False(_engineConsole.IsOpen);
            Assert.Equal("Console. " + ConsoleWords.Usage, Spoken.Last());

            _console.Type("campaign.show");
            _input.Press(Key.Enter);
            NextFrame();
            _input.Press();
            NextFrame();

            Assert.Equal(new[] { "campaign.show" }, _console.Ran);

            PressTheConsolesKey();

            Assert.Null(_console.Window);
            Assert.False(_engineConsole.IsOpen);
            Assert.Equal(ConsoleWords.Closed, Spoken.Last());
        }

        /// <summary>
        /// A letter hidden from the game while the mod's console is up, with no press of the
        /// console's key, was taken by something over the game: only a press opens the engine's
        /// window, so it is left alone (round 150, the owner's log). Should it stand open all the
        /// same, the next press of the key shuts it.
        /// </summary>
        [Fact]
        public void While_the_console_is_up_a_letter_hidden_without_a_press_leaves_the_engines_window_alone()
        {
            BeforeTheConsolesKey();
            PressTheConsolesKey();
            HoldALetter(theGameSeesIt: true);
            _engineConsole.IsOpen = true;

            HoldALetter(theGameSeesIt: false);

            Assert.True(_engineConsole.IsOpen);
            Assert.NotNull(_console.Window);

            // The press shuts the window, and from the next frame on the game sees the keys.
            _engineConsole.Frame(Key.LeftAlt, Key.Tilde);
            NextFrame();
            _input.Hold(Key.LeftAlt);
            _input.Hold(Key.Tilde);
            for (int frame = 0; frame < EngineConsoleWatch.FramesToBeSure; frame++)
            {
                NextFrame();
            }

            _engineConsole.Frame();
            _input.ReleaseAll();
            NextFrame();

            Assert.False(_engineConsole.IsOpen);
        }

        private void HoldALetter(bool theGameSeesIt)
        {
            _engineConsole.Frame(Key.A);
            if (theGameSeesIt)
            {
                _input.Hold(Key.A);
            }

            for (int frame = 0; frame < EngineConsoleWatch.FramesToBeSure; frame++)
            {
                NextFrame();
            }

            _engineConsole.Frame();
            _input.ReleaseAll();
            NextFrame();
        }

        /// <summary>Alt plus Tab leaves the game for another window: its Tab completes nothing.</summary>
        [Fact]
        public void With_Alt_held_the_consoles_keys_rest()
        {
            BeforeTheConsolesKey();
            PressTheConsolesKey();
            _console.Type("campaign.s");
            NextFrame();

            _engineConsole.Frame(Key.LeftAlt);
            _input.Hold(Key.LeftAlt);
            _input.Press(Key.Tab);
            NextFrame();
            Assert.Equal("campaign.s", _console.Window!.InputText);

            _engineConsole.Frame();
            _input.ReleaseAll();
            _input.Press(Key.Tab);
            NextFrame();
            Assert.Equal("campaign.show", _console.Window.InputText);
        }

        [Theory]
        [InlineData("a load", "The console cannot open while the game is loading.")]
        [InlineData("the options", "Close the options first.")]
        [InlineData("the quiz", "Close the hearing quiz first.")]
        [InlineData("a story notice", AStoryNoticeIsUp)]
        [InlineData("a question of the story's", "A story notice is up. Down goes to Forget It, then to Execute Him.")]
        [InlineData("the notices", "Close the notices first.")]
        public void Where_something_is_in_the_way_the_console_stays_closed_and_says_what(string inTheWay, string said)
        {
            _location.IsAtMainMenu = true;
            BeforeTheConsolesKey();
            switch (inTheWay)
            {
                case "a load":
                    _screens.IsLoading = true;
                    break;
                case "the options":
                    PressTheOptionsKey();
                    Assert.True(_modalHost.IsHeld);
                    break;
                case "the quiz":
                    _input.Hold(Key.LeftControl, Key.LeftShift);
                    _input.Press(Key.F11);
                    NextFrame();
                    break;
                case "the notices":
                    OpenTheNotices();
                    break;
                case "a question of the story's":
                    AQuestionOfTheStorysComes();
                    break;
                default:
                    AStoryNoticeComes();
                    break;
            }

            _input.ReleaseAll();
            PressTheConsolesKey();

            Assert.Equal(said, Spoken.Last());
            Assert.Null(_console.Window);
            Assert.False(_engineConsole.IsOpen);
        }

        private sealed class FakeMenu
        {
        }

        private void AStoryNoticeComes()
        {
            Root.Catalog.Register(typeof(FakeStoryNotice).FullName!, new ScreenDescriptor("Notice")
            {
                IsOverlay = true,
                OverlayModalProperty = "IsShown",
                OverlayActivateMethod = "ExecuteClose",
                OverlayComposer = (viewModel, log) => "Notice.",
            });
            Root.Coordinator.OnMovieLoaded("SceneNotification", new FakeStoryNotice());
        }

        /// <summary>One with buttons, by the declaration of the game's own.</summary>
        private void AQuestionOfTheStorysComes()
        {
            var question = new FakeSceneNotification();
            Root.Catalog.Register(
                typeof(FakeSceneNotification).FullName!, Root.Catalog.Find("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")!);
            Root.Coordinator.OnMovieLoaded("SceneNotification", question);
            question.Tell = property => Root.Coordinator.OnViewModelPropertyChanged(question, property);
            question.ComesUp(new FakeSceneNotification.Words
            {
                Title = "Do you want to execute dey Tervagne?", Negative = "Forget It", Affirmative = "Execute Him",
            });
        }

        private sealed class FakeStoryNotice
        {
            public bool IsShown { get; private set; } = true;

            public void ExecuteClose() => IsShown = false;
        }

        /// <summary>The check start's own way to the console: once the main menu is narrated and its load is over, without a key.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_consoles_check_runs_by_itself_when_the_start_asks_for_it(bool asked)
        {
            if (asked)
            {
                _variables[ModRoot.ConsoleAtStartVariable] = "1";
            }

            _screens.IsLoading = true;
            BeforeTheConsolesKey();
            for (int frame = 0; frame < 5; frame++)
            {
                NextFrame();
            }

            Root.Catalog.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Main menu"));
            Root.Coordinator.OnMovieLoaded("InitialScreen", new FakeMenu());
            NextFrame();
            Assert.Empty(_console.Ran);
            Assert.Null(_console.Window);

            _screens.IsLoading = false;
            for (int frame = 0; frame < 10; frame++)
            {
                NextFrame();
            }

            Assert.Equal(asked ? 2 : 0, _console.Ran.Count);
            Assert.Null(_console.Window);
        }

        /// <summary>
        /// Round 153, by the approved plan: the options check start reads the Controls tab in
        /// the game, so a tab that cannot build its rows there shows in the first start.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_options_check_reads_the_Controls_tabs_first_key_and_counts_its_keys(bool asked)
        {
            if (asked)
            {
                _variables[ModRoot.OptionsAtStartVariable] = "1";
            }

            Root.BeforeInitialScreen();
            Root.Catalog.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Main menu"));
            Root.Coordinator.OnMovieLoaded("InitialScreen", new FakeMenu());
            for (int frame = 0; frame < 5; frame++)
            {
                NextFrame();
            }

            int keys = KeySlot.InRowOrder(KeyActions.All).Count;
            Assert.True(keys > 40, "Too few keys for the Controls tab: " + keys);
            string line = $"Options check: the Controls tab has {keys} keys; the first reads \"Objectives and hints: Ctrl plus O\".";
            Assert.Equal(asked ? 1 : 0, Logged(LogLevel.Info).Count(logged => logged == line));
        }

        /// <summary>
        /// The game's own keys on the Controls tab (round 156) are read from the game's own list,
        /// so the check start says how many it found there and how the first reads: none means
        /// that the game's list could not be read.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void The_options_check_counts_the_games_keys_on_the_Controls_tab_and_reads_the_first(bool listed)
        {
            _variables[ModRoot.OptionsAtStartVariable] = "1";
            if (listed)
            {
                _gameKeyOptions.Add("ActionCategory", GameKeyId.DropWeapon.Category, GameKeyId.DropWeapon.Number, GameKeyId.DropWeapon.Name, Key.G, "Drop Weapon");
                _gameKeyOptions.Add("ActionCategory", GameKeyId.Kick.Category, GameKeyId.Kick.Number, GameKeyId.Kick.Name, Key.E, "Kick");
                _gameKeyOptions.GroupNames["ActionCategory"] = "Action";
                _gameKeys.KeyTexts[Key.G] = "G";
                _gameKeyOptions.Descriptions[GameKeyId.DropWeapon] = "Drops the weapon in your hands.";
            }

            Root.BeforeInitialScreen();
            Root.Catalog.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Main menu"));
            Root.Coordinator.OnMovieLoaded("InitialScreen", new FakeMenu());
            for (int frame = 0; frame < 5; frame++)
            {
                NextFrame();
            }

            Assert.Contains(
                listed ? "Options check: the Controls tab has 2 keys of the game's; the first reads \"Drop Weapon: G\" under \"Action, the game's keys\", "
                    + "and Period on it \"Drops the weapon in your hands. The default is G.\""
                    : "Options check: the Controls tab has 0 keys of the game's: its own list could NOT be read.",
                Logged(LogLevel.Info));
        }

        /// <summary>The quiz would come up over the console, and its answers would be typed into the field.</summary>
        [Fact]
        public void The_quizs_keys_rest_while_the_console_is_up()
        {
            _location.IsAtMainMenu = true;
            BeforeTheConsolesKey();
            PressTheConsolesKey();
            int spoken = Spoken.Count;

            _input.Hold(Key.LeftControl, Key.LeftShift);
            _input.Press(Key.F11);
            NextFrame();

            Assert.Equal(0, _device.OpenCalls);
            Assert.Equal(spoken, Spoken.Count);
        }

        /// <summary>The console is a dialog of the game's, and to the player it is the mod's: the options name it.</summary>
        [Fact]
        public void The_options_do_not_open_over_the_console_and_say_so()
        {
            BeforeTheConsolesKey();
            PressTheConsolesKey();

            PressTheOptionsKey();

            Assert.Equal("Close the console first.", Spoken.Last());
            Assert.False(_modalHost.IsHeld);
            Assert.NotNull(_console.Window);
        }

        /// <summary>Off equals before: the key is the engine's alone, and the mod does not even look at it.</summary>
        [Fact]
        public void Switched_off_in_the_settings_the_engines_window_is_left_alone()
        {
            _file.Set(ModSettings.SpeakingConsoleKey, "false");
            BeforeTheConsolesKey();
            int spoken = Spoken.Count;

            PressTheConsolesKey();

            Assert.True(_engineConsole.IsOpen);
            Assert.Equal(0, _engineConsole.Switched);
            Assert.Null(_console.Window);
            Assert.Equal(spoken, Spoken.Count);
        }

        [Fact]
        public void The_row_of_the_console_gives_the_engines_window_back_and_takes_it_again_at_once()
        {
            BeforeTheConsolesKey();
            Root.Settings.Set(ModOptions.SpeakingConsole, "false");

            PressTheConsolesKey();
            Assert.True(_engineConsole.IsOpen);
            Assert.Null(_console.Window);

            PressTheConsolesKey();
            Assert.False(_engineConsole.IsOpen);
            Root.Settings.Set(ModOptions.SpeakingConsole, "true");
            NextFrame(); // Windows still tells of the keys that were tapped while nobody asked
            NextFrame();

            PressTheConsolesKey();
            Assert.False(_engineConsole.IsOpen);
            Assert.NotNull(_console.Window);
        }

        // ---- the end ----

        [Fact]
        public void At_the_end_the_keyboard_is_given_back_and_the_sound_device_closed()
        {
            _variables[ModRoot.SoundCheckAtStartVariable] = "1";
            Root.BeforeInitialScreen();
            PressTheOptionsKey();

            Assert.True(_modalHost.IsHeld);
            Assert.Equal(1, _device.OpenCalls);

            Root.CloseScreens();

            Assert.False(_modalHost.IsHeld);

            Root.Dispose();

            Assert.Equal(1, _device.CloseCalls);
        }

        /// <summary>The list closes as a screen that is open does, and not only its hold on the keyboard.</summary>
        [Fact]
        public void At_the_end_the_open_list_of_notices_closes_and_opens_nothing_more()
        {
            OpenTheNotices();
            Tap(Key.Down);
            Tap(Key.U);

            Root.CloseScreens();

            // Before any further frame: in one, a list without the keyboard would close by itself.
            Assert.False(_modalHost.IsHeld);
            Assert.Contains("List of notices closed.", Logged(LogLevel.Info));

            NextFrame();
            Assert.Empty(_onTheMap.PutAwayOnes);
        }

        /// <summary>A tour's game whose every read fails, as a course that fails does.</summary>
        private sealed class FailingTourGame : ITourGame
        {
            private readonly Action _onRead;

            internal FailingTourGame(Action onRead) => _onRead = onRead;

            internal int Reads { get; private set; }

            public bool IsMapUp => Fail<bool>();

            public bool IsIronman => Fail<bool>();

            public string TimeControl => Fail<string>();

            public bool IsQuestionUp => Fail<bool>();

            public int SavesRefused => Fail<int>();

            public string? Fault => Fail<string?>();

            public string? MapPopup => Fail<string?>();

            public IReadOnlyList<string> BarElements => Fail<IReadOnlyList<string>>();

            public string? Refusal(TourStop stop) => Fail<string?>();

            public void Open(TourStop stop) => Fail<bool>();

            public bool IsOpen(TourStop stop) => Fail<bool>();

            public bool Close(TourStop stop) => Fail<bool>();

            private T Fail<T>()
            {
                Reads++;
                _onRead();
                throw new InvalidOperationException("A planted failure of the tour's game.");
            }
        }
    }
}
