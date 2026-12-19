using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ViewModelCollection.Order;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The order bar of a scene: the battle order panel in words (Hooks/OrderPanelNarrator),
    /// an order's own line as it is given, the formations the player commands as the
    /// selection changes, and F1 to F9 where the scene has no orders. A part of the scene's
    /// behavior, which hands it the frame and the keys; cut from it whole in round 135.
    /// </summary>
    internal sealed class SceneOrders
    {
        private readonly Func<Mission> _mission;
        private readonly IScreenReaderService _screenReader;
        private readonly LogService _log;
        private readonly NarrationCoordinator? _coordinator;
        private readonly Func<bool> _narrationContextActive;

        /// <summary>The battle order panel in words (round 111): the cards, the sets, open and closed, an order's own line.</summary>
        private readonly OrderPanelNarrator _orderPanel;
        private bool _orderEventsSubscribed;
        private OrderController? _subscribedOrderController;

        /// <summary>Whether the formations the player commands are owed their line, and how it is said (Services/SelectionReadout).</summary>
        private readonly SelectionReadout _readout = new SelectionReadout();

        /// <param name="mission">The scene's mission, as the behavior has it at the moment of asking.</param>
        /// <param name="screenReader">The one way to speech.</param>
        /// <param name="keyboard">The keyboard, for the panel's own key.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="coordinator">The narration of the game's screens: the order overlay is one of them.</param>
        /// <param name="narrationContextActive">True while one of the game's screens has the keys.</param>
        /// <param name="gameKeys">The keys the game binds to its own actions now: the order panel's is one.</param>
        internal SceneOrders(
            Func<Mission> mission, IScreenReaderService screenReader, IInputSource keyboard, IGameKeyBindings gameKeys, LogService log,
            NarrationCoordinator? coordinator, Func<bool> narrationContextActive)
        {
            _mission = mission ?? throw new ArgumentNullException(nameof(mission));
            _screenReader = screenReader ?? throw new ArgumentNullException(nameof(screenReader));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _coordinator = coordinator;
            _narrationContextActive = narrationContextActive ?? throw new ArgumentNullException(nameof(narrationContextActive));
            _orderPanel = new OrderPanelNarrator(
                screenReader, keyboard, gameKeys, log, () => _coordinator?.TryGetOverlayViewModel(KnownScreens.OrdersOverlayName) as MissionOrderVM);
        }

        private Mission Mission => _mission();

        /// <summary>
        /// The order panel as it stands now, for the catalog's order overlay (Ctrl plus O):
        /// none before this scene's order events are subscribed, and none after its end
        /// (round 111). The catalog asks the game's scene for this behavior (round 132). Its
        /// line names the selection, which then owes no line of its own (round 154).
        /// </summary>
        internal OrderPanel? ReadOrderPanel()
        {
            OrderPanel? panel = _orderEventsSubscribed ? _orderPanel.Read(Mission) : null;
            _readout.Heard(panel);
            return panel;
        }

        /// <summary>Once, as the scene's navigator is made: the game's order events, which this scene then answers.</summary>
        internal void SubscribeOrderEvents()
        {
            if (!_orderEventsSubscribed)
            {
                // Static events on the order VMs: every order execution and every order-set
                // opening in this mission narrates itself. Unsubscribed on removal — a
                // leaked static handler would outlive the mission.
                _orderEventsSubscribed = true;
                OrderItemVM.OnExecuteOrder += HandleOrderExecuted;
            }
        }

        /// <summary>One frame of the scene, with the player alive: the panel's own frame, then the selection's readout.</summary>
        internal void Tick()
        {
            EnsureOrderControllerSubscription();
            AnnouncementPriority? readout = _readout.Take(_orderPanel.Tick(Mission));
            if (readout != null)
            {
                AnnounceFormations(readout.Value);
            }
        }

        /// <summary>The player is down: the panel forgets what is open and what was pressed.</summary>
        internal void Forget()
        {
            _orderPanel.Forget();
        }

        /// <summary>The scene ends: the game's events are given back.</summary>
        internal void Unsubscribe()
        {
            if (_orderEventsSubscribed)
            {
                _orderEventsSubscribed = false;
                OrderItemVM.OnExecuteOrder -= HandleOrderExecuted;
            }

            if (_subscribedOrderController != null)
            {
                _subscribedOrderController.OnSelectedFormationsChanged -= HandleFormationsChanged;
                _subscribedOrderController = null;
            }
        }

        /// <summary>
        /// An order was executed. Said by the order panel's narrator in the game's own
        /// words, which name the formations (round 111; "Ordered: X." until then).
        /// </summary>
        private void HandleOrderExecuted(OrderItemVM order)
        {
            _orderPanel.OnOrderExecuted(order);
        }

        private void HandleFormationsChanged()
        {
            _readout.Changed(); // read the selection next tick, after it settles
        }

        private void EnsureOrderControllerSubscription()
        {
            if (_subscribedOrderController != null)
            {
                return;
            }

            OrderController? controller = Mission?.PlayerTeam?.PlayerOrderController;
            if (controller != null)
            {
                _subscribedOrderController = controller;
                controller.OnSelectedFormationsChanged += HandleFormationsChanged;
                _log.Debug("Player order controller subscribed for formation narration.");
            }
        }

        private void AnnounceFormations(AnnouncementPriority priority)
        {
            if (_narrationContextActive())
            {
                // A screen owns the keyboard, so the order bar is not what the player is
                // looking at. The Order of Battle rewrites the order controller's selection
                // as a side effect of its OWN hero selection (decompile v1.4.8:
                // OrderOfBattleVM.SelectHeroItem -> DeselectAllFormations -> the deployment
                // handler's clearFormationSelection delegate), which fired this readout
                // 6 ms after our "Gudra, selected" and cut it off (field round 69). The
                // screen's rows narrate that state; readouts resume once it closes.
                _log.Debug("Formation readout suppressed: a screen owns the keyboard.");
                return;
            }

            OrderController? controller = _subscribedOrderController;
            if (controller == null)
            {
                return;
            }

            // Named and counted as the panel's cards are: OrderPanelWords holds the rule.
            var selected = new List<(string Name, int Units, bool PlayerInIt)>();
            foreach (Formation? formation in controller.SelectedFormations)
            {
                if (formation == null)
                {
                    continue;
                }

                selected.Add((CamelCase.Split(formation.FormationIndex.ToString()), formation.CountOfUnits, formation.IsPlayerTroopInFormation));
            }

            _screenReader.Announce(OrderPanelWords.Commanding(selected, OrderPanelNarrator.PlayerSteers(Mission)), priority);
        }

        /// <summary>F1 to F9 in a scene without battle orders.</summary>
        internal void OrderKey()
        {
            if (_coordinator?.HasLiveOverlayNamed("Orders") != true)
            {
                // No order UI in this mission (training field, town walks): label the
                // dead keys honestly. In battles the order system narrates itself.
                _screenReader.Announce(OrderPanelWords.NoBattleOrders, AnnouncementPriority.Normal);
            }
        }
    }
}
