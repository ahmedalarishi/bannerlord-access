using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Trade v2 (user design): both sides in one list — the other side's goods, then your
    /// items. Space transfers one in the row's own direction (buy from their row, sell from
    /// yours) and says that it moved, since nothing is bought before Enter (rounds
    /// 147 and 149); Right always moves one TOWARD you, Left always gives one back,
    /// and both read the row again.
    /// The game's own SellItem/BuyItem redirect across sides by item element
    /// (decompile-verified: a sell invoked on a merchant row sells from the
    /// player's stock, clamped to what is owned) — rows the other side has none
    /// of refuse honestly instead of issuing a doomed transfer.
    /// Every row has an identity (round 130, the owner's choice): the game takes a row
    /// away at once when its last one moves, and the cursor then stays in the gap it
    /// left, as in the smithy, instead of standing on the row that moved up into it.
    /// One small function a section since round 137 (step 8 of docs/PLAN-2026-12.md), each
    /// moved whole out of the one method that built the list before; it reads the game
    /// through the short names of <see cref="ScreenRows"/>, as the smithy does.
    /// </summary>
    internal sealed class TradeList : ScreenRows
    {
        // The game's filter state is READABLE (ActiveFilterIndex) and filtering
        // marks items with IsFiltered rather than removing them from the lists
        // (decompile-verified ProcessFilter — the field round where changing the
        // category changed nothing audible). CORRECTION (round 60): the inventory
        // has NO keyboard filter keys — Q/E are the game's CHARACTER switch here
        // (GauntletInventoryScreen tick, decompile-verified) — so this row is the
        // only keyboard path to the filters.
        // The game's own order and numbers (round 130): ProcessFilter writes the
        // Filters enum into ActiveFilterIndex, and Inventory.xml lays the buttons
        // out in that order (read from the game, v1.5.7). An entry's place here is
        // that number.
        private static readonly (string Label, string Method)[] Filters =
        {
            ("Everything", "ExecuteFilterNone"),
            ("Weapons", "ExecuteFilterWeapons"),
            ("Shields and ranged", "ExecuteFilterShieldsAndRanged"),
            ("Armors", "ExecuteFilterArmors"),
            ("Mounts", "ExecuteFilterMounts"),
            ("Miscellaneous", "ExecuteFilterMisc"),
        };

        /// <summary>The equipped slots, as the game's view model names them, each with its spoken label.</summary>
        private static readonly (string SlotProperty, string Label)[] Slots =
        {
            ("CharacterHelmSlot", "Head"), ("CharacterCloakSlot", "Cape"),
            ("CharacterTorsoSlot", "Body"), ("CharacterGloveSlot", "Gloves"),
            ("CharacterBootSlot", "Boots"), ("CharacterWeapon1Slot", "Weapon 1"),
            ("CharacterWeapon2Slot", "Weapon 2"), ("CharacterWeapon3Slot", "Weapon 3"),
            ("CharacterWeapon4Slot", "Weapon 4"), ("CharacterBannerSlot", "Banner"),
            ("CharacterMountSlot", "Mount"), ("CharacterMountArmorSlot", "Mount armor"),
        };

        /// <summary>The game's two buttons that move everything, which A and D press too.</summary>
        internal static readonly BulkMove[] BulkMoves =
        {
            new BulkMove("ExecuteBuyAllItems", (viewModel, log) => new TradeList(viewModel, log).WatchAll(theirSide: true)),
            new BulkMove("ExecuteSellAllItems", (viewModel, log) => new TradeList(viewModel, log).WatchAll(theirSide: false)),
        };

        private readonly object _viewModel;

        /// <summary>What U does on an animal. Null while that is switched off, as it is since round 166 (<see cref="ModSettings.AnimalSlaughterKey"/>).</summary>
        private readonly AnimalSlaughter? _slaughter;

        internal TradeList(object viewModel, LogService log, bool animalSlaughter = false)
            : base(log)
        {
            _viewModel = viewModel;
            _slaughter = animalSlaughter ? new AnimalSlaughter(viewModel, log) : null;
        }

        /// <summary>The rows, made anew from the screen at each read: the three control rows, the other side's goods, your items, what is equipped.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow> { FilterRow(), EquipmentSetRow(), EquippingRow() };
            AddTheirGoods(rows);
            AddYourItems(rows);
            AddEquipped(rows);
            return rows;
        }

        private PanelRow FilterRow()
        {
            return new PanelRow(
                text: () => $"Filter: {Filters[FilterIndex()].Label}, {FilterIndex() + 1} of {Filters.Length}",
                adjust: direction =>
                {
                    int target = ((FilterIndex() + direction) % Filters.Length + Filters.Length)
                        % Filters.Length;
                    Run(_viewModel, Filters[target].Method);
                    return $"Filter: {Filters[FilterIndex()].Label}";
                },
                refusal: () => NoActionHere,
                identity: "filter");
        }

        private PanelRow EquipmentSetRow()
        {
            return new PanelRow(
                text: () => $"Equipment set: {EquipmentSetName()}",
                adjust: direction =>
                {
                    // battle -> civilian -> stealth, the game's own three sets
                    // (War Sails; ExecuteSelect*Outfit decompile-verified).
                    string[] order = { "battle", "civilian", "stealth" };
                    int current = Array.IndexOf(order, EquipmentSetName());
                    int target = ((current + direction) % order.Length + order.Length) % order.Length;
                    string method = target switch
                    {
                        1 => "ExecuteSelectCivilianOutfit",
                        2 => "ExecuteSelectStealthOutfit",
                        _ => "ExecuteSelectBattleOutfit",
                    };
                    Run(_viewModel, method);
                    return $"Equipment set: {EquipmentSetName()}";
                },
                refusal: () => NoActionHere,
                identity: "set");
        }

        // Whose equipment the Equipped section and U act on — the game's own
        // character selector (the sighted top-center dropdown; equipping a
        // companion means selecting them here first). The game's Q and E
        // drive the same selector natively, so the switch announcement rides
        // the CurrentCharacterName change event for both paths — the row's
        // own adjust stays silent (null) to avoid speaking twice.
        private PanelRow EquippingRow()
        {
            return new PanelRow(
                text: () => $"Equipping: {Text(_viewModel, "CurrentCharacterName")}",
                adjust: direction =>
                {
                    if (List(_viewModel, "CharacterList.ItemList").Count <= 1)
                    {
                        return "No one else to equip.";
                    }

                    object? selector = Read(_viewModel, "CharacterList");
                    Run(selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem");
                    return null;
                },
                refusal: () => NoActionHere,
                // Over a small picture beside the character (Inventory.xml, v1.5.7; round 164).
                item: Details(() => Tooltip(_viewModel, "CurrentCharacterSkillsTooltip")),
                identity: "equipping");
        }

        private void AddTheirGoods(List<PanelRow> rows)
        {
            var theirs = VisibleItems("LeftItemListVM");
            string owner = Text(_viewModel, "LeftInventoryOwnerName");
            rows.Add(PanelRow.Heading(
                () => $"{(owner.Length > 0 ? owner : "The other side")}: {theirs.Count} {(theirs.Count == 1 ? "item" : "items")}",
                identity: "theirs"));
            foreach (object item in theirs)
            {
                rows.Add(ItemRow(item, theirSide: true));
            }
        }

        private void AddYourItems(List<PanelRow> rows)
        {
            var yours = VisibleItems("RightItemListVM");
            rows.Add(PanelRow.Heading(() => $"Your items: {yours.Count}", identity: "yours"));
            foreach (object item in yours)
            {
                rows.Add(ItemRow(item, theirSide: false));
            }
        }

        private void AddEquipped(List<PanelRow> rows)
        {
            rows.Add(PanelRow.Heading(
                () => $"Equipped: {Text(_viewModel, "CurrentCharacterName")}", identity: "equipped"));
            foreach ((string slotProperty, string label) in Slots)
            {
                rows.Add(SlotRow(slotProperty, label));
            }
        }

        private PanelRow SlotRow(string slot, string slotLabel)
        {
            string Worn() => Text(_viewModel, $"{slot}.ItemDescription");
            return new PanelRow(
                text: () => $"{slotLabel}: {(Worn().Length > 0 ? Worn() : "empty")}",
                // U unequips and Period reads stats through the slot's own item VM.
                item: () => Worn().Length > 0 ? Read(_viewModel, slot) : null,
                // Ctrl plus Space was a second key for U here until round 147.
                refusal: () => Worn().Length > 0 ? KeyNames.In("{U} unequips it.") : NoActionHere,
                identity: "slot:" + slotLabel);
        }

        private PanelRow ItemRow(object item, bool theirSide)
        {
            // What the game moves neither way, a quest's item or, in a warehouse, anything but
            // trade goods (SPItemVM.IsTransferable, ProcessSellItem and ProcessBuyItem, read from
            // the game's code, v1.5.7): the arrows answer as Space does (round 154). The reason
            // is the game's own (round 155), from the hint of the arrow that gives an item away.
            // The row on the screen has no arrow then; the game shows the hint on a worn item.
            bool Stays() => CannotMove(item);
            string? WhyItStays() => Tooltip(item, "SellHint");
            return new PanelRow(
                text: () => ItemText(item, theirSide),
                // The game's own id of the item and its quality (ItemVM.StringId, the key of
                // its lock list), with the side: the game makes every row anew after a reset,
                // and the same item can stand on both sides.
                identity: (theirSide ? "theirs:" : "yours:") + Text(item, "StringId"),
                adjust: direction => Stays()
                    ? ListNavigator.DisabledRow(ItemText(item, theirSide), WhyItStays())
                    : direction > 0 ? TransferTowardYou(item, theirSide) : TransferAway(item, theirSide),
                activateForResult: () => Transfer(item, theirSide),
                disabled: Stays,
                disabledReason: WhyItStays,
                item: () => item,
                alternate: () => SecondAction(item, theirSide),
                focus: () => _slaughter?.Forget(),
                marks: RowMarks.Scale,
                stock: new RowStock(() => Number(item, "ItemCount"), went => Moved(item, theirSide, went)));
        }

        /// <summary>
        /// U: goods are refused, for which the game has no button here (InventoryItemTupleWidget,
        /// read from the game's code, v1.5.7; round 165), and so is an animal, unless slaughtering
        /// is switched on. Everything else
        /// is put on, which is left to the descriptor with a null, after a check with HOST context
        /// (round 66): the game's own equip gate refuses non-set items silently
        /// (IsItemEquipmentPossible no-ops), so claiming "Equipped" was a lie.
        /// </summary>
        private string? SecondAction(object item, bool theirSide) =>
            _slaughter != null && _slaughter.Concerns(item) ? _slaughter.Press(item, theirSide)
            : !Is(item, "IsEquipableItem") ? $"{Text(item, "ItemDescription")} cannot be equipped."
            : theirSide ? null
            : RefuseTheWrongSet(item);

        /// <summary>
        /// The number is the row's own, before and after: the game writes the new one into it,
        /// a zero too, before it takes the row away (SPInventoryVM.AfterTransfer, v1.5.7).
        /// </summary>
        private string Transfer(object item, bool theirSide)
        {
            _slaughter?.Forget();
            int moved = Gone(
                () => Number(item, "ItemCount"), () => Run(item, theirSide ? "ExecuteBuySingle" : "ExecuteSellSingle"));
            return Moved(item, theirSide, moved);
        }

        /// <summary>What went from a row, as Space says it: "Moved one Grain.", and to the pile where it lands there.</summary>
        private string Moved(object item, bool theirSide, int moved) =>
            MoveWords.Did("Moved", moved, Text(item, "ItemDescription"), to: GoesToThePile(theirSide) ? InventoryPurpose.DiscardPile : null);

        /// <summary>
        /// An arrow's step on a row, and its answer: the row again, with its new number. Where the
        /// step took the last ones, the row is gone from the screen, and the game wrote a price of
        /// its own into it as it went (SPInventoryVM.AfterTransfer, read from the game's code,
        /// v1.5.7). What moved is said then, as Space says it (round 154), and with an arrow that
        /// was held all that did (round 155): the row's stock has the words.
        /// </summary>
        private string Step(object item, bool theirSide, string method)
        {
            _slaughter?.Forget();
            Run(item, method);
            return ItemText(item, theirSide);
        }

        /// <summary>Whether what leaves this side lands on the pile that is destroyed.</summary>
        private bool GoesToThePile(bool theirSide) => !theirSide && InventoryPurpose.IsDiscardPile(_viewModel, Log);

        /// <summary>
        /// The game moves everything that one side shows, as much of it as there is room or gold
        /// for (SPInventoryVM.TransferAll, v1.5.7). What its filter hides it leaves without a
        /// word, so a filter is named.
        /// </summary>
        private Func<string> WatchAll(bool theirSide)
        {
            int before = OnOffer(theirSide);
            return () =>
            {
                int left = OnOffer(theirSide);
                int filter = FilterIndex();
                string done = GoesToThePile(theirSide) ? "moved to " + InventoryPurpose.DiscardPile : theirSide ? "taken" : "given";
                return MoveWords.Many("item", done, before - left, left, When(filter > 0, $"Filter: {Filters[filter].Label}."));
            };
        }

        /// <summary>How many things a side shows that may go, counted as its rows count them. What is locked may, by hand.</summary>
        private int OnOffer(bool theirSide) =>
            VisibleItems(theirSide ? "LeftItemListVM" : "RightItemListVM")
                .Where(item => !CannotMove(item)).Sum(item => Number(item, "ItemCount"));

        /// <summary>Whether the game moves this item neither way (SPItemVM.IsTransferable, v1.5.7).</summary>
        private bool CannotMove(object item) => !Is(item, "IsTransferable");

        /// <summary>
        /// A row as the screen shows it. Where the game cannot move the item, the screen hides its
        /// count and its price (InventoryItemTuple.xml, read from the game's files, v1.5.7), and
        /// the row is the item's name: the owner's word of round 155.
        /// </summary>
        private string ItemText(object item, bool theirSide)
        {
            if (CannotMove(item))
            {
                return Text(item, "ItemDescription");
            }

            // The price colour, in words (round 86): the game's ProfitType,
            // non-zero only with the Trade perks that colour prices.
            bool trading = Is(_viewModel, "IsTrading");
            int count = Number(item, "ItemCount");
            return Listed(
                Text(item, "ItemDescription"),
                NumberOf(item, theirSide, trading),
                theirSide ? $"{(trading ? "stock" : "count")} {count}" : Services.LabelWords.YouHave(count),
                Services.TradeWords.DescribeProfit(Number(item, "ProfitType"), theirSide));
        }

        /// <summary>
        /// The number behind an item. A market has one for buying and one for selling. Where no
        /// money changes hands it is what the thing would fetch, on either side, and it goes by
        /// the screen's own word over the column, "Value" (InventoryLogic
        /// .GetCostOfItemRosterElement and InventoryList.xml, read from the game's code, v1.5.7;
        /// round 164): on the pile, in the loot, a stash and a warehouse nothing has a cost.
        /// </summary>
        private string NumberOf(object item, bool theirSide, bool trading)
        {
            string number = Text(item, "ItemCost");
            return trading
                ? $"{(theirSide ? "cost" : "price")} {number}"
                : Services.LabelValue.Join(Text(_viewModel, "CostText"), number);
        }

        private string? TransferTowardYou(object item, bool theirSide)
        {
            if (!theirSide && !SideHas("LeftItemListVM", Text(item, "ItemDescription")))
            {
                return "None on the other side.";
            }

            return Step(item, theirSide, "ExecuteBuySingle");
        }

        private string? TransferAway(object item, bool theirSide)
        {
            if (theirSide && !SideHas("RightItemListVM", Text(item, "ItemDescription")))
            {
                return "You have none to give back.";
            }

            return Step(item, theirSide, "ExecuteSellSingle");
        }

        private string? RefuseTheWrongSet(object item)
        {
            if (Is(_viewModel, "IsCivilianMode") && !Is(item, "IsCivilianItem"))
            {
                return $"{Text(item, "ItemDescription")} cannot go in the civilian set. "
                    + "Switch the Equipment set row to battle first.";
            }

            if (Is(_viewModel, "IsStealthMode") && !Is(item, "IsStealthItem"))
            {
                return $"{Text(item, "ItemDescription")} cannot go in the stealth set. "
                    + "Switch the Equipment set row first.";
            }

            return null;
        }

        private bool SideHas(string listProperty, string description)
        {
            foreach (object candidate in List(_viewModel, listProperty))
            {
                if (string.Equals(Text(candidate, "ItemDescription"), description, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private int FilterIndex()
        {
            int index = Number(_viewModel, "ActiveFilterIndex");
            return index >= 0 && index < Filters.Length ? index : 0;
        }

        private List<object> VisibleItems(string listProperty)
        {
            var visible = new List<object>();
            foreach (object item in List(_viewModel, listProperty))
            {
                if (!Is(item, "IsFiltered"))
                {
                    visible.Add(item);
                }
            }

            return visible;
        }

        private string EquipmentSetName()
        {
            if (Is(_viewModel, "IsCivilianMode"))
            {
                return "civilian";
            }

            return Is(_viewModel, "IsStealthMode")
                ? "stealth"
                : "battle";
        }
    }
}
