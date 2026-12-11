using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The inventory in trade, loot, and stash modes (filters, equipment sets, equipping, item stats) and the barter table.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The list of the inventory and trade screen: <see cref="TradeList"/>, made anew at each read of the screen.</summary>
        internal static ListSource? CreateTradeSource(object viewModel, Services.LogService log) =>
            PanelRow.ToSource(new TradeList(viewModel, log).BuildRows);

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
        private static void RegisterTrade(ScreenDescriptorRegistry registry, Abstractions.IItemPopup itemPopup)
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
                    // Period: the sighted hover popup, read through its seam (round 137):
                    // the game's own stat generator (armor, damage, speed, reach,
                    // requirements) via the boxed EquipmentElement, then the popup's trade
                    // rumors (round 86): the better prices seen in other markets.
                    ItemInspect = (item, log) =>
                    {
                        string? stats = itemPopup.Stats(item);
                        string? rumors = itemPopup.TradeRumors(item);
                        return Services.TradeWords.ItemPopup(stats, rumors);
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
