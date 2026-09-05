using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeMapLookupProvider : IMapLookupProvider
    {
        public MapCameraPoint? Camera;

        /// <summary>Terrain by point; null everywhere means off the map.</summary>
        public Func<float, float, MapTerrain?> Terrain = (_, __) => new MapTerrain("Steppe");

        public string? PartySpeed;

        public int ReturnCalls;

        public int FollowCalls;

        public bool ReturnSucceeds = true;

        /// <summary>Null means the map is not up; the fake snaps the distance to every target it is given.</summary>
        public MapCameraZoom? Zoom = new MapCameraZoom(distance: 38f, targetDistance: 38f, minDistance: 2.5f, maxDistance: 202.5f);

        public readonly List<float> ZoomTargets = new List<float>();

        public MapCameraPoint? ReadCameraPoint() => Camera;

        public MapTerrain? DescribeTerrainAt(float x, float y) => Terrain(x, y);

        public bool ReturnCameraToParty()
        {
            ReturnCalls++;
            return ReturnSucceeds;
        }

        public bool FollowParty()
        {
            FollowCalls++;
            if (Camera != null)
            {
                Camera = new MapCameraPoint(Camera.Value.X, Camera.Value.Y, isLockedToParty: true);
            }

            return true;
        }

        public string? DescribePartySpeed() => PartySpeed;

        public MapCameraZoom? ReadZoom() => Zoom;

        public bool SetZoomTarget(float distance)
        {
            if (Zoom == null)
            {
                return false;
            }

            ZoomTargets.Add(distance);
            Zoom = new MapCameraZoom(distance, distance, Zoom.Value.MinDistance, Zoom.Value.MaxDistance);
            return true;
        }
    }
}
