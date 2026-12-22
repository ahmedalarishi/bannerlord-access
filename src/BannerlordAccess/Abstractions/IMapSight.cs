using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What the player's party sees on the campaign map now (round 158). A party goes by the game's
    /// own id. Every read asks the game anew.
    /// </summary>
    public interface IMapSight
    {
        /// <summary>The campaign's own clock in hours, or null without a campaign.</summary>
        double? CampaignHours { get; }

        /// <summary>The parties in sight, the player's own left out. It is asked in every frame, so it reads no more than that.</summary>
        void CollectPartiesInSight(List<string> into);

        /// <summary>A party, in sight or not, or null where the game has none of this id any more, or no name for it.</summary>
        MapParty? DescribeParty(string partyId);

        /// <summary>The party that the player's own rides after now, by an order of G or of a click. Null where it follows nobody.</summary>
        string? ChasedPartyId { get; }
    }
}
