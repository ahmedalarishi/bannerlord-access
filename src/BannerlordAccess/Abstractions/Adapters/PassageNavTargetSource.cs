using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Doors and passages in settlement scenes ("Door to the tavern", town gates) as
    /// points of interest. Passage is a SandBox script type; it is matched by type name
    /// on the core UsableMachine base so the mod keeps zero SandBox references, and its
    /// name comes through IFocusable.GetDescriptionText (decompile-verified: Passage
    /// forwards its standing point's DescriptionMessage). Re-scans live per query.
    /// </summary>
    public sealed class PassageNavTargetSource : IMissionNavTargetSource
    {
        private const string PassageTypeName = "Passage";

        private readonly LogService _log;

        public PassageNavTargetSource(LogService log)
        {
            _log = log;
        }

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            if (mission?.Scene == null || Agent.Main == null)
            {
                return;
            }

            var entities = new List<GameEntity>();
            mission.Scene.GetEntities(ref entities);
            foreach (GameEntity entity in entities)
            {
                UsableMachine? machine = entity.GetFirstScriptOfType<UsableMachine>();
                if (machine == null || machine.GetType().Name != PassageTypeName)
                {
                    continue;
                }

                string? name;
                try
                {
                    name = machine.GetDescriptionText(default)?.ToString();
                }
                catch (System.Exception exception)
                {
                    _log.Error("Reading passage name failed.", exception);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var origin = entity.GetGlobalFrame().origin;
                into.Add(new NavTarget(
                    $"passage:{origin.x:F0}:{origin.y:F0}:{origin.z:F0}",
                    name!,
                    origin.x, origin.y, origin.z,
                    NavTargetCategories.PointsOfInterest));
            }
        }
    }
}
