using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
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

        private static string? ReadStats(object? itemViewModel, string elementPath, LogService log)
        {
            return ReflectionAccess.Guard<string?>(log, "item stats read", null, () =>
            {
                object? boxedElement = ReflectionAccess.ReadProperty<object>(itemViewModel, elementPath, log);
                if (!(boxedElement is EquipmentElement element) || element.Item == null)
                {
                    return null;
                }

                // A neutral invoked type keeps the registry-driven ctor refresh inert;
                // the item refresher then fills the list exactly as a hover would.
                var tooltip = new PropertyBasedTooltipVM(typeof(string), Array.Empty<object>());
                TaleWorlds.CampaignSystem.ViewModelCollection.TooltipRefresherCollection
                    .RefreshItemTooltip(tooltip, new object[] { element });
                return TooltipReader.ComposeRows(tooltip.TooltipPropertyList, log);
            });
        }
    }
}
