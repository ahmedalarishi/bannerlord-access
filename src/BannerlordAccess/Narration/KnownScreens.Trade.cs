using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The inventory in trade, loot, and stash modes (filters, equipment sets, equipping, item stats) and the barter table.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The list of the inventory and trade screen: <see cref="TradeList"/>, made anew at each read of
        /// the screen. An animal is slaughtered there only where the settings switch that on (round 166).
        /// </summary>
        internal static ListSource? CreateTradeSource(object viewModel, Services.LogService log, bool animalSlaughter = false) =>
            PanelRow.ToSource(new TradeList(viewModel, log, animalSlaughter).BuildRows);

        /// <summary>The list of the barter table: <see cref="BarterList"/>, made anew at each read of the screen.</summary>
        internal static ListSource? CreateBarterSource(object viewModel, Abstractions.INameDialog dialog, Services.LogService log)
        {
            var list = new BarterList(viewModel, dialog, log);
            return PanelRow.ToSource(list.BuildRows, whatHappened: list.WhatHappened);
        }

        /// <summary>The inventory in trade, loot, and stash modes (filters, equipment sets, equipping, item stats) and the barter table.</summary>
        private static void RegisterTrade(
            ScreenDescriptorRegistry registry, Services.ModSettings settings,
            Abstractions.IItemPopup itemPopup, Abstractions.INameDialog names)
        {
            // Barter (movie 'BarterScreen', scene and map conversations alike): the
            // deal table behind "I have a proposal that will benefit us both" — the
            // conversation stays alive underneath showing a literal "Barter line -
            // player should not see this" placeholder (field round 61: that line was
            // ALL a blind player heard). Priority 20 puts the barter above the
            // conversation while it is up; native Enter proposes the deal (gated on
            // the game's own IsOfferDisabled), but on gold it is the row's own and asks for
            // the amount (round 158, BarterEnterPatch); Escape calls it off, in a scene too since
            // round 155 (KeepsEscapeFromTheScene). The game's Reset is
            // a gamepad button only (read from the game's code, v1.5.7), so the keys
            // leave it out.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM",
                new ScreenDescriptor("Barter")
                {
                    AnnounceProperties = new[] { "LeftNameLbl" },
                    AttachHint = "Up and down browse both sides' offerings and the current offer. "
                        + "Space moves the focused thing in or out of the offer, and with Ctrl it offers the whole group. "
                        + "Left and Right choose how many first, "
                        + "Shift steps by hundreds and Ctrl by thousands. "
                        + "Enter on gold lets you type the amount, and on any other row it proposes the deal. "
                        + "Escape calls it off. "
                        + "{Period} reads an item's stats.",
                    CustomListSource = (viewModel, log) => CreateBarterSource(viewModel, names, log),
                    // Period: an item's numbers, as on the trade screen (round 158). Ctrl plus
                    // Period: the page that a right click on the row opens, a prisoner's, a
                    // fief's or a kingdom's (EncyclopediaLinkVM and the prefab BarterItemTuple,
                    // read from the game's code, v1.5.7).
                    ItemInspect = (item, log) =>
                        BarterList.ItemBehind(item, log) is object goods ? itemPopup.Stats(goods) : null,
                    ItemEncyclopediaLinkProperty = "ActiveLink",
                    StackPriority = 20,
                    SuppressEnterActivation = true,
                    // Ctrl plus Space offers a whole group, by the owner's choice (round 165). U stays
                    // the game's, which asks for it in a scene (its fleet key, round 70).
                    SuppressBareAlternateAction = true,
                    // Grey until the other side would accept, and without a tooltip
                    // (BarterVM.SendOffer and BarterScreen.xml, read from the game's code, v1.5.7;
                    // round 164).
                    DoneButton = new DoneButton { DisabledProperty = "IsOfferDisabled", TextProperty = "OfferLbl", HintProperty = null },
                    KeepsEscapeFromTheScene = true,
                    AdjustMagnitudes = true,
                });

            // Inventory / trade (movie 'Inventory'), v2: BOTH sides in one list — their
            // goods first, then your items (selling, the user's ask). Space transfers one
            // in the row's own direction and says what it did; Right moves one toward you,
            // Left gives one back (per-item undo), and reads the row with its new number.
            // Each of them moves five with Shift and the whole stack with Ctrl.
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
                        // hands (IsTrading false); the plain map inventory's left side
                        // is the DISCARD pile, which destroys what lands there (field
                        // round 58). Space moves in all of them, and buys nothing
                        // before Enter (round 149).
                        const string Moving = "Space moves one to the other side. Right takes one, Left gives one back. ";
                        const string OnAnItem = "{Period} reads an item's stats. {U} equips or unequips on the character in the Equipping row. ";
                        bool trading = ReflectionAccess.ReadProperty<bool>(viewModel, "IsTrading", log);
                        string leftName = ReflectionAccess.ReadProperty<string>(
                            viewModel, "LeftInventoryOwnerName", log) ?? string.Empty;
                        bool discardPile = InventoryPurpose.IsDiscardPile(viewModel, log);
                        // The place or partner leads the hint; the empty discard pile is not
                        // worth naming as a location (field round 63) — its warning says
                        // everything. Where goods were given to you they lie on it already,
                        // and the game names those: "Salvaged Goods".
                        bool nothingToName = discardPile && ReflectionAccess.ReadList(viewModel, "LeftItemListVM", log).Count == 0;
                        string place = !nothingToName && leftName.Length > 0 ? $"{leftName}. " : string.Empty;
                        if (!trading)
                        {
                            string warning = discardPile
                                ? $"Careful: the other side here is {InventoryPurpose.DiscardPile}; what you leave "
                                    + "on it is destroyed when you confirm. "
                                : string.Empty;
                            return $"{place}Up and down browse. {Moving}{warning}{OnAnItem}Enter confirms, Escape cancels.";
                        }

                        int gold = ReflectionAccess.ReadProperty<int>(viewModel, "RightInventoryOwnerGold", log);
                        return $"{place}Your gold: {gold}. Up and down browse both sides. "
                            + Moving
                            + OnAnItem
                            + "Enter completes the trade, Escape cancels it.";
                    },
                    CustomListSource = (viewModel, log) => CreateTradeSource(viewModel, log, settings.AnimalSlaughter),
                    CtrlSpaceMovesTheStack = true,
                    // Period: the sighted hover popup, read through its seam (round 137):
                    // the game's own stat generator (armor, damage, speed, reach,
                    // requirements) via the boxed EquipmentElement, then the popup's trade
                    // rumors (round 86): the better prices seen in other markets. The row that
                    // names whom you equip has the character's skills (round 164).
                    ItemInspect = ScreenRows.ReadDetailsOr((item, log) =>
                    {
                        string? stats = itemPopup.Stats(item);
                        string? rumors = itemPopup.TradeRumors(item);
                        return Services.TradeWords.ItemPopup(stats, rumors);
                    }),
                    // U: equip from your items, unequip from the equipped slots —
                    // ItemVM.ExecuteEquipItem/ExecuteUnequipItem, the double-click
                    // paths SPInventoryVM wires while the screen is open
                    // (decompile-verified).
                    ItemAlternateAction = (item, log) =>
                    {
                        if (ScreenRows.IsDetails(item))
                        {
                            return null; // no item to put on or take off
                        }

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

                            // Some things the game leaves where they are, and says nothing: a
                            // harness while no mount is worn, or another one of what is worn
                            // already (SPInventoryVM.EquipEquipment, read from the game's code,
                            // v1.5.7; round 165). The row tells: it has one less then.
                            int putOn = ScreenRows.Gone(
                                () => ReflectionAccess.ReadProperty<int>(item, "ItemCount", log),
                                () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteEquipItem", log));
                            return putOn > 0 ? $"Equipped {name}." : $"{name} was not equipped.";
                        }

                        return "Move it to your side first, then equip it from your items.";
                    },
                    SuppressEnterActivation = true, // the game's own Confirm completes the trade
                    // Grey while a warehouse of yours holds more than it has room for. The button
                    // has no reason of its own; the screen writes one over it
                    // (InventoryLogic.CanPlayerCompleteTransaction and Inventory.xml, read from the
                    // game's code, v1.5.7; round 164).
                    DoneButton = new DoneButton
                    {
                        DisabledProperty = "IsDoneDisabled", TextProperty = "DoneLbl", ReasonProperty = "OtherSideCapacityExceededText",
                    },
                    BulkMoves = TradeList.BulkMoves,
                });
        }
    }
}
