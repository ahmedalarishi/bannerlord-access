using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The parties in sight, for the lines about those that come into it (round 158). In sight is
    /// what the brackets' category Parties lists: the game's own word on whether the player's party
    /// has spotted one.
    /// </summary>
    public sealed partial class MapTravelAdapter
    {
        public double? CampaignHours => Campaign.Current == null ? (double?)null : CampaignTime.Now.ToHours;

        public void CollectPartiesInSight(List<string> into)
        {
            if (Campaign.Current == null)
            {
                return;
            }

            foreach (MobileParty party in Campaign.Current.MobileParties)
            {
                if (IsInSight(party))
                {
                    into.Add(party.StringId);
                }
            }
        }

        public MapParty? DescribeParty(string partyId)
        {
            MobileParty? party = PartyOf(partyId);
            string? name = party == null ? null : NameOf(party);
            if (party == null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return new MapParty(
                name!, MapParty.TypeOf(IsEnemy(party), party.IsLordParty, party.IsCaravan, party.IsVillager), party.AttachedTo != null);
        }

        private static bool IsInSight(MobileParty? party) =>
            party != null && party != MobileParty.MainParty && party.IsActive && party.IsVisible;

        private static MobileParty? PartyOf(string partyId) =>
            Campaign.Current?.MobileParties.FirstOrDefault(party => party != null && party.StringId == partyId && party.IsActive);
    }
}
