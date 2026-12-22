using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// What the campaign map shows under the mouse over a settlement or a party, in words (round
    /// 158). Which tooltip it is, a battle's, a siege's, an army's or the thing's own, is the
    /// game's choice, mirrored call for call (SettlementVisual.OnHover and MobilePartyVisual.OnHover,
    /// read from its code, v1.5.7). What it says is the game's own: the tooltip fills itself, as at
    /// a hover, through the refresher the game registered for it (TooltipBaseVM.InvokeRefreshData).
    /// It is the view a hover opens with, not the longer one behind the key it names.
    ///
    /// Null where a hover shows nothing. What is out of sight has nothing on the map to hover, a
    /// quest's party among them.
    /// </summary>
    internal static class MapTooltip
    {
        internal static string? Over(Settlement settlement, LogService log)
        {
            if (!settlement.IsVisible)
            {
                return null;
            }

            if (settlement.Party.MapEvent != null)
            {
                return Read(log, null, typeof(MapEvent), settlement.Party.MapEvent);
            }

            return settlement.SiegeEvent != null
                ? Read(log, null, typeof(SiegeEvent), settlement.SiegeEvent)
                : Read(log, settlement.Party, typeof(Settlement), settlement);
        }

        internal static string? Over(MobileParty party, LogService log)
        {
            if (!party.IsVisible)
            {
                return null;
            }

            if (party.MapEvent != null)
            {
                return Read(log, null, typeof(MapEvent), party.MapEvent);
            }

            if (party.Army != null && party.Army.DoesLeaderPartyAndAttachedPartiesContain(party))
            {
                return party.Army.LeaderParty.SiegeEvent != null
                    ? Read(log, null, typeof(SiegeEvent), party.Army.LeaderParty.SiegeEvent)
                    : Read(log, null, typeof(Army), party.Army, false, true);
            }

            return party.SiegeEvent != null
                ? Read(log, null, typeof(SiegeEvent), party.SiegeEvent)
                : Read(log, party.Party, typeof(MobileParty), party, false, true);
        }

        /// <param name="parley">The party the tooltip may offer a parley with; null for a tooltip that offers none.</param>
        /// <param name="kind">The type the game has registered the tooltip under.</param>
        /// <param name="arguments">What the game hands its refresher at a hover.</param>
        private static string? Read(LogService log, PartyBase? parley, Type kind, params object[] arguments)
        {
            HashSet<string> aboutKeys = RowsAboutKeys(parley);
            var tooltip = new PropertyBasedTooltipVM(kind, arguments);

            // What stands in front of a party's number (the callers of
            // TooltipRefresherCollection.AddPartyTroopProperties, read from the game's code, v1.5.7).
            var numbers = new TroopNumbers(
                GameTexts.FindText("str_map_tooltip_troops").ToString(),
                GameTexts.FindText("str_map_tooltip_prisoners").ToString());
            return TooltipReader.ComposeRows(
                tooltip.TooltipPropertyList.Where(row => !aboutKeys.Contains(row.ValueLabel)), log, inWords: numbers.InWords);
        }

        /// <summary>
        /// The rows at the tooltip's end are no part of the place: which key to hold for the longer
        /// view, and where a parley is possible, how to click for it. They are asked of the method
        /// that writes them into the tooltip, so that they are known in every language.
        /// </summary>
        private static HashSet<string> RowsAboutKeys(PartyBase? parley)
        {
            // A neutral type keeps the tooltip's own refresh, which goes by the registry, inert.
            var rows = new PropertyBasedTooltipVM(typeof(string), Array.Empty<object>());
            TooltipRefresherCollection.AddTooltipHintProperties(rows, isExtendInfoAvailable: true, parley);
            return new HashSet<string>(rows.TooltipPropertyList.Select(row => row.ValueLabel).Where(text => !string.IsNullOrEmpty(text)));
        }
    }
}
