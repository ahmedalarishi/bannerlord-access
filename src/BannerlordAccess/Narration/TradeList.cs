using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Trade v2 (user design): both sides in one list — their goods, then your
    /// items. Space transfers one in the row's own direction (buy theirs, sell
    /// yours); Right always moves one TOWARD you, Left always gives one back.
    /// The game's own SellItem/BuyItem redirect across sides by item element
    /// (decompile-verified: a sell invoked on a merchant row sells from the
    /// player's stock, clamped to what is owned) — rows the other side has none
    /// of refuse honestly instead of issuing a doomed transfer.
    /// Every row has an identity (round 130, the owner's choice): the game takes a row
    /// away at once when its last one moves, and the cursor then stays in the gap it
    /// left, as in the smithy, instead of standing on the row that moved up into it.
    /// One small function a section since round 137 (step 8 of docs/PLAN-2026-12.md), each
    /// moved whole out of the one method that built the list before.
    /// </summary>
    internal sealed class TradeList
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

        private readonly object _viewModel;
        private readonly LogService _log;

        internal TradeList(object viewModel, LogService log)
        {
            _viewModel = viewModel;
            _log = log;
        }

        /// <summary>The rows, made anew from the screen at each read: the three control rows, their goods, your items, what is equipped.</summary>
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
                    ReflectionAccess.InvokeParameterlessMethod(
                        _viewModel, Filters[target].Method, _log);
                    return $"Filter: {Filters[FilterIndex()].Label}";
                },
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
                    ReflectionAccess.InvokeParameterlessMethod(_viewModel, method, _log);
                    return $"Equipment set: {EquipmentSetName()}";
                },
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
                    if (ReflectionAccess.ReadList(_viewModel, "CharacterList.ItemList", _log).Count <= 1)
                    {
                        return "No one else to equip.";
                    }

                    object? selector = ReflectionAccess.ReadProperty<object>(
                        _viewModel, "CharacterList", _log);
                    ReflectionAccess.InvokeParameterlessMethod(
                        selector,
                        direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem",
                        _log);
                    return null;
                },
                identity: "equipping");
        }

        private void AddTheirGoods(List<PanelRow> rows)
        {
            var theirs = VisibleItems("LeftItemListVM");
            string owner = Text(_viewModel, "LeftInventoryOwnerName");
            rows.Add(PanelRow.Heading(
                () => $"{(owner.Length > 0 ? owner : "Their goods")}: {theirs.Count} goods",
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
            return new PanelRow(
                text: () =>
                {
                    string item = Text(_viewModel, $"{slot}.ItemDescription");
                    return $"{slotLabel}: {(item.Length > 0 ? item : "empty")}";
                },
                // U unequips and Period reads stats through the slot's own item VM.
                item: () =>
                {
                    object? slotItem = ReflectionAccess.ReadProperty<object>(_viewModel, slot, _log);
                    return string.IsNullOrEmpty(
                        ReflectionAccess.ReadProperty<string>(slotItem, "ItemDescription", _log))
                        ? null
                        : slotItem;
                },
                identity: "slot:" + slotLabel);
        }

        private PanelRow ItemRow(object item, bool theirSide)
        {
            return new PanelRow(
                text: () => ItemText(item, theirSide),
                // The game's own id of the item and its quality (ItemVM.StringId, the key of
                // its lock list), with the side: the game makes every row anew after a reset,
                // and the same item can stand on both sides.
                identity: (theirSide ? "theirs:" : "yours:") + Text(item, "StringId"),
                adjust: direction => direction > 0 ? TransferTowardYou(item, theirSide) : TransferAway(item, theirSide),
                activate: () => ReflectionAccess.InvokeParameterlessMethod(
                    item, theirSide ? "ExecuteBuySingle" : "ExecuteSellSingle", _log),
                disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsTransferable", _log),
                item: () => item,
                // U pre-check with HOST context (round 66): the game's own equip
                // gate refuses non-set items silently (IsItemEquipmentPossible
                // no-ops), so claiming "Equipped" was a lie. A null result falls
                // through to the descriptor's equip handling.
                alternate: theirSide ? null : () => RefuseTheWrongSet(item));
        }

        private string ItemText(object item, bool theirSide)
        {
            // The price colour, in words (round 86): the game's ProfitType,
            // non-zero only with the Trade perks that colour prices.
            string? cue = Services.TradeWords.DescribeProfit(
                ReflectionAccess.ReadProperty<int>(item, "ProfitType", _log), theirSide);
            string cuePart = cue == null ? string.Empty : $", {cue}";
            return theirSide
                ? $"{Text(item, "ItemDescription")}, cost {Text(item, "ItemCost")}, "
                    + $"stock {Text(item, "ItemCount")}{cuePart}"
                : $"{Text(item, "ItemDescription")}, price {Text(item, "ItemCost")}, "
                    + $"you have {Text(item, "ItemCount")}{cuePart}";
        }

        private string? TransferTowardYou(object item, bool theirSide)
        {
            if (!theirSide && !SideHas("LeftItemListVM", Text(item, "ItemDescription")))
            {
                return "They have none to sell.";
            }

            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteBuySingle", _log);
            return ItemText(item, theirSide);
        }

        private string? TransferAway(object item, bool theirSide)
        {
            if (theirSide && !SideHas("RightItemListVM", Text(item, "ItemDescription")))
            {
                return "You have none to give back.";
            }

            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteSellSingle", _log);
            return ItemText(item, theirSide);
        }

        private string? RefuseTheWrongSet(object item)
        {
            if (ReflectionAccess.ReadProperty<bool>(_viewModel, "IsCivilianMode", _log)
                && !ReflectionAccess.ReadProperty<bool>(item, "IsCivilianItem", _log))
            {
                return $"{Text(item, "ItemDescription")} cannot go in the civilian set. "
                    + "Switch the Equipment set row to battle first.";
            }

            if (ReflectionAccess.ReadProperty<bool>(_viewModel, "IsStealthMode", _log)
                && !ReflectionAccess.ReadProperty<bool>(item, "IsStealthItem", _log))
            {
                return $"{Text(item, "ItemDescription")} cannot go in the stealth set. "
                    + "Switch the Equipment set row first.";
            }

            return null;
        }

        private string Text(object? target, string property) =>
            ReflectionAccess.ReadPropertyAsText(target, property, _log) ?? string.Empty;

        private bool SideHas(string listProperty, string description)
        {
            foreach (object candidate in ReflectionAccess.ReadList(_viewModel, listProperty, _log))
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
            int index = ReflectionAccess.ReadProperty<int>(_viewModel, "ActiveFilterIndex", _log);
            return index >= 0 && index < Filters.Length ? index : 0;
        }

        private List<object> VisibleItems(string listProperty)
        {
            var visible = new List<object>();
            foreach (object item in ReflectionAccess.ReadList(_viewModel, listProperty, _log))
            {
                if (!ReflectionAccess.ReadProperty<bool>(item, "IsFiltered", _log))
                {
                    visible.Add(item);
                }
            }

            return visible;
        }

        private string EquipmentSetName()
        {
            if (ReflectionAccess.ReadProperty<bool>(_viewModel, "IsCivilianMode", _log))
            {
                return "civilian";
            }

            return ReflectionAccess.ReadProperty<bool>(_viewModel, "IsStealthMode", _log)
                ? "stealth"
                : "battle";
        }
    }
}
