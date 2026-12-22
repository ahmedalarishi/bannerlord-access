using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Pickable items lying in the world (weapon racks, dropped weapons) as "Items"
    /// navigation targets, named by their actual item with its quality ("Hunting Bow",
    /// "Rusty Falchion"). Radius-limited so battlefields don't flood the list. Re-scans live
    /// per query.
    /// </summary>
    public sealed class ItemNavTargetSource : IMissionNavTargetSource, INavTargetCategories
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.Items;

        private const float MaxDistanceMeters = 50f;

        private readonly LogService _log;

        public ItemNavTargetSource(LogService log)
        {
            _log = log;
        }

        /// <summary>Everything that lies about is under "Items".</summary>
        public IReadOnlyList<string> Categories { get; } = new[] { Category };

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission?.Scene == null || player == null)
            {
                return;
            }

            Vec3 playerPosition = player.Position;
            var entities = new List<GameEntity>();
            mission.Scene.GetEntities(ref entities);
            foreach (GameEntity entity in entities)
            {
                SpawnedItemEntity? item = entity.GetFirstScriptOfType<SpawnedItemEntity>();
                if (item == null)
                {
                    continue;
                }

                string? name = SpawnedItemName.Of(item);
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var origin = entity.GetGlobalFrame().origin;
                if (!WithinRange(playerPosition, origin))
                {
                    continue;
                }

                // The game gives an item's number to another one later, after the item is gone.
                into.Add(new NavTarget(
                    SceneObjectIdentity.IdOf("item", item, origin) + " " + name,
                    name!,
                    origin.x, origin.y, origin.z,
                    Category));
            }
        }

        private static bool WithinRange(Vec3 player, Vec3 target)
        {
            double dx = target.x - player.x;
            double dy = target.y - player.y;
            double dz = target.z - player.z;
            return dx * dx + dy * dy + dz * dz <= MaxDistanceMeters * MaxDistanceMeters;
        }
    }
}
