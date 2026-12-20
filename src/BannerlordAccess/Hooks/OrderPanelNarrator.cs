using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ViewModelCollection.Order;
using TaleWorlds.MountAndBlade.ViewModelCollection.Order.Visual;

namespace BannerlordAccess.Hooks
{
    /// <summary>
    /// The battle order panel, read from the game and spoken (round 111, the user's ask: to let
    /// Backspace read the formation cards, and to make the whole panel generally
    /// accessible). Game-facing: manual-test territory. Its words and its rule for
    /// when to speak are pure and tested (<see cref="OrderPanelWords"/>,
    /// <see cref="OrderPanelWatch"/>).
    ///
    /// What it adds to the order narration there was (decompiled v1.5.7,
    /// MissionOrderVM and GauntletOrderUIHandler):
    ///
    ///  - The panel's own key, Backspace by default, opened the panel without a word.
    ///    Now: "Orders open", a card for each formation, and the order sets with their
    ///    keys. The second press, or Escape: "Orders closed."
    ///  - The cards. A sighted player sees, for each formation, the digit that selects
    ///    it, its troops by kind, morale, ammunition and its captain. They are read
    ///    live from the formations with the calls the game's own cards use: the
    ///    panel's view model refreshes morale and ammunition only while it is shown.
    ///  - An opened set marks what the selected formations are doing ("Charge,
    ///    active"), and names each order's real key: Return sits at the end of a set
    ///    and is on the back key, F9, wherever it stands in the list.
    ///  - The back key inside a set was silent. Now it reads the sets again.
    ///  - An executed order is said in the game's own words, which name the formations
    ///    ("Infantry, Archers: Charge"). The game writes that very line into its
    ///    message log as well. For most orders it is said here first, letter for letter
    ///    the same, and the repeat falls away by itself. Not for Move, Charge and Engage:
    ///    for those the game's troop controller writes its line inside the order, before
    ///    the event this class listens to (MissionOrderTroopControllerVM, v1.5.7), so the
    ///    game's line is spoken first and this one interrupts it a few milliseconds
    ///    later (round 134, the owner's log). Whether that is heard twice is a field test.
    ///  - Ctrl plus O reads the cards and sets at any time, without opening the panel.
    /// </summary>
    internal sealed class OrderPanelNarrator
    {
        private static readonly FormationClass[] CardKinds =
        {
            FormationClass.Infantry, FormationClass.Ranged, FormationClass.Cavalry, FormationClass.HorseArcher,
        };

        private readonly IScreenReaderService _speech;
        private readonly IInputSource _keyboard;
        private readonly IGameKeyBindings _gameKeys;
        private readonly LogService _log;
        private readonly Func<MissionOrderVM?> _panel;
        private readonly OrderPanelWatch _watch = new OrderPanelWatch();
        private OrderSetVM? _openSet;
        private bool _orderedSinceLastFrame;
        private readonly LogOnce _once;

        /// <param name="keyboard">The keyboard, asked for the key the game binds to its panel.</param>
        /// <param name="gameKeys">The key the game binds to its panel now: a player can move it to any key, at any time.</param>
        /// <param name="panel">The game's order panel while there is one in this mission, else null.</param>
        public OrderPanelNarrator(
            IScreenReaderService speech, IInputSource keyboard, IGameKeyBindings gameKeys, LogService log, Func<MissionOrderVM?> panel)
        {
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
            _gameKeys = gameKeys ?? throw new ArgumentNullException(nameof(gameKeys));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = new LogOnce(_log);
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
        }

        /// <summary>
        /// One frame of the mission, with the player alive. What the panel said in it decides
        /// the selection readout that may follow in the same frame (Services/SelectionReadout).
        /// </summary>
        public OrderPanelLine Tick(Mission mission)
        {
            try
            {
                MissionOrderVM? panel = _panel();
                if (panel == null || mission == null)
                {
                    Forget();
                    return OrderPanelLine.None;
                }

                bool shown = panel.IsToggleOrderShown;
                bool ordered = _orderedSinceLastFrame;
                _orderedSinceLastFrame = false;
                OrderPanelChange change = _watch.Observe(shown, PanelKeyPressed(), ordered);

                OrderSetVM? set = shown ? panel.SelectedOrderSet : null;
                OrderSetVM? before = _openSet;
                _openSet = set;

                if (change == OrderPanelChange.Opened)
                {
                    _speech.Announce(
                        OrderPanelWords.PanelOpened(ReadCards(mission), ReadSets(panel)), AnnouncementPriority.Interrupt);
                    return OrderPanelLine.WithTheSelection;
                }

                if (change == OrderPanelChange.Closed)
                {
                    _speech.Announce(OrderPanelWords.Closed, AnnouncementPriority.Interrupt);
                    return OrderPanelLine.Other;
                }

                if (!ReferenceEquals(set, before))
                {
                    if (set != null && !set.HasSingleOrder)
                    {
                        _speech.Announce(DescribeSet(set), AnnouncementPriority.Interrupt);
                        return OrderPanelLine.Other;
                    }

                    if (set == null && before != null && shown && !ordered)
                    {
                        // The back key inside a set: the panel is at its top again.
                        _speech.Announce("Back. " + OrderPanelWords.Sets(ReadSets(panel)) + ".", AnnouncementPriority.Interrupt);
                        return OrderPanelLine.Other;
                    }
                }

                return OrderPanelLine.None;
            }
            catch (Exception exception)
            {
                _once.Error("Reading the order panel failed (further failures suppressed).", exception);
                return OrderPanelLine.None;
            }
        }

