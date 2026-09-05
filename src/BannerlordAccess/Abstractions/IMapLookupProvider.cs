namespace BannerlordAccess.Abstractions
{
    /// <summary>Where the campaign map camera is looking, re-read live per query.</summary>
    public readonly struct MapCameraPoint
    {
        public MapCameraPoint(float x, float y, bool isLockedToParty)
        {
            X = x;
            Y = y;
            IsLockedToParty = isLockedToParty;
        }

        /// <summary>The camera's focus point on the map, in map units.</summary>
        public float X { get; }

        public float Y { get; }

        /// <summary>True while the camera follows the party (the game's default); false once the player panned away.</summary>
        public bool IsLockedToParty { get; }
    }

    /// <summary>
    /// The campaign seam for map lookup (round 84): the camera's focus point and lock
    /// state, the terrain under any point, and the game's own "back to the party"
    /// camera move. The party and the settlements come from IMapTravelProvider.
    /// </summary>
    public interface IMapLookupProvider
    {
        /// <summary>Null when the map screen is not up.</summary>
        MapCameraPoint? ReadCameraPoint();

        /// <summary>The game's word for the terrain at a point ("Plain", "Forest"); null off the map.</summary>
        string? DescribeTerrainAt(float x, float y);

        /// <summary>The game's fast camera move back onto the party; false when the map is not up.</summary>
        bool ReturnCameraToParty();
    }
}
