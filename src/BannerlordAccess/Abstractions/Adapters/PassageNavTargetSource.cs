using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem.Settlements.Locations;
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

                string? name = DescribePassage(machine, Agent.Main, _log);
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

        /// <summary>
        /// Prefer the destination label the sighted player's door prompt shows
        /// (ToLocation.DoorName, e.g. "To the tavern" — decompile-verified from
        /// PassageUsePoint); the standing point's own description is just the generic
        /// "Door". ToLocation is read by reflection because the passage classes live in
        /// SandBox, while the Location type itself is CampaignSystem and typed directly.
        /// Since v1.5.7 the game passes the asking agent to GetDescriptionText (the focus
        /// information provider hands it the player); the caller supplies the same.
        /// </summary>
        internal static string? DescribePassage(UsableMachine machine, Agent? requester, Services.LogService log)
        {
            try
            {
                object? standingPoint = machine.PilotStandingPoint;
                if (standingPoint != null && standingPoint.GetType().Name == "PassageUsePoint")
                {
                    object? toLocation = ReflectionAccess.ReadProperty<object>(standingPoint, "ToLocation", log);
                    if (toLocation is Location location)
                    {
                        string? doorName = location.DoorName?.ToString();
                        if (!string.IsNullOrWhiteSpace(doorName))
                        {
                            return doorName;
                        }
                    }
                }

                return machine.GetDescriptionText(default, requester)?.ToString();
            }
            catch (System.Exception exception)
            {
                log.Error("Reading passage name failed.", exception);
                return null;
            }
        }
    }
}
