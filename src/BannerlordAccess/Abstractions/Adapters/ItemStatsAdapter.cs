using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The item-stats tooltip a sighted player hovers for — armor values, weapon
    /// damage, speed, reach, requirements. Built by the game's OWN generator:
    /// TooltipRefresherCollection.RefreshItemTooltip fills a PropertyBasedTooltipVM
    /// from a boxed EquipmentElement (decompile-verified v1.4.8 and v1.5.7); its rows read
    /// through the shared tooltip walker, so what speaks is what hovers.
    ///
    /// One thing is not taken from it: the name. The generator's numbers have an item's
    /// quality counted in, but its title is the plain item, "Leather Scale Armor" for a
    /// "Legendary Leather Scale Armor" (read from the game's code, v1.5.7). The trade
    /// screen's own panel shows the full name (ItemMenuVM.ItemName, from the row's
    /// EquipmentElement.GetModifiedItemName), so the line begins with that. The smelting
    /// list's tooltip does show the plain name; there the full one is the owner's choice,
    /// as on the row itself (rounds 122 and 124).
    /// </summary>
    internal static class ItemStatsAdapter
    {
        /// <summary>The stats of a row on the trade screen, and of an item in a barter, which holds its stack under the same name (ItemVM and ItemBarterable, read from the game's code, v1.5.7).</summary>
        internal static string? ReadItemStats(object? itemViewModel, LogService log) =>
            ReadStats(itemViewModel, "ItemRosterElement.EquipmentElement", log);

        /// <summary>The stats of a weapon on the smithy's Smelt tab, whose row holds the item itself.</summary>
        internal static string? ReadSmeltingItemStats(object? itemViewModel, LogService log) =>
            ReadStats(itemViewModel, "EquipmentElement", log);

        /// <summary>The hint of a piece on the smithy's Forge tab: its kind, its own numbers, and the materials it takes.</summary>
        internal static string? ReadPieceStats(object? pieceViewModel, LogService log)
        {
            return ReflectionAccess.Guard<string?>(log, "crafting piece stats read", null, () =>
                ReflectionAccess.ReadProperty<object>(pieceViewModel, "CraftingPiece", log) is WeaponDesignElement element
                    ? ReadTooltip(TooltipRefresherCollection.RefreshCraftingPartTooltip, element, log)
                    : null);
        }

        private static string? ReadStats(object? itemViewModel, string elementPath, LogService log)
        {
            return ReflectionAccess.Guard<string?>(log, "item stats read", null, () =>
                ReflectionAccess.ReadProperty<object>(itemViewModel, elementPath, log) is EquipmentElement element
                    && element.Item != null
                    ? ReadTooltip(TooltipRefresherCollection.RefreshItemTooltip, element, log, element.GetModifiedItemName()?.ToString())
                    : null);
        }

        /// <param name="title">The name to say in place of the tooltip's own title; null keeps the title.</param>
        private static string? ReadTooltip(Action<PropertyBasedTooltipVM, object[]> refresh, object subject, LogService log, string? title = null) =>
            TooltipReader.ComposeRows(Rows(refresh, subject), log, title);

        /// <summary>
        /// The rows that a refresher of the game's makes for the popup of a thing, a troop's too. A
        /// neutral invoked type keeps the tooltip's own refresh, which goes by a registry, inert;
        /// the refresher then fills the list exactly as a hover would.
        /// </summary>
        internal static IEnumerable<TooltipProperty> Rows(Action<PropertyBasedTooltipVM, object[]> refresh, object subject)
        {
            var tooltip = new PropertyBasedTooltipVM(typeof(string), Array.Empty<object>());
            refresh(tooltip, new[] { subject });
            return tooltip.TooltipPropertyList;
        }
    }
}
