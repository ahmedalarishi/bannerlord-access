namespace BannerlordAccess.Abstractions
{
    /// <summary>Whether the game itself has sent its camera to a point of the map, as its click on a notice does (round 162).</summary>
    public enum MapCameraFlight
    {
        /// <summary>No: the camera follows the party, or it is where the player panned it.</summary>
        None,

        /// <summary>It is on its way there, or about to set off.</summary>
        OnItsWay,

        /// <summary>It is there, and stays until the player pans it or brings it back.</summary>
        There,
    }

    /// <summary>Where the campaign map camera is looking, re-read live per query.</summary>
    public readonly struct MapCameraPoint
    {
        public MapCameraPoint(float x, float y, bool isLockedToParty, MapCameraFlight flight = MapCameraFlight.None)
        {
            X = x;
            Y = y;
            IsLockedToParty = isLockedToParty;
            Flight = flight;
        }

        /// <summary>The camera's focus point on the map, in map units.</summary>
        public float X { get; }

        public float Y { get; }

        /// <summary>True while the camera follows the party (the game's default); false once the player panned away.</summary>
        public bool IsLockedToParty { get; }

        /// <summary>Where the camera is on a way that the game sent it.</summary>
        public MapCameraFlight Flight { get; }
    }

    /// <summary>
    /// The terrain at a map point: the game's own word for it, and how much the game's
    /// party-speed rule slows travel over it (round 85). The percentage is the rule's
    /// base penalty — scouting perks and culture reduce it, never raise it — so it is
    /// spoken as "up to". Null when the terrain carries no penalty.
    /// </summary>
    public readonly struct MapTerrain
    {
        public MapTerrain(string name, int? slowsTravelByPercent = null)
        {
            Name = name;
            SlowsTravelByPercent = slowsTravelByPercent;
        }

        /// <summary>The game's word for the ground; empty where the game has none, as under a town's walls.</summary>
        public string Name { get; }

        public int? SlowsTravelByPercent { get; }
    }

    /// <summary>The campaign map camera's zoom, in map units of camera distance (round 85).</summary>
    public readonly struct MapCameraZoom
    {
        public MapCameraZoom(float distance, float targetDistance, float minDistance, float maxDistance)
        {
            Distance = distance;
            TargetDistance = targetDistance;
            MinDistance = minDistance;
            MaxDistance = maxDistance;
        }

        /// <summary>The current (smoothed) camera distance.</summary>
        public float Distance { get; }

        /// <summary>The distance the camera is easing toward.</summary>
        public float TargetDistance { get; }

        /// <summary>The closest the game allows.</summary>
        public float MinDistance { get; }

        /// <summary>The farthest the game allows (the map's maximum height).</summary>
        public float MaxDistance { get; }
    }

    /// <summary>
    /// The campaign seam for map lookup (round 84): the camera's focus point and lock
    /// state, the terrain under any point, the game's own "back to the party" camera
    /// move — and, since round 85, the camera's zoom, the party's own speed breakdown,
    /// and the follow-the-party mode switch a map click makes. The party and the
    /// settlements come from IMapTravelProvider.
    /// </summary>
    public interface IMapLookupProvider
    {
        /// <summary>Null when the map screen is not up.</summary>
        MapCameraPoint? ReadCameraPoint();

        /// <summary>The terrain at a point, with the game's travel penalty for it; null beyond the map's borders.</summary>
        MapTerrain? DescribeTerrainAt(float x, float y);

        /// <summary>The game's fast camera move back onto the party; false when the map is not up.</summary>
        bool ReturnCameraToParty();

        /// <summary>
        /// The camera follows the party again without an animation — what the game
        /// does after a map click; false when the map is not up.
        /// </summary>
        bool FollowParty();

        /// <summary>
        /// The party's speed as the map bar's hover tooltip explains it, composed into
        /// one line ("Party Speed. Base: 4.6. Forest: -1.38. Total: 3.2"); null when
        /// unavailable.
        /// </summary>
        string? DescribePartySpeed();

        /// <summary>Null when the map screen is not up.</summary>
        MapCameraZoom? ReadZoom();

        /// <summary>Sets the distance the camera eases toward; the game clamps it too. False when the map is not up.</summary>
        bool SetZoomTarget(float distance);
    }
}