        /// <summary>An order was executed: said in the game's own words where it has them.</summary>
        public void OnOrderExecuted(OrderItemVM order)
        {
            _orderedSinceLastFrame = true;
            try
            {
                if (order == null || order.Order is ReturnVisualOrder)
                {
                    return;
                }

                string? gamesOwnLine = GamesOwnLine(order);
                string name = order.Name ?? string.Empty;
                if (gamesOwnLine == null && string.IsNullOrWhiteSpace(name))
                {
                    return;
                }

                string line = OrderPanelWords.Executed(gamesOwnLine, name);
                _log.Debug($"Order executed: {line}");
                _speech.Announce(line, AnnouncementPriority.Interrupt);
            }
            catch (Exception exception)
            {
                _once.Error("Saying an executed order failed (further failures suppressed).", exception);
            }
        }

        /// <summary>The cards and the sets as they stand now, whether the panel is open or not; null where there is no panel.</summary>
        public OrderPanel? Read(Mission? mission)
        {
            try
            {
                MissionOrderVM? panel = _panel();
                return panel == null || mission == null
                    ? null
                    : new OrderPanel(ReadCards(mission), ReadSets(panel));
            }
            catch (Exception exception)
            {
                _once.Error("Reading the order panel for its overview failed (further failures suppressed).", exception);
                return null;
            }
        }

        /// <summary>The player is down, or the mission is over: nothing is open, nothing was pressed.</summary>
        public void Forget()
        {
            _watch.Forget();
            _openSet = null;
            _orderedSinceLastFrame = false;
        }

        /// <summary>
        /// The line the game itself writes for an executed order (MissionOrderVM.
        /// DisplayOrderMessage): the selected formations by their kind, a colon, the
        /// order's name after its state was refreshed. Null where the game writes none.
        /// </summary>
        private string? GamesOwnLine(OrderItemVM order)
        {
            MissionOrderVM? panel = _panel();
            if (panel?.TroopController?.TroopList == null)
            {
                return null;
            }

            var names = new List<TextObject>();
            foreach (OrderTroopItemVM item in panel.TroopController.TroopList)
            {
                if (item != null && item.IsSelected)
                {
                    names.Add(item.GetVisibleNameOfFormationForMessage());
                }
            }

            if (names.Count == 0)
            {
                return null;
            }

            order.RefreshState();
            var text = new TextObject("{=ApD0xQXT}{STR1}: {STR2}");
            text.SetTextVariable("STR1", GameTexts.GameTextHelper.MergeTextObjectsWithComma(names, includeAnd: false));
            text.SetTextVariable("STR2", order.Name);
            return text.ToString();
        }

        /// <summary>
        /// A card for each formation that gets one on the panel (MissionOrderTroopControllerVM.
        /// UpdateTroops: troops in it besides the player), in the order of their digits.
        /// </summary>
        private List<FormationCard> ReadCards(Mission mission)
        {
            var cards = new List<FormationCard>();
            Team? team = mission.PlayerTeam;
            OrderController? controller = team?.PlayerOrderController;
            if (team == null)
            {
                return cards;
            }

            bool playerSteers = PlayerSteers(mission);
            foreach (Formation formation in team.FormationsIncludingEmpty)
            {
                if (formation == null
                    || !OrderPanelWords.HasCard(formation.CountOfUnits, formation.IsPlayerTroopInFormation, playerSteers))
                {
                    continue;
                }

                var kinds = new List<(string, int)>();
                foreach (FormationClass kind in CardKinds)
                {
                    int count = formation.GetCountOfUnitsBelongingToLogicalClass(kind);
                    string? word = OrderPanelWords.KindWord((int)kind);
                    if (count > 0 && word != null)
                    {
                        kinds.Add((word, count));
                    }
                }

                cards.Add(new FormationCard(
                    OrderPanelWords.FormationKey(_gameKeys, formation.Index),
                    kinds,
                    formation.CountOfUnits,
                    ReadMorale(formation),
                    ReadAmmunition(formation),
                    formation.Captain != null && !formation.Captain.IsMainAgent ? formation.Captain.Name : null,
                    controller != null && controller.IsFormationListening(formation)));
            }

            return cards;
        }

