using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests
{
    /// <summary>
    /// The root built from fakes, as the start builds it from the game's side, and run frame by
    /// frame: the base of the classes whose tests need the whole of it. What more than one of
    /// them sets up stands here as well.
    /// </summary>
    public abstract class ModRootHarness : IDisposable
    {
        private protected const string FleetRefusal = "The fleet cannot be shown here.";
        private protected const float Frame = 0.016f;

        private protected readonly FakeLogSink _sink = new FakeLogSink();
        private protected readonly FakeClock _clock = new FakeClock();
        private protected readonly FakeSpeechProvider _speech = new FakeSpeechProvider();
        private protected readonly FakeInputSource _input = new FakeInputSource();
        private protected readonly FakeKeyboardFilter _filter = new FakeKeyboardFilter();
        private protected readonly FakeGameKeyBindings _gameKeys = new FakeGameKeyBindings();
        private protected readonly FakeGameLocation _location = new FakeGameLocation();
        private protected readonly FakeAudioDevice _device = new FakeAudioDevice();
        private protected readonly FakeModalHost _modalHost = new FakeModalHost();
        private protected readonly FakeGameScreens _screens = new FakeGameScreens();
        private protected readonly FakeKeyPressTiming _timing = new FakeKeyPressTiming();
        private protected readonly FakeGameActions _game = new FakeGameActions();
        private protected readonly FakeTroopPopup _troops = new FakeTroopPopup();
        private protected readonly FakeMapTravelProvider _travel = new FakeMapTravelProvider();
        private protected readonly FakeMapLookupProvider _camera = new FakeMapLookupProvider();
        private protected readonly FakeWaitMenu _waitMenu = new FakeWaitMenu();
        private protected readonly FakePlayerSiege _siege = new FakePlayerSiege();
        private protected readonly FakeMapNotices _onTheMap = new FakeMapNotices();
        private protected readonly FakeArmyPanel _army = new FakeArmyPanel();
        private protected readonly FakeEngineConsole _engineConsole = new FakeEngineConsole();
        private protected readonly FakeTextCaret _caret = new FakeTextCaret();
        private protected readonly FakeConsoleGame _console;
        private protected readonly FakeGameKeyOptions _gameKeyOptions;
        private protected readonly Dictionary<string, string> _variables = new Dictionary<string, string>();
        private protected readonly List<string> _renderings = new List<string>();
        private protected ModSettings _file = new ModSettings();
        private protected Exception? _unreadable;

        /// <summary>keys.txt as it is now: null where there is none.</summary>
        private protected string? _keys;

        /// <summary>Why keys.txt cannot be read, where it cannot.</summary>
        private protected Exception? _keysUnreadable;
        private protected ModRoot? _root;

        private protected ModRootHarness()
        {
            _game.Texts[SceneMessageMutes.FleetRefusalTextId] = FleetRefusal;
            _console = new FakeConsoleGame(() => Root.Coordinator);
            _gameKeyOptions = new FakeGameKeyOptions(_gameKeys);
        }

        public void Dispose() => _root?.Dispose();

        private protected ModRoot Root => _root ??= new ModRoot(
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

        private protected List<string> Spoken => _speech.Spoken.Select(line => line.Text).ToList();

        private protected List<string> Logged(LogLevel level) =>
            _sink.Entries.Where(entry => entry.Level == level).Select(entry => entry.Message).ToList();

        /// <summary>Ctrl plus F11, the options screen's key, and the frame it is read in.</summary>
        private protected void PressTheOptionsKey()
        {
            _input.Hold(Key.LeftControl);
            _input.Press(Key.F11);
            NextFrame();
        }

        /// <summary>One frame, a second after the last: past the time in which a repeated line is left unsaid. The game reads its keyboard in it before the mod's turn comes.</summary>
        private protected void NextFrame(float length = Frame)
        {
            _clock.Advance(TimeSpan.FromSeconds(1));
            _filter.Frame();
            Root.Tick(length);
        }

        /// <summary>The frames of so many seconds, and one more.</summary>
        private protected void Wait(float seconds)
        {
            for (float passed = 0f; passed < seconds + Frame; passed += Frame)
            {
                NextFrame();
            }
        }

        /// <summary>A key goes down in one frame, and comes up in the next.</summary>
        private protected void Tap(Key key)
        {
            _input.Press(key);
            NextFrame();
            _input.Press();
            NextFrame();
        }

        // ---- what the game shows ----

        /// <summary>The game shows its main menu, speech is ready, and one frame has passed there.</summary>
        private protected void ArriveAtTheMainMenu()
        {
            Root.BeforeInitialScreen();
            _location.IsAtMainMenu = true;
            NextFrame();
        }

        /// <summary>The list of the map's notices, open over two of them.</summary>
        private protected void OpenTheNotices()
        {
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _onTheMap.Add("RansomOfferMapNotification", "Ransom Offer", "A courier waits.");
            _location.IsOnCampaignMap = true;
            Root.BeforeInitialScreen();
            Tap(Key.Slash);
        }

        /// <summary>A menu that covers the map, with its way out.</summary>
        private protected static FakeGameMenuVM ATownsMenu()
        {
            var menu = new FakeGameMenuVM { TitleText = "Town Center", ContextText = "You have arrived." };
            menu.ItemList.Add(new FakeGameMenuItemVM("Leave", leaves: true));
            return menu;
        }

        private protected const string GameMenu = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";

        private protected FakeGameMenuVM? _menu;

        /// <summary>The siege's menu, up on the campaign map with time running, its first option in focus.</summary>
        private protected FakeGameMenuItemVM OnTheFirstOptionOfASiege(bool isEnabled)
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

        /// <summary>The campaign map is up and has been the player's for a while: whoever comes into sight now is new.</summary>
        private protected void OnTheCampaignMap()
        {
            Root.BeforeInitialScreen();
            _location.IsOnCampaignMap = true;
            Root.MapScreenPushed();
            for (int frame = 0; frame < 100; frame++)
            {
                NextFrame();
            }
        }

        private protected void ComesIntoSight(string id, string name, PartyType type)
        {
            _travel.Parties[id] = new MapParty(name, type, isInAnArmy: false);
            _travel.InSight.Add(id);
        }

        private protected void TheGameLoads(string screen, object viewModel)
        {
            Root.Catalog.Register(viewModel.GetType().FullName!, Root.Catalog.Find(screen)!);
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("a scene's part", viewModel);
            NextFrame();
        }

        /// <summary>The narration knows the fake of the game's dialog for a text as it knows the game's own, and speech is ready.</summary>
        private protected void BeforeTheConsolesKey()
        {
            Root.Catalog.Register(
                typeof(FakeTextDialog).FullName!,
                Root.Catalog.Find("TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM")!);
            Root.BeforeInitialScreen();
            NextFrame();
        }

        /// <summary>Alt plus Tilde, held until it is sure what that did. The engine's window opens and shuts with it, and hides the keys while it is open.</summary>
        private protected void PressTheConsolesKey()
        {
            _engineConsole.Frame(Key.LeftAlt, Key.Tilde);
            for (int frame = 0; frame < EngineConsoleWatch.FramesToBeSure; frame++)
            {
                NextFrame();
            }

            _engineConsole.Frame();
            NextFrame();
        }

        /// <summary>
        /// A start that asks for both checks, run until both are long over. One key of the game's,
        /// the console's commands and a text field are there for the checks to read, and the
        /// keyboard is with the mod's own layer while its options are open, as in the game.
        /// </summary>
        private protected void RunAStartWithBothChecks()
        {
            _variables[ModRoot.OptionsAtStartVariable] = "1";
            _variables[ModRoot.ConsoleAtStartVariable] = "1";
            _gameKeyOptions.Add("ActionCategory", GameKeyId.DropWeapon.Category, GameKeyId.DropWeapon.Number, GameKeyId.DropWeapon.Name, Key.G, "Drop Weapon");
            _gameKeyOptions.GroupNames["ActionCategory"] = "Action";
            _gameKeys.KeyTexts[Key.G] = "G";
            _gameKeyOptions.Descriptions[GameKeyId.DropWeapon] = "Drops the weapon in your hands.";
            _console.Commands = new[] { "campaign.show", "config.cheat_mode", "dotnet.show_version" };
            _console.Answer = command => command == ConsoleCheck.ManagedCommand ? ".NET 6" : "Unknown command.";
            _caret.Field = new CaretState("config.cheat_mode", 17);
            _screens.KeyboardOwner = "MainMenu";
            _modalHost.OnTaken = () => _screens.KeyboardOwner = "BannerlordAccessModal";
            _modalHost.OnReleased = () => _screens.KeyboardOwner = "MainMenu";
            _location.IsAtMainMenu = true;

            BeforeTheConsolesKey();
            Root.Catalog.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Main menu"));
            Root.Coordinator.OnMovieLoaded("InitialScreen", new FakeMenu());
            for (int frame = 0; frame < 30; frame++)
            {
                NextFrame();
            }
        }

        private protected sealed class FakeMenu
        {
        }

        /// <summary>A tour's game whose every read fails, as a course that fails does.</summary>
        private protected sealed class FailingTourGame : ITourGame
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
