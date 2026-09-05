using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeMapLookupProvider : IMapLookupProvider
    {
        public MapCameraPoint? Camera;

        /// <summary>Terrain by point; null everywhere means off the map.</summary>
        public Func<float, float, string?> Terrain = (_, __) => "Steppe";

        public int ReturnCalls;

        public bool ReturnSucceeds = true;

        public MapCameraPoint? ReadCameraPoint() => Camera;

        public string? DescribeTerrainAt(float x, float y) => Terrain(x, y);

        public bool ReturnCameraToParty()
        {
            ReturnCalls++;
            return ReturnSucceeds;
        }
    }
}
