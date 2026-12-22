using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>A scripted campaign map: destinations, the party's state, and the commands received.</summary>
    public sealed class FakeMapTravelProvider : IMapTravelProvider
    {
        public readonly List<MapDestination> Destinations = new List<MapDestination>();
        public MapPartyState? Party = PartyAt(0f, 0f);
        public readonly List<string> TravelRequests = new List<string>();
        public readonly List<(float X, float Y)> PointTravelRequests = new List<(float X, float Y)>();
        public TravelVerdict Verdict = TravelVerdict.Accepted;
        public PointTravelVerdict PointVerdict = PointTravelVerdict.Accepted;
        public int StopCalls;
        public bool ThrowOnCollect;
        public bool ThrowOnTravel;

        /// <summary>The game's tooltip over a destination, by the destination's id. One that is not here has none.</summary>
        public readonly Dictionary<string, string> Tooltips = new Dictionary<string, string>();

        public bool ThrowOnDescribe;

        /// <summary>The game's link to a destination's encyclopedia page, by the destination's id. One that is not here has no page.</summary>
        public readonly Dictionary<string, string> Links = new Dictionary<string, string>();

        public bool ThrowOnLink;

        /// <summary>The parties of the campaign by the game's id for them, and which of them the player's party sees now.</summary>
        public readonly Dictionary<string, MapParty> Parties = new Dictionary<string, MapParty>();
        public readonly List<string> InSight = new List<string>();
        public bool ThrowOnSight;

        public double? CampaignHours { get; set; } = 1000;

        /// <summary>The party the player's own rides after now. The game ends that by itself, and here the test does.</summary>
        public string? ChasedPartyId { get; set; }

        /// <summary>
        /// A party at a place, 10 units an hour fast, with time stopped or in normal play. The clock
        /// waits for nobody here: a test of that takes CampaignStatusComposer.PartyStateOf.
        /// </summary>
        public static MapPartyState PartyAt(float x, float y, bool paused = false, bool locked = false)
        {
            string mode = paused ? "Stop" : "StoppablePlay";
            return CampaignStatusComposer.PartyStateOf(x, y, speedPerHour: 10f, mode, mode, locked);
        }

        public MapPartyState? ReadParty() => Party;

        public void CollectDestinations(List<MapDestination> into)
        {
            if (ThrowOnCollect)
            {
                throw new System.InvalidOperationException("boom");
            }

            into.AddRange(Destinations);
        }

        public string? DescribeDestination(string destinationId)
        {
            if (ThrowOnDescribe)
            {
                throw new System.InvalidOperationException("boom");
            }

            return Tooltips.TryGetValue(destinationId, out string? tooltip) ? tooltip : null;
        }

        public void CollectPartiesInSight(List<string> into)
        {
            if (ThrowOnSight)
            {
                throw new System.InvalidOperationException("boom");
            }

            into.AddRange(InSight);
        }

        public bool ThrowOnParty;

        public MapParty? DescribeParty(string partyId)
        {
            if (ThrowOnParty)
            {
                throw new System.InvalidOperationException("boom");
            }

            return Parties.TryGetValue(partyId, out MapParty party) ? party : (MapParty?)null;
        }

        public string? EncyclopediaLinkOf(string destinationId)
        {
            if (ThrowOnLink)
            {
                throw new System.InvalidOperationException("boom");
            }

            return Links.TryGetValue(destinationId, out string? link) ? link : null;
        }

        public TravelVerdict TryTravelTo(string destinationId)
        {
            TravelRequests.Add(destinationId);
            if (ThrowOnTravel)
            {
                throw new System.InvalidOperationException("boom");
            }

            return Verdict;
        }

        public PointTravelVerdict TryTravelToPoint(float x, float y)
        {
            PointTravelRequests.Add((x, y));
            return PointVerdict;
        }

        public void Stop() => StopCalls++;

        /// <summary>The game's reason why its map actions are off, such as a prisoner's; null where they are on.</summary>
        public string? MapActionRefusalText;

        public string? MapActionRefusal() => MapActionRefusalText;
    }
}
