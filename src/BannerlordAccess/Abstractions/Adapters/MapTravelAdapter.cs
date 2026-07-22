using System;
using System.Collections.Generic;
using BannerlordAccess.Services;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The campaign seam for keyboard travel. Destinations come from Settlement.All
    /// (towns, castles, villages), and travel issues exactly the call the game's own
    /// settlement click makes: NavigationHelper.GetInteractionDataForMainParty followed
    /// by SetMoveGoToSettlement (decompile-verified from SettlementVisual.OnMapClick).
    /// Everything re-queries live and returns safe defaults without a campaign.
    /// </summary>
    public sealed class MapTravelAdapter : IMapTravelProvider
    {
        private readonly LogService _log;

        public MapTravelAdapter(LogService log)
        {
            _log = log;
        }

        public MapPartyState? ReadParty()
        {
            try
            {
                if (Campaign.Current == null || MobileParty.MainParty == null)
                {
                    return null;
                }

                MobileParty party = MobileParty.MainParty;
                bool paused = Campaign.Current.TimeControlMode.ToString()
                    .IndexOf("Stop", StringComparison.OrdinalIgnoreCase) >= 0;
                bool locked = Campaign.Current.TimeControlModeLock;
                return new MapPartyState(party.Position.X, party.Position.Y, party.Speed, paused, locked);
            }
            catch (Exception exception)
            {
                _log.Error("Reading main party state failed.", exception);
                return null;
            }
        }

        public void CollectDestinations(List<MapDestination> into)
        {
            if (Campaign.Current == null)
            {
                return;
            }

            foreach (Settlement settlement in Settlement.All)
            {
                if (settlement == null)
                {
                    continue;
                }

                string? category = Categorize(settlement);
                if (category == null)
                {
                    continue;
                }

                string? name = settlement.Name?.ToString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var gate = settlement.GatePosition;
                into.Add(new MapDestination(settlement.StringId, name!, gate.X, gate.Y, category));
            }
        }

        public bool TryTravelTo(string destinationId)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return false;
            }

            Settlement? destination = Settlement.Find(destinationId);
            if (destination == null)
            {
                _log.Warn($"Travel target '{destinationId}' no longer resolves to a settlement.");
                return false;
            }

            NavigationHelper.GetInteractionDataForMainParty(
                destination,
                out bool canNavigate,
                out MobileParty.NavigationType navigationType,
                out bool isTargetingPort);
            if (!canNavigate)
            {
                return false;
            }

            MobileParty.MainParty.SetMoveGoToSettlement(destination, navigationType, isTargetingPort);
            _log.Info($"Travel command issued: {destination.Name} ({navigationType}).");
            return true;
        }

        public void Stop()
        {
            if (MobileParty.MainParty == null)
            {
                return;
            }

            MobileParty.MainParty.SetMoveModeHold();
            _log.Info("Party set to hold.");
        }

        private static string? Categorize(Settlement settlement)
        {
            if (settlement.IsTown)
            {
                return MapDestinationCategories.Towns;
            }

            if (settlement.IsCastle)
            {
                return MapDestinationCategories.Castles;
            }

            return settlement.IsVillage ? MapDestinationCategories.Villages : null;
        }
    }
}