        /// <summary>
        /// The game's test for the player's own formation on the panel
        /// (MissionOrderTroopControllerVM.UpdateTroops, v1.5.7): the player has no body, or steers their own.
        /// </summary>
        internal static bool PlayerSteers(Mission mission)
        {
            Agent? main = mission?.MainAgent;
            return main == null || main.Controller == AgentControllerType.Player;
        }

        private static int? ReadMorale(Formation formation)
        {
            var model = MissionGameModels.Current?.BattleMoraleModel;
            return model == null ? (int?)null : (int)model.GetAverageMorale(formation);
        }

        /// <summary>The ammunition bar's number, by the game's own sum over the formation's troops; null for a formation that does not shoot.</summary>
        private static int? ReadAmmunition(Formation formation)
        {
            if (!(formation.QuerySystem.RangedUnitRatio > 0f) && !(formation.QuerySystem.RangedCavalryUnitRatio > 0f))
            {
                return null;
            }

            int current = 0;
            int max = 0;
            formation.ApplyActionOnEachUnit(agent =>
            {
                if (agent == null || agent.IsMainAgent)
                {
                    return;
                }

                for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
                {
                    MissionWeapon weapon = agent.Equipment[slot];
                    if (!weapon.IsEmpty && weapon.CurrentUsageItem != null && weapon.CurrentUsageItem.IsRangedWeapon)
                    {
                        current += agent.Equipment.GetAmmoAmount(slot);
                        max += agent.Equipment.GetMaxAmmo(slot);
                        break;
                    }
                }
            });

            return max > 0 ? (int)Math.Round(100.0 * current / max) : (int?)null;
        }

        private List<(string, string)> ReadSets(MissionOrderVM panel)
        {
            var sets = new List<(string, string)>();
            if (panel.OrderSets == null)
            {
                return sets;
            }

            for (int index = 0; index < panel.OrderSets.Count; index++)
            {
                OrderSetVM set = panel.OrderSets[index];
                if (set == null)
                {
                    continue;
                }

                set.RefreshState();
                if (!string.IsNullOrWhiteSpace(set.Name))
                {
                    sets.Add((OrderPanelWords.KeyNow(_gameKeys, Shown(set.ShortcutKey?.KeyID), index), set.Name));
                }
            }

            return sets;
        }

        /// <summary>
        /// The key an item of the panel shows, by the name of the game's key code
        /// (InputKeyItemVM.GetKeyId, read from the game's code, v1.5.7); none where it shows none.
        /// </summary>
        private static Abstractions.Key? Shown(string? keyId) =>
            !string.IsNullOrWhiteSpace(keyId) && Enum.TryParse(keyId!.Trim(), out InputKey key) && key != InputKey.Invalid
                ? GameInputSource.Of(key)
                : (Abstractions.Key?)null;

        private string DescribeSet(OrderSetVM set)
        {
            var orders = new List<(string, string, string)>();
            for (int index = 0; index < set.Orders.Count; index++)
            {
                OrderItemVM order = set.Orders[index];
                if (order == null || string.IsNullOrWhiteSpace(order.Name))
                {
                    continue;
                }

                order.RefreshState();
                // Return is on its own key, wherever it stands in the list.
                Abstractions.Key? shown = Shown(order.ShortcutKey?.KeyID);
                string key = OrderPanelWords.KeyNow(
                    _gameKeys, shown, shown == null && order.Order is ReturnVisualOrder ? OrderPanelWords.ReturnIndex : index);
                orders.Add((key, order.Name, order.SelectionState ?? string.Empty));
            }

            return OrderPanelWords.SetOpened(set.Name ?? string.Empty, orders);
        }

        /// <summary>
        /// Whether the panel's own key went down in this frame, on the key the game binds to it
        /// now (round 153): read at each frame, as a player can move it in the game's options
        /// during a scene. Where the game binds it to nothing, there is no key; where the game
        /// cannot be read, Backspace, its key at the start.
        /// </summary>
        private bool PanelKeyPressed()
        {
            if (!_gameKeys.TryRead(GameKeyId.ViewOrders, out Abstractions.Key? key))
            {
                key = GameInputSource.Of(InputKey.BackSpace);
            }

            return key != null && _keyboard.IsKeyPressed(key.Value);
        }
    }
}
