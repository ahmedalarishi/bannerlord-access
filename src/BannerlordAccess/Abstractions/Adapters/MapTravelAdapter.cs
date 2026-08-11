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
                string modeName = Campaign.Current.TimeControlMode.ToString();
                bool paused = CampaignStatusComposer.IsPausedMode(modeName);
                bool locked = Campaign.Current.TimeControlModeLock;
                bool forced = CampaignStatusComposer.IsForcedTimeMode(modeName);
                return new MapPartyState(party.Position.X, party.Position.Y, party.Speed, paused, locked, forced);
            }
            catch (Exception exception)
            {
                _log.Error("Reading main party state failed.", exception);
                return null;
            }
        }

        private const string PartyIdPrefix = "party:";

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

            // Visible mobile parties (raiders, lords, caravans): IsVisible is the game's
            // own spotting state, so this offers exactly what a sighted player sees.
            foreach (MobileParty party in Campaign.Current.MobileParties)
            {
                if (party == null || party == MobileParty.MainParty || !party.IsActive || !party.IsVisible)
                {
                    continue;
                }

                string? name = party.Name?.ToString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                into.Add(new MapDestination(
                    PartyIdPrefix + party.StringId,
                    name!,
                    party.Position.X, party.Position.Y,
                    MapDestinationCategories.Parties));
            }
        }

        public bool TryTravelTo(string destinationId)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return false;
            }

            if (destinationId.StartsWith(PartyIdPrefix, StringComparison.Ordinal))
            {
                return TryEngageParty(destinationId.Substring(PartyIdPrefix.Length));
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
                _log.Info($"Travel refused by the navigation check: {destination.Name} ({DescribeCommandState()}).");
                return false;
            }

            // The arrow keys steer the party directly (PartyMove* bindings) and leave
            // ForceAiNoPathMode set; while it is up, the map view re-issues "go to
            // current position" every tick, silently stomping any travel command. The
            // game's own click handler clears it (MapScreen, decompile-verified) — so
            // must we. This was the "G refuses after pressing arrows" field bug.
            MobileParty.MainParty.ForceAiNoPathMode = false;
            MobileParty.MainParty.SetMoveGoToSettlement(destination, navigationType, isTargetingPort);
            _log.Info($"Travel command issued: {destination.Name} ({navigationType}; {DescribeCommandState()}).");
            return true;
        }

        /// <summary>
        /// Campaign state that decides whether an accepted move command actually moves the
        /// party — logged with every command so "G did nothing" reports are diagnosable.
        /// </summary>
        private static string DescribeCommandState()
        {
            Campaign? campaign = Campaign.Current;
            MobileParty? party = MobileParty.MainParty;
            if (campaign == null || party == null)
            {
                return "no campaign";
            }

            return $"mode={campaign.TimeControlMode}, lock={campaign.TimeControlModeLock}, "
                + $"mapEvent={party.MapEvent != null}";
        }

        /// <summary>
        /// Mirror of the game's own party click (MobilePartyVisual.OnMapClick,
        /// decompile-verified): same-sea check, CanPlayerNavigateToPosition for the
        /// navigation type, then SetMoveEngageParty.
        /// </summary>
        private bool TryEngageParty(string partyId)
        {
            MobileParty? target = null;
            foreach (MobileParty party in Campaign.Current.MobileParties)
            {
                if (party != null && party.StringId == partyId)
                {
                    target = party;
                    break;
                }
            }

            if (target == null || !target.IsActive)
            {
                _log.Warn($"Engage target '{partyId}' no longer resolves to a party.");
                return false;
            }

            if (target.IsCurrentlyAtSea != MobileParty.MainParty.IsCurrentlyAtSea
                || !NavigationHelper.CanPlayerNavigateToPosition(
                    target.Position, out MobileParty.NavigationType navigationType))
            {
                _log.Info($"Engage refused by the navigation check: {target.Name} ({DescribeCommandState()}).");
                return false;
            }

            MobileParty.MainParty.ForceAiNoPathMode = false; // clear arrow-steering, as the click does
            MobileParty.MainParty.SetMoveEngageParty(target, navigationType);
            _log.Info($"Engage command issued: {target.Name} ({navigationType}; {DescribeCommandState()}).");
            return true;
        }

        public void Stop()
        {
            if (MobileParty.MainParty == null)
            {
                return;
            }

            MobileParty.MainParty.ForceAiNoPathMode = false; // clear arrow-steering, as the click does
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
