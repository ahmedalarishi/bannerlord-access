using System;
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
    /// from a boxed EquipmentElement (decompile-verified v1.4.8); its rows read
    /// through the shared tooltip walker, so what speaks is what hovers.
    /// </summary>
    internal static class ItemStatsAdapter
    {
        /// <summary>The stats of a row on the trade screen.</summary>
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
                    ? ReadTooltip(TooltipRefresherCollection.RefreshItemTooltip, element, log)
                    : null);
        }

        /// <summary>
        /// A neutral invoked type keeps the tooltip's own refresh, which goes by a registry,
        /// inert; the refresher then fills the list exactly as a hover would.
        /// </summary>
        private static string? ReadTooltip(Action<PropertyBasedTooltipVM, object[]> refresh, object subject, LogService log)
        {
            var tooltip = new PropertyBasedTooltipVM(typeof(string), Array.Empty<object>());
            refresh(tooltip, new[] { subject });
            return TooltipReader.ComposeRows(tooltip.TooltipPropertyList, log);
        }
    }
}
