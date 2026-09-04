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
        public bool TravelSucceeds = true;
        public int StopCalls;
        public bool ThrowOnCollect;

        public MapPartyState? ReadParty() => Party;

        public void CollectDestinations(List<MapDestination> into)
        {
            if (ThrowOnCollect)
            {
                throw new System.InvalidOperationException("boom");
            }

            into.AddRange(Destinations);
        }

        public bool TryTravelTo(string destinationId)
        {
            TravelRequests.Add(destinationId);
            return TravelSucceeds;
        }

        public void Stop() => StopCalls++;
    }
}
