using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The campaign map camera and terrain, read from the running game (round 84;
    /// decompile-verified v1.4.8). The map screen (SandBox.View.Map.MapScreen, reached
    /// by name — the mod keeps zero SandBox.View references) exposes its MapCameraView,
    /// whose private _cameraTarget is the point the camera looks at, and
    /// IsCameraLockedToPlayerParty / FastMoveCameraToMainParty as public calls.
    /// Terrain comes from the campaign's own map scene: GetFaceIndex needs to know
    /// whether the point is on land or at sea, so both are tried; GetTerrainTypeName
    /// is the game's own word per type ("Plain", "Forest", "Mountain", "Water").
    /// </summary>
    public sealed class MapLookupAdapter : IMapLookupProvider
    {
        private const string InvalidTerrainName = "Invalid";

        private readonly LogService _log;

        public MapLookupAdapter(LogService log)
        {
            _log = log;
        }

        public MapCameraPoint? ReadCameraPoint()
        {
            object? screen = MapScreen();
            if (screen == null)
            {
                return null;
            }

            object? cameraView = ReflectionAccess.ReadProperty<object>(screen, "MapCameraView", _log);
            if (!(ReflectionAccess.ReadProperty<object>(cameraView, "_cameraTarget", _log) is Vec3 target))
            {
                return null;
            }

            bool locked = ReflectionAccess.InvokeParameterlessFunction(screen, "IsCameraLockedToPlayerParty", _log) is bool value && value;
            return new MapCameraPoint(target.x, target.y, locked);
        }

        public string? DescribeTerrainAt(float x, float y)
        {
            IMapScene? scene = Campaign.Current?.MapSceneWrapper;
            if (scene == null)
            {
                return null;
            }

            try
            {
                foreach (bool onLand in new[] { true, false })
                {
                    var position = new CampaignVec2(new Vec2(x, y), onLand);
                    PathFaceRecord face = scene.GetFaceIndex(in position);
                    if (!face.IsValid())
                    {
                        continue;
                    }

                    TerrainType type = scene.GetFaceTerrainType(face);
                    string name = scene.GetTerrainTypeName(type);
                    if (!string.IsNullOrWhiteSpace(name) && name != InvalidTerrainName)
                    {
                        return name;
                    }
                }

                return null;
            }
            catch (Exception exception)
            {
                _log.Error("Reading the map terrain failed.", exception);
                return null;
            }
        }

        public bool ReturnCameraToParty()
        {
            object? screen = MapScreen();
            return screen != null && ReflectionAccess.InvokeParameterlessMethod(screen, "FastMoveCameraToMainParty", _log);
        }

        private static object? MapScreen()
        {
            ScreenBase? top = ScreenManager.TopScreen;
            return top != null && top.GetType().FullName == GameLocation.MapScreenTypeFullName ? top : null;
        }
    }
}
