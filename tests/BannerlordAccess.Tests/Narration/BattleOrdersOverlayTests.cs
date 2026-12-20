using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The battle order panel as it introduces itself. The real registration runs through the
    /// real coordinator here. The game loads the panel as the scene comes up, with no troop in it
    /// yet. Once they stand, it loads the bar anew; its radial menu it keeps, and only the mark of
    /// the deployment goes (MissionGauntletSingleplayerOrderUIHandler, v1.5.7).
    /// </summary>
    public class BattleOrdersOverlayTests : ScreenBuilderTests
    {
        private const string PanelType = "TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM";

        private const string HowToGetThere =
            " Backspace opens and closes the order panel. Digits select formations. F9 goes back inside a set.";

        [StandsFor(PanelType)]
        private sealed class FakeOrders
        {
            public bool IsDeployment { get; set; }

            public List<FakeSet> OrderSets { get; } = new List<FakeSet>();

            public FakeTroops TroopController { get; } = new FakeTroops();
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.OrderSetVM")]
        private sealed class FakeSet
        {
            public string? Name { get; set; }
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderTroopControllerVM")]
        private sealed class FakeTroops
        {
            public bool IsTransferActive { get; set; }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeOrders _orders = new FakeOrders();
        private readonly List<FormationCard> _cards = new List<FormationCard>();
        private bool _sceneReadsThePanel = true;
        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();
        private readonly NarrationCoordinator _coordinator;

        public BattleOrdersOverlayTests()
        {
            var real = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(
                real, new ModSettings(), noGame, noGame, noGame, noGame,
                () => _sceneReadsThePanel ? new OrderPanel(_cards, new (string, string)[0]) : null,
                keys: new KeyBindings(KeyActions.All, _game));
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeOrders).FullName!, real.Find(PanelType)!);
            _coordinator = new NarrationCoordinator(_reader, registry, Log);
        }

        private string Said(Action whatHappens)
        {
            int before = _reader.Announced.Count;
            whatHappens();
            _coordinator.SpeakOverlaysThatChanged();
            return string.Join(" | ", _reader.Announced.Skip(before).Select(line => line.Text));
        }

        private void TheTroopsStand() => _cards.Add(new FormationCard(
            "1", new[] { ("Infantry", 11) }, 11, morale: 51, ammunitionPercent: null, captain: null, selected: false));

        private void TheDeploymentEnds()
        {
            _orders.IsDeployment = false;
            _coordinator.OnViewModelPropertyChanged(_orders, "IsDeployment");
        }

        private const string WithTroops = "Battle orders. 1: Infantry 11, morale 51. None selected." + HowToGetThere;

        /// <summary>From a log (round 149): "No troops to command." came first in each battle, before the troops did.</summary>
        [Fact]
        public void The_panel_is_said_once_the_troops_are_there_and_not_before()
        {
            Assert.Equal("", Said(() => _coordinator.OnMovieLoaded("OrderBar", _orders)));

            TheTroopsStand();
            Assert.Equal(WithTroops, Said(() =>
            {
                _coordinator.OnMovieReleased(_orders);
                _coordinator.OnMovieLoaded("OrderBar", _orders);
            }));
        }

        [Fact]
        public void After_a_deployment_it_is_said_once_whether_the_game_loads_the_panel_anew_or_keeps_it()
        {
            _orders.IsDeployment = true;
            Assert.Equal("", Said(() => _coordinator.OnMovieLoaded("OrderRadial", _orders)));

            TheTroopsStand();
            Assert.Equal(WithTroops, Said(TheDeploymentEnds));

            _orders.IsDeployment = true;
            Assert.Equal(WithTroops, Said(() =>
            {
                TheDeploymentEnds();
                _coordinator.OnMovieReleased(_orders);
                _coordinator.OnMovieLoaded("OrderBar", _orders);
            }));
        }

        [Fact]
        public void The_key_for_the_objectives_reads_the_panel_without_troops_too()
        {
            _coordinator.OnMovieLoaded("OrderBar", _orders);

            Assert.Equal("Battle orders. No troops to command." + HowToGetThere, Said(() => _coordinator.AnnounceOverlays()));
        }

        /// <summary>Where the mod has no hand in the scene, the panel's own sets are read.</summary>
        [Fact]
        public void Without_the_scenes_reader_the_sets_are_read()
        {
            _sceneReadsThePanel = false;
            _orders.OrderSets.Add(new FakeSet { Name = "Movement" });
            _orders.OrderSets.Add(new FakeSet { Name = "Line" });

            Assert.Equal(
                "Battle orders. F1 Movement, F2 Line. F9 goes back. Digits select formations.",
                Said(() => _coordinator.OnMovieLoaded("OrderBar", _orders)));
        }

        /// <summary>Round 156: there too, the sets' keys and the keys after them are the ones the game binds now.</summary>
        [Fact]
        public void Without_the_scenes_reader_the_keys_are_the_ones_the_game_binds_now()
        {
            _sceneReadsThePanel = false;
            _orders.OrderSets.Add(new FakeSet { Name = "Movement" });
            _orders.OrderSets.Add(new FakeSet { Name = "Line" });
            _game.Keys[GameKeyId.Orders[0]] = Key.Q;
            _game.KeyTexts[Key.Q] = "Q";
            _game.Keys[GameKeyId.Orders[1]] = null;
            _game.Keys[GameKeyId.Orders[OrderPanelWords.ReturnIndex]] = Key.F10;
            _game.KeyTexts[Key.F10] = "F10";
            _game.Keys[GameKeyId.Hearers[1]] = Key.N;

            Assert.Equal(
                "Battle orders. Q Movement, Line. F10 goes back. Each formation's key selects it.",
                Said(() => _coordinator.OnMovieLoaded("OrderBar", _orders)));
        }
    }
}
