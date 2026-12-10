using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The inventory in trade, loot, and stash modes (filters, equipment sets, equipping, item stats) and the barter table.
    /// </summary>
    public static partial class KnownScreens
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
        /// </summary>
        internal static ListSource? CreateTradeSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            bool SideHas(string listProperty, string description)
            {
                foreach (object candidate in ReflectionAccess.ReadList(viewModel, listProperty, log))
                {
                    if (string.Equals(Text(candidate, "ItemDescription"), description, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }

            PanelRow ItemRow(object item, bool theirSide)
            {
                string RowText()
                {
                    // The price colour, in words (round 86): the game's ProfitType,
                    // non-zero only with the Trade perks that colour prices.
                    string? cue = Services.TradeWords.DescribeProfit(
                        ReflectionAccess.ReadProperty<int>(item, "ProfitType", log), theirSide);
                    string cuePart = cue == null ? string.Empty : $", {cue}";
                    return theirSide
                        ? $"{Text(item, "ItemDescription")}, cost {Text(item, "ItemCost")}, "
                            + $"stock {Text(item, "ItemCount")}{cuePart}"
                        : $"{Text(item, "ItemDescription")}, price {Text(item, "ItemCost")}, "
                            + $"you have {Text(item, "ItemCount")}{cuePart}";
                }

                string? TransferTowardYou()
                {
                    if (!theirSide && !SideHas("LeftItemListVM", Text(item, "ItemDescription")))
                    {
                        return "They have none to sell.";
                    }

                    ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteBuySingle", log);
                    return RowText();
                }

                string? TransferAway()
                {
                    if (theirSide && !SideHas("RightItemListVM", Text(item, "ItemDescription")))
                    {
                        return "You have none to give back.";
                    }

                    ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteSellSingle", log);
                    return RowText();
                }

                return new PanelRow(
                    text: RowText,
                    // The game's own id of the item and its quality (ItemVM.StringId, the key of
                    // its lock list), with the side: the game makes every row anew after a reset,
                    // and the same item can stand on both sides.
                    identity: (theirSide ? "theirs:" : "yours:") + Text(item, "StringId"),
                    adjust: direction => direction > 0 ? TransferTowardYou() : TransferAway(),
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        item, theirSide ? "ExecuteBuySingle" : "ExecuteSellSingle", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsTransferable", log),
                    item: () => item,
                    // U pre-check with HOST context (round 66): the game's own equip
                    // gate refuses non-set items silently (IsItemEquipmentPossible
                    // no-ops), so claiming "Equipped" was a lie. A null result falls
                    // through to the descriptor's equip handling.
                    alternate: theirSide ? null : () =>
                    {
                        if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsCivilianMode", log)
                            && !ReflectionAccess.ReadProperty<bool>(item, "IsCivilianItem", log))
                        {
                            return $"{Text(item, "ItemDescription")} cannot go in the civilian set. "
                                + "Switch the Equipment set row to battle first.";
                        }

                        if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsStealthMode", log)
                            && !ReflectionAccess.ReadProperty<bool>(item, "IsStealthItem", log))
                        {
                            return $"{Text(item, "ItemDescription")} cannot go in the stealth set. "
                                + "Switch the Equipment set row first.";
                        }

                        return null;
                    });
            }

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
            (string Label, string Method)[] filters =
            {
                ("Everything", "ExecuteFilterNone"),
                ("Weapons", "ExecuteFilterWeapons"),
                ("Shields and ranged", "ExecuteFilterShieldsAndRanged"),
                ("Armors", "ExecuteFilterArmors"),
                ("Mounts", "ExecuteFilterMounts"),
                ("Miscellaneous", "ExecuteFilterMisc"),
            };

            int FilterIndex()
            {
                int index = ReflectionAccess.ReadProperty<int>(viewModel, "ActiveFilterIndex", log);
                return index >= 0 && index < filters.Length ? index : 0;
            }

            List<object> VisibleItems(string listProperty)
            {
                var visible = new List<object>();
                foreach (object item in ReflectionAccess.ReadList(viewModel, listProperty, log))
                {
                    if (!ReflectionAccess.ReadProperty<bool>(item, "IsFiltered", log))
                    {
                        visible.Add(item);
                    }
                }

                return visible;
            }

            string EquipmentSetName()
            {
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsCivilianMode", log))
                {
                    return "civilian";
                }

                return ReflectionAccess.ReadProperty<bool>(viewModel, "IsStealthMode", log)
                    ? "stealth"
                    : "battle";
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>
                {
                    new PanelRow(
                        text: () => $"Filter: {filters[FilterIndex()].Label}, {FilterIndex() + 1} of {filters.Length}",
                        adjust: direction =>
                        {
                            int target = ((FilterIndex() + direction) % filters.Length + filters.Length)
                                % filters.Length;
                            ReflectionAccess.InvokeParameterlessMethod(
                                viewModel, filters[target].Method, log);
                            return $"Filter: {filters[FilterIndex()].Label}";
                        },
                        identity: "filter"),
                    new PanelRow(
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
                            ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log);
                            return $"Equipment set: {EquipmentSetName()}";
                        },
                        identity: "set"),
                    // Whose equipment the Equipped section and U act on — the game's own
                    // character selector (the sighted top-center dropdown; equipping a
                    // companion means selecting them here first). The game's Q and E
                    // drive the same selector natively, so the switch announcement rides
                    // the CurrentCharacterName change event for both paths — the row's
                    // own adjust stays silent (null) to avoid speaking twice.
                    new PanelRow(
                        text: () => $"Equipping: {Text(viewModel, "CurrentCharacterName")}",
                        adjust: direction =>
                        {
                            if (ReflectionAccess.ReadList(viewModel, "CharacterList.ItemList", log).Count <= 1)
                            {
                                return "No one else to equip.";
                            }

                            object? selector = ReflectionAccess.ReadProperty<object>(
                                viewModel, "CharacterList", log);
                            ReflectionAccess.InvokeParameterlessMethod(
                                selector,
                                direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem",
                                log);
                            return null;
                        },
                        identity: "equipping"),
                };

                var theirs = VisibleItems("LeftItemListVM");
                string owner = Text(viewModel, "LeftInventoryOwnerName");
                rows.Add(PanelRow.Heading(
                    () => $"{(owner.Length > 0 ? owner : "Their goods")}: {theirs.Count} goods",
                    identity: "theirs"));
                foreach (object item in theirs)
                {
                    rows.Add(ItemRow(item, theirSide: true));
                }

                var yours = VisibleItems("RightItemListVM");
                rows.Add(PanelRow.Heading(() => $"Your items: {yours.Count}", identity: "yours"));
                foreach (object item in yours)
                {
                    rows.Add(ItemRow(item, theirSide: false));
                }

                rows.Add(PanelRow.Heading(
                    () => $"Equipped: {Text(viewModel, "CurrentCharacterName")}", identity: "equipped"));
                foreach ((string slotProperty, string label) in new[]
                {
                    ("CharacterHelmSlot", "Head"), ("CharacterCloakSlot", "Cape"),
                    ("CharacterTorsoSlot", "Body"), ("CharacterGloveSlot", "Gloves"),
                    ("CharacterBootSlot", "Boots"), ("CharacterWeapon1Slot", "Weapon 1"),
                    ("CharacterWeapon2Slot", "Weapon 2"), ("CharacterWeapon3Slot", "Weapon 3"),
                    ("CharacterWeapon4Slot", "Weapon 4"), ("CharacterBannerSlot", "Banner"),
                    ("CharacterMountSlot", "Mount"), ("CharacterMountArmorSlot", "Mount armor"),
                })
                {
                    string slot = slotProperty;
                    string slotLabel = label;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            string item = Text(viewModel, $"{slot}.ItemDescription");
                            return $"{slotLabel}: {(item.Length > 0 ? item : "empty")}";
                        },
                        // U unequips and Period reads stats through the slot's own item VM.
                        item: () =>
                        {
                            object? slotItem = ReflectionAccess.ReadProperty<object>(viewModel, slot, log);
                            return string.IsNullOrEmpty(
                                ReflectionAccess.ReadProperty<string>(slotItem, "ItemDescription", log))
                                ? null
                                : slotItem;
                        },
                        identity: "slot:" + slotLabel));
                }

                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>
        /// Barter (movie 'BarterScreen', scene and map conversations alike — the deal
        /// table behind "I have a proposal..."): both sides' offerable things flatten
        /// into one list by owner and category, the current offer tables last. Space
        /// moves the focused thing in or out of the offer (the game's own transfer);
        /// Left/Right set how many of a stack or how much gold BEFORE offering (the
        /// pending-amount spinner, clamped by the game). Enter proposes and Escape
        /// cancels, both native (both barter views, read from the game's code, v1.5.7).
        /// </summary>
        internal static ListSource? CreateBarterSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            PanelRow BarterRow(object item)
            {
                string RowText()
                {
                    string text = Text(item, "ItemLbl");
                    if (ReflectionAccess.ReadProperty<bool>(item, "IsMultiple", log))
                    {
                        text += $", {Text(item, "CurrentOfferedAmountText")} of "
                            + $"{Text(item, "TotalItemCountText")} to offer";
                    }

                    if (ReflectionAccess.ReadProperty<bool>(item, "IsOffered", log))
                    {
                        text += ", offered";
                    }

                    return text;
                }

                return new PanelRow(
                    text: RowText,
                    adjust: direction =>
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(item, "IsMultiple", log))
                        {
                            return null;
                        }

                        // Bare arrows use the game's own one-step spinner; magnified
                        // steps (Shift hundreds, Ctrl thousands — round 66, the
                        // 10,000-gold slider) write the clamped amount directly.
                        if (direction is 1 or -1)
                        {
                            ReflectionAccess.InvokeParameterlessMethod(
                                item, direction > 0 ? "ExecuteAddOffered" : "ExecuteRemoveOffered", log);
                        }
                        else
                        {
                            int total = ReflectionAccess.ReadProperty<int>(item, "TotalItemCount", log);
                            int current = ReflectionAccess.ReadProperty<int>(item, "CurrentOfferedAmount", log);
                            int target = Math.Max(1, Math.Min(total, current + direction));
                            ReflectionAccess.WriteProperty(item, "CurrentOfferedAmount", target, log);
                        }

                        return $"{Text(item, "CurrentOfferedAmountText")} of "
                            + $"{Text(item, "TotalItemCountText")} to offer";
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log),
                    // Offering some things forbids others (IsCompatible — e.g. opposed
                    // diplomatic promises); the game marks them untransferable.
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsItemTransferrable", log),
                    item: () => item);
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>
                {
                    // ResultBarOtherPercentage is the LIVE meter (recomputed on every
                    // transfer via SendOffer/RefreshResultBar; the Offerer twin is
                    // never written — field round 66's frozen number): how the OTHER
                    // side values what they get against what they give.
                    new PanelRow(text: () => "Offer appeal: "
                        + $"{ReflectionAccess.ReadProperty<int>(viewModel, "ResultBarOtherPercentage", log)} "
                        + "percent, higher pleases them"),
                };

                void AddPool(string label, string listProperty)
                {
                    var items = ReflectionAccess.ReadList(viewModel, listProperty, log);
                    if (items.Count == 0)
                    {
                        return;
                    }

                    rows.Add(PanelRow.Heading(() => label));
                    foreach (object item in items)
                    {
                        rows.Add(BarterRow(item));
                    }
                }

                (string Category, string LeftList, string RightList)[] pools =
                {
                    ("gold", "LeftGoldList", "RightGoldList"),
                    ("items", "LeftItemList", "RightItemList"),
                    ("prisoners", "LeftPrisonerList", "RightPrisonerList"),
                    ("fiefs", "LeftFiefList", "RightFiefList"),
                    ("other", "LeftOtherList", "RightOtherList"),
                    ("diplomacy", "LeftDiplomaticList", "RightDiplomaticList"),
                };

                string leftName = Text(viewModel, "LeftNameLbl");
                string rightName = Text(viewModel, "RightNameLbl");
                foreach ((string category, string leftList, _) in pools)
                {
                    AddPool($"{leftName}, {category}", leftList);
                }

                foreach ((string category, _, string rightList) in pools)
                {
                    AddPool($"{rightName}, {category}", rightList);
                }

                AddPool($"Offered by {leftName}", "LeftOfferList");
                AddPool($"Offered by {rightName}", "RightOfferList");
                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>The inventory in trade, loot, and stash modes (filters, equipment sets, equipping, item stats) and the barter table.</summary>
        private static void RegisterTrade(ScreenDescriptorRegistry registry)
        {
            // Barter (movie 'BarterScreen', scene and map conversations alike): the
            // deal table behind "I have a proposal that will benefit us both" — the
            // conversation stays alive underneath showing a literal "Barter line -
            // player should not see this" placeholder (field round 61: that line was
            // ALL a blind player heard). Priority 20 puts the barter above the
            // conversation while it is up; native Enter proposes the deal (gated on
            // the game's own IsOfferDisabled), Escape calls it off. The game's Reset is
            // a gamepad button only (read from the game's code, v1.5.7), so the keys
            // leave it out.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM",
                new ScreenDescriptor("Barter")
                {
                    AnnounceProperties = new[] { "LeftNameLbl" },
                    AttachHint = "Up and down browse both sides' offerings and the current offer. "
                        + "Space moves the focused thing in or out of the offer. "
                        + "Left and Right choose how many first, "
                        + "Shift steps by hundreds and Ctrl by thousands. "
                        + "Enter proposes the deal, Escape calls it off.",
                    CustomListSource = CreateBarterSource,
                    StackPriority = 20,
                    SuppressEnterActivation = true,
                    AdjustMagnitudes = true,
                });

            // Inventory / trade (movie 'Inventory'), v2: BOTH sides in one list — their
            // goods first, then your items (selling, the user's ask). Space transfers one
            // in the row's own direction; Right moves one toward you, Left gives one back
            // (per-item undo). Transfers are immediate; the counts on the re-read are the
            // receipt. Category filters remain future work.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM",
                new ScreenDescriptor("Inventory")
                {
                    // The character only; the LEFT side's name moved into the dynamic
                    // hint so the map inventory stops opening with "Inventory. Discard."
                    // (field round 63) while trade and loot still name their side.
                    AnnounceProperties = new[] { "CurrentCharacterName" },
                    // The game's own Q/E switch the equipping character (SwitchTab keys →
                    // CharacterList.ExecuteSelectNext/PreviousItem, decompile-verified) —
                    // they were switching SILENTLY before this. One announcement path
                    // serves them and our Equipping row alike.
                    ReannounceOnPropertyChange = new[] { "CurrentCharacterName" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        // Enter and Escape are NOT equivalent (decompile-verified):
                        // Confirm runs ExecuteCompleteTranstactions (keeps purchases),
                        // Exit runs ExecuteResetAndCompleteTranstactions (reverts them).
                        // Loot and stash use the same screen without money changing
                        // hands (IsTrading false) — the verbs adapt; the plain map
                        // inventory's left side is the DISCARD pile, which destroys
                        // what lands there (field round 58).
                        bool trading = ReflectionAccess.ReadProperty<bool>(viewModel, "IsTrading", log);
                        string leftName = ReflectionAccess.ReadProperty<string>(
                            viewModel, "LeftInventoryOwnerName", log) ?? string.Empty;
                        bool discardPile = leftName.IndexOf(
                            "discard", StringComparison.OrdinalIgnoreCase) >= 0;
                        // The place or partner leads the hint; the discard pile is not
                        // worth naming as a location (field round 63) — its warning says
                        // everything.
                        string place = !discardPile && leftName.Length > 0 ? $"{leftName}. " : string.Empty;
                        if (!trading)
                        {
                            string warning = discardPile
                                ? "Careful: their side here is the discard pile; what you leave "
                                    + "on it is destroyed when you confirm. "
                                : string.Empty;
                            return $"{place}Up and down browse. Space takes one from their side or "
                                + $"moves one there from yours. Right takes one, Left gives one back. "
                                + $"{warning}Period reads an item's stats. U equips or unequips "
                                + "on the character in the Equipping row. "
                                + "Enter confirms, Escape cancels.";
                        }

                        int gold = ReflectionAccess.ReadProperty<int>(viewModel, "RightInventoryOwnerGold", log);
                        return $"{place}Your gold: {gold}. Up and down browse their goods and your items. "
                            + "Space buys or sells one. Right takes one, Left gives one back. "
                            + "Period reads an item's stats. U equips or unequips "
                            + "on the character in the Equipping row. "
                            + "Enter completes the trade, Escape cancels it.";
                    },
                    CustomListSource = CreateTradeSource,
                    // Period: the sighted hover popup — the game's own stat generator
                    // (armor, damage, speed, reach, requirements) via the boxed
                    // EquipmentElement, then the popup's trade rumors (round 86): the
                    // better prices seen in other markets.
                    ItemInspect = (item, log) =>
                    {
                        string? stats = Abstractions.Adapters.ItemStatsAdapter.ReadItemStats(item, log);
                        string? rumors = Abstractions.Adapters.TradeRumorAdapter.DescribeRumors(item, log);
                        if (stats == null)
                        {
                            return rumors;
                        }

                        return rumors == null ? stats : $"{stats}. {rumors}";
                    },
                    // U: equip from your items, unequip from the equipped slots —
                    // ItemVM.ExecuteEquipItem/ExecuteUnequipItem, the double-click
                    // paths SPInventoryVM wires while the screen is open
                    // (decompile-verified).
                    ItemAlternateAction = (item, log) =>
                    {
                        string side = ReflectionAccess.ReadProperty<object>(item, "InventorySide", log)
                            ?.ToString() ?? string.Empty;
                        string name = ReflectionAccess.ReadPropertyAsText(item, "ItemDescription", log)
                            ?? "item";
                        // The equipped sides are BattleEquipment / CivilianEquipment /
                        // StealthEquipment — there is NO plain "Equipment" value
                        // (decompile-verified GetEquipmentToInventorySide; field round
                        // 61: U on an equipped slot said "buy it first").
                        if (side.EndsWith("Equipment", StringComparison.Ordinal))
                        {
                            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteUnequipItem", log);
                            return $"Unequipped {name}.";
                        }

                        if (string.Equals(side, "PlayerInventory", StringComparison.Ordinal))
                        {
                            // The game refreshes this flag for the SELECTED character
                            // (skill and gender requirements) and its own equip path
                            // no-ops silently on it — refuse audibly instead.
                            if (!ReflectionAccess.ReadProperty<bool>(item, "CanCharacterUseItem", log))
                            {
                                return "This character cannot use it.";
                            }

                            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteEquipItem", log);
                            return $"Equipped {name}.";
                        }

                        return "Buy it first, then equip it from your items.";
                    },
                    SuppressEnterActivation = true, // the game's own Confirm completes the trade
                });
        }
    }
}
