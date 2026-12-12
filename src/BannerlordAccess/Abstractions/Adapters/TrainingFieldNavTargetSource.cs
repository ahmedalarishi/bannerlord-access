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
    public sealed class TrainingFieldNavTargetSource : IMissionNavTargetSource, INavTargetCategories
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.PointsOfInterest;

        private const string ShootingPositionTag = "bow_training_shooting_position";

        // Idle practice targets are parked at 1,000,000 hit points and hidden; starting a
        // training session drops the active ones to their real MaxHitPoint. Anything below
        // this sentinel and not yet destroyed is a live target.
        private const float InactiveHitPointSentinel = 999999f;

        private readonly LogService _log;

        public TrainingFieldNavTargetSource(LogService log)
        {
            _log = log;
        }

        /// <summary>Everything of the training field is under "Points of interest".</summary>
        public IReadOnlyList<string> Categories { get; } = new[] { Category };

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
            var destructibles = new List<(DestructableComponent Component, GameEntity Entity)>();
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

                DestructableComponent? destructible = entity.GetFirstScriptOfType<DestructableComponent>();
                if (destructible != null)
                {
                    destructibles.Add((destructible, entity));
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
                    origin.x, origin.y, origin.z, Category));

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
                        iconOrigin.x, iconOrigin.y, iconOrigin.z, Category));
                }

                if (area.TypeOfTraining == TutorialArea.TrainingType.Bow && shootingPosition != null)
                {
                    var shootingOrigin = shootingPosition.GetGlobalFrame().origin;
                    into.Add(new NavTarget(
                        "spot:shooting_position",
                        "Shooting position",
                        shootingOrigin.x, shootingOrigin.y, shootingOrigin.z, Category));
                }

                CollectLiveTargets(area, destructibles, into);
            }
        }

        /// <summary>
        /// The active training session's practice targets (archery butts, dummies): the
        /// entities this area tagged as sub-training gear that are currently destructible
        /// and not yet broken. Lets the player aim by bearing: turn until "straight ahead".
        /// </summary>
        private static void CollectLiveTargets(
            TutorialArea area,
            List<(DestructableComponent Component, GameEntity Entity)> destructibles,
            List<NavTarget> into)
        {
            List<string> subTrainingTags = area.GetSubTrainingTags();
            foreach ((DestructableComponent component, GameEntity entity) in destructibles)
            {
                if (component.IsDestroyed || component.HitPoint >= InactiveHitPointSentinel)
                {
                    continue;
                }

                if (!HasAnyTag(entity, subTrainingTags))
                {
                    continue;
                }

                var origin = entity.GetGlobalFrame().origin;
                into.Add(new NavTarget(
                    SceneObjectIdentity.IdOf("break", component, origin),
                    "Target",
                    origin.x, origin.y, origin.z, Category));
            }
        }

        private static bool HasAnyTag(GameEntity entity, List<string> tags)
        {
            string[] entityTags = entity.Tags;
            foreach (string tag in entityTags)
            {
                if (tags.Contains(tag))
                {
                    return true;
                }
            }

            return false;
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
                // TrainingIcon's implementation ignores the entity argument; the
                // requester (v1.5.7) is the player, as the game's focus provider passes.
                string? name = icon.GetDescriptionText(default, Agent.Main)?.ToString();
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
