using System;
using System.Reflection;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The campaign map camera and terrain, read from the running game (rounds 84-85;
    /// decompile-verified v1.4.8). The map screen (SandBox.View.Map.MapScreen, reached
    /// by name — the mod keeps zero SandBox.View references) exposes its MapCameraView,
    /// whose private _cameraTarget is the point the camera looks at, whose protected
    /// TargetCameraDistance is the zoom the camera eases toward (clamped by the game
    /// every tick between 2.5 and the map's maximum height), whose protected
    /// CurrentCameraFollowMode and IdealCameraTarget say that the game has sent it to a
    /// point, and which (FastMoveCameraToPosition, v1.5.7), and whose public
    /// IsCameraLockedToPlayerParty / FastMoveCameraToMainParty / SetCameraMode are the
    /// calls the game itself makes. Terrain comes from the campaign's own map scene:
    /// GetFaceIndex needs to know whether the point is on land or at sea, so land is
    /// tried first and sea second — the map screen's own rule for a clicked point;
    /// GetTerrainTypeName is the game's own word per type ("Plain", "Forest", "Water").
    /// A point the game has no face for is on the map all the same, as under a town's
    /// walls; only the map's own borders say that a point is off it (round 147, v1.5.7).
    /// The terrain's travel penalty is the party-speed model's own constant for it
    /// (private const fields, read as literals), and the party's speed breakdown is
    /// the map bar's own hover tooltip.
    /// </summary>
    public sealed class MapLookupAdapter : IMapLookupProvider
    {
        private const string InvalidTerrainName = "Invalid";

        /// <summary>The game's zoom floor (MapCameraView.OnBeforeTick clamps TargetCameraDistance to 2.5 at least).</summary>
        private const float ClosestCameraDistance = 2.5f;

        /// <summary>The mode of a camera that the game has sent to a point (MapCameraView.CameraFollowMode, v1.5.7). It lasts until the player pans, or the camera goes back to the party.</summary>
        internal const string SentToAPoint = "MoveToPosition";

        /// <summary>This near to its point, in map units, such a camera is there.</summary>
        private const float ThereWithin = 0.5f;

        private const string ForestConstant = "MovingAtForestEffect";
        private const string WaterConstant = "MovingAtWaterEffect";
        private const string DesertConstant = "MovingInDesertEffect";

        private readonly LogService _log;

        public MapLookupAdapter(LogService log)
        {
            _log = log;
        }

        public MapCameraPoint? ReadCameraPoint()
        {
            object? screen = GameLocation.TopMapScreen();
            object? cameraView = CameraView(screen);
            if (screen == null || cameraView == null)
            {
                return null;
            }

            if (!(ReflectionAccess.ReadProperty<object>(cameraView, "_cameraTarget", _log) is Vec3 target))
            {
                return null;
            }

            bool locked = ReflectionAccess.InvokeParameterlessFunction(screen, "IsCameraLockedToPlayerParty", _log) is bool value && value;
            return new MapCameraPoint(target.x, target.y, locked, locked ? MapCameraFlight.None : FlightOf(cameraView, target));
        }

        private MapCameraFlight FlightOf(object cameraView, Vec3 target)
        {
            if (ReflectionAccess.ReadProperty<object>(cameraView, "CurrentCameraFollowMode", _log)?.ToString() != SentToAPoint)
            {
                return MapCameraFlight.None;
            }

            return ReflectionAccess.ReadProperty<object>(cameraView, "IdealCameraTarget", _log) is Vec3 goal
                && goal.AsVec2.Distance(target.AsVec2) > ThereWithin
                    ? MapCameraFlight.OnItsWay
                    : MapCameraFlight.There;
        }

        public MapTerrain? DescribeTerrainAt(float x, float y)
        {
            IMapScene? scene = Campaign.Current?.MapSceneWrapper;
            Vec2 least = Campaign.MapMinimumPosition;
            Vec2 most = Campaign.MapMaximumPosition;
            if (scene == null || !MapLookupComposer.IsOnTheMap(x, y, least.x, least.y, most.x, most.y))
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
                        return new MapTerrain(name, TravelPenaltyPercent(type));
                    }
                }

                return new MapTerrain(string.Empty);
            }
            catch (Exception exception)
            {
                _log.Error("Reading the map terrain failed.", exception);
                return null;
            }
        }

        public bool ReturnCameraToParty()
        {
            object? screen = GameLocation.TopMapScreen();
            return screen != null && ReflectionAccess.InvokeParameterlessMethod(screen, "FastMoveCameraToMainParty", _log);
        }

        /// <summary>
        /// What MapCameraView.HandleLeftMouseButtonClick does after a click with the
        /// mouse (decompile-verified v1.4.8): SetCameraMode(FollowParty) and the
        /// campaign's CameraFollowParty set to the main party, unless the hero is a
        /// prisoner. The follow-mode enum is the view's own nested type, resolved from
        /// the method's parameter so no SandBox.View reference is needed.
        /// </summary>
        public bool FollowParty()
        {
            object? cameraView = CameraView(GameLocation.TopMapScreen());
            if (cameraView == null || Hero.MainHero == null || Hero.MainHero.IsPrisoner)
            {
                return false;
            }

            try
            {
                MethodInfo? method = cameraView.GetType().GetMethod(
                    "SetCameraMode", BindingFlags.Instance | BindingFlags.Public);
                ParameterInfo[] parameters = method?.GetParameters() ?? new ParameterInfo[0];
                if (method == null || parameters.Length != 1 || !parameters[0].ParameterType.IsEnum)
                {
                    _log.Warn("MapCameraView.SetCameraMode(CameraFollowMode) not found; the camera stays free.");
                    return false;
                }

                method.Invoke(cameraView, new[] { Enum.Parse(parameters[0].ParameterType, "FollowParty") });
                Campaign.Current.CameraFollowParty = PartyBase.MainParty;
                return true;
            }
            catch (Exception exception)
            {
                _log.Error("Returning the camera to follow mode failed.", exception);
                return false;
            }
        }

        public string? DescribePartySpeed()
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                return null;
            }

            try
            {
                // The map bar's speed tooltip, verbatim (MapInfoVM asks for the army's
                // speed when in one); reading it fires the same "inspected party speed"
                // game event a hover does.
                return TooltipReader.ComposeRows(CampaignUIHelper.GetPartySpeedTooltip(considerArmySpeed: true), _log);
            }
            catch (Exception exception)
            {
                _log.Error("Reading the party speed tooltip failed.", exception);
                return null;
            }
        }

        public MapCameraZoom? ReadZoom()
        {
            object? cameraView = CameraView(GameLocation.TopMapScreen());
            if (cameraView == null)
            {
                return null;
            }

            float distance = ReflectionAccess.ReadProperty<float>(cameraView, "CameraDistance", _log);
            float target = ReflectionAccess.ReadProperty<float>(cameraView, "TargetCameraDistance", _log);
            float max = ReflectionAccess.ReadProperty<float>(cameraView, "MaximumCameraHeight", _log);
            return new MapCameraZoom(distance, target, ClosestCameraDistance, max);
        }

        public bool SetZoomTarget(float distance)
        {
            object? cameraView = CameraView(GameLocation.TopMapScreen());
            return cameraView != null && ReflectionAccess.WriteProperty(cameraView, "TargetCameraDistance", distance, _log);
        }

        private object? CameraView(object? screen)
        {
            return screen == null ? null : ReflectionAccess.ReadProperty<object>(screen, "MapCameraView", _log);
        }

        /// <summary>
        /// The speed rule's base penalty for a terrain type, as a positive percent:
        /// DefaultPartySpeedCalculatingModel.CalculateFinalSpeed (decompile-verified
        /// v1.4.8) slows a party in forest by MovingAtForestEffect, crossing water,
        /// rivers, fords and bridges by MovingAtWaterEffect, and in desert or dunes by
        /// MovingInDesertEffect; snow terrain itself costs nothing (only snowy weather
        /// does), and perks or culture only ever shrink these. Null when no penalty.
        /// </summary>
        private int? TravelPenaltyPercent(TerrainType type)
        {
            string? constant;
            switch (type)
            {
                case TerrainType.Forest:
                    constant = ForestConstant;
                    break;
                case TerrainType.Water:
                case TerrainType.River:
                case TerrainType.UnderBridge:
                case TerrainType.Bridge:
                case TerrainType.Fording:
                    constant = WaterConstant;
                    break;
                case TerrainType.Desert:
                case TerrainType.Dune:
                    constant = DesertConstant;
                    break;
                default:
                    return null;
            }

            float? factor = ReadSpeedModelConstant(constant);
            if (factor == null || factor.Value >= 0f)
            {
                return null;
            }

            return (int)Math.Round(-factor.Value * 100f, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// The model keeps its penalties as private const fields; a literal field keeps
        /// its value in metadata, so the number comes from the game, never from us. The
        /// running campaign's model is asked first (a mod's subclass inherits the
        /// fields), the default model as the fallback.
        /// </summary>
        private float? ReadSpeedModelConstant(string name)
        {
            Type? liveModel = null;
            try
            {
                liveModel = Campaign.Current?.Models?.PartySpeedCalculatingModel?.GetType();
            }
            catch (Exception exception)
            {
                _log.Error("Reading the party speed model failed.", exception);
            }

            foreach (Type? candidate in new[] { liveModel, typeof(DefaultPartySpeedCalculatingModel) })
            {
                for (Type? type = candidate; type != null; type = type.BaseType)
                {
                    FieldInfo? field = type.GetField(
                        name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (field != null && field.IsLiteral && field.GetRawConstantValue() is float value)
                    {
                        return value;
                    }
                }
            }

            _log.WarnOnce($"The party speed model has no constant '{name}'; terrain penalties stay unspoken.");

            return null;
        }
    }
}
