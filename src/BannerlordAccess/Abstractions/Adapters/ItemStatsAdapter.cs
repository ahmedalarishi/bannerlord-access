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
        internal static string? ReadItemStats(object? itemViewModel, LogService log)
        {
            return ReflectionAccess.Guard<string?>(log, "item stats read", null, () =>
            {
                object? boxedElement = ReflectionAccess.ReadProperty<object>(
                    itemViewModel, "ItemRosterElement.EquipmentElement", log);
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
