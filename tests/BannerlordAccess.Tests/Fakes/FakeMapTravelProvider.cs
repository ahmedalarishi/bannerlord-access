using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>A scripted campaign map: destinations, the party's state, and the commands received.</summary>
    public sealed class FakeMapTravelProvider : IMapTravelProvider
    {
        public readonly List<MapDestination> Destinations = new List<MapDestination>();
        public MapPartyState? Party = new MapPartyState(0f, 0f, speedPerHour: 10f, isTimePaused: false);
        public readonly List<string> TravelRequests = new List<string>();
        public readonly List<(float X, float Y)> PointTravelRequests = new List<(float X, float Y)>();
        public TravelVerdict Verdict = TravelVerdict.Accepted;
        public PointTravelVerdict PointVerdict = PointTravelVerdict.Accepted;
        public int StopCalls;
        public bool ThrowOnCollect;
        public bool ThrowOnTravel;

        public MapPartyState? ReadParty() => Party;

        public void CollectDestinations(List<MapDestination> into)
        {
            if (ThrowOnCollect)
            {
                throw new System.InvalidOperationException("boom");
            }

            into.AddRange(Destinations);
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
