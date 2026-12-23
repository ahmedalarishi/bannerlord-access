using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// What the campaign map shows under the mouse over a settlement or a party, in words (round
    /// 158). Which tooltip it is, a battle's, a siege's, an army's or the thing's own, is the
    /// game's choice, mirrored call for call (SettlementVisual.OnHover and MobilePartyVisual.OnHover,
    /// read from its code, v1.5.7). What it says comes through <see cref="GameTooltips"/>.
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
                return GameTooltips.Read(log, null, typeof(MapEvent), settlement.Party.MapEvent);
            }

            return settlement.SiegeEvent != null
                ? GameTooltips.Read(log, null, typeof(SiegeEvent), settlement.SiegeEvent)
                : GameTooltips.Read(log, settlement.Party, typeof(Settlement), settlement);
        }

        internal static string? Over(MobileParty party, LogService log)
        {
            if (!party.IsVisible)
            {
                return null;
            }

            if (party.MapEvent != null)
            {
                return GameTooltips.Read(log, null, typeof(MapEvent), party.MapEvent);
            }

            if (party.Army != null && party.Army.DoesLeaderPartyAndAttachedPartiesContain(party))
            {
                return party.Army.LeaderParty.SiegeEvent != null
                    ? GameTooltips.Read(log, null, typeof(SiegeEvent), party.Army.LeaderParty.SiegeEvent)
                    : GameTooltips.Read(log, null, typeof(Army), party.Army, false, true);
            }

            return party.SiegeEvent != null
                ? GameTooltips.Read(log, null, typeof(SiegeEvent), party.SiegeEvent)
                : GameTooltips.Read(log, party.Party, typeof(MobileParty), party, false, true);
        }
    }
}
