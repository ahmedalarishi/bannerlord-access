using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Navigation targets for the training field. Progressive disclosure: the training area
    /// centers are always offered; the weapon-rack icons only for the area the player is
    /// currently inside (walk to an area, then navigate its racks); the bow shooting
    /// position while inside the ranged area. Built purely on core-engine types —
    /// TutorialArea and TrainingIcon live in TaleWorlds.MountAndBlade, so this works
    /// without referencing StoryMode, and contributes nothing in missions without
    /// tutorial areas. Re-scans the scene live on every call (never-cache rule).
    /// </summary>
    public sealed class TrainingFieldNavTargetSource : IMissionNavTargetSource
    {
        private const string ShootingPositionTag = "bow_training_shooting_position";

        private readonly LogService _log;

        public TrainingFieldNavTargetSource(LogService log)
        {
            _log = log;
        }

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission?.Scene == null || player == null)
            {
                return;
            }

            var entities = new List<GameEntity>();
            mission.Scene.GetEntities(ref entities);

            var areas = new List<(TutorialArea Area, GameEntity Entity)>();
            var iconEntities = new Dictionary<TrainingIcon, GameEntity>();
            GameEntity? shootingPosition = null;
            foreach (GameEntity entity in entities)
            {
                TutorialArea? area = entity.GetFirstScriptOfType<TutorialArea>();
                if (area != null)
                {
                    areas.Add((area, entity));
                }

                TrainingIcon? icon = entity.GetFirstScriptOfType<TrainingIcon>();
                if (icon != null && !iconEntities.ContainsKey(icon))
                {
                    iconEntities.Add(icon, entity);
                }

                if (shootingPosition == null && entity.HasTag(ShootingPositionTag))
                {
                    shootingPosition = entity;
                }
            }

            foreach ((TutorialArea area, GameEntity areaEntity) in areas)
            {
                var origin = areaEntity.GetGlobalFrame().origin;
                into.Add(new NavTarget(
                    $"area:{area.TypeOfTraining}",
                    AreaName(area.TypeOfTraining),
                    origin.x, origin.y, origin.z));

                if (!area.IsPositionInsideTutorialArea(player.Position, out _))
                {
                    continue;
                }

                foreach (TrainingIcon icon in area.TrainingIconsReadOnly)
                {
                    if (!iconEntities.TryGetValue(icon, out GameEntity? iconEntity))
                    {
                        continue;
                    }

                    var iconOrigin = iconEntity.GetGlobalFrame().origin;
                    into.Add(new NavTarget(
                        $"icon:{icon.GetTrainingSubTypeTag()}",
                        IconName(icon),
                        iconOrigin.x, iconOrigin.y, iconOrigin.z));
                }

                if (area.TypeOfTraining == TutorialArea.TrainingType.Bow && shootingPosition != null)
                {
                    var shootingOrigin = shootingPosition.GetGlobalFrame().origin;
                    into.Add(new NavTarget(
                        "spot:shooting_position",
                        "Shooting position",
                        shootingOrigin.x, shootingOrigin.y, shootingOrigin.z));
                }
            }
        }

        private string AreaName(TutorialArea.TrainingType type)
        {
            // Same lookup the game's own objective panel uses for these areas.
            string? localized = GameTexts.FindText("str_tutorial_" + type).ToString();
            return string.IsNullOrWhiteSpace(localized) ? $"{type} area" : localized!;
        }

        private string IconName(TrainingIcon icon)
        {
            try
            {
                // TrainingIcon's implementation ignores the entity argument.
                string? name = icon.GetDescriptionText(default).ToString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    return name!;
                }
            }
            catch (System.Exception exception)
            {
                _log.Error("Reading training icon name failed.", exception);
            }

            return "Training station";
        }
    }
}
