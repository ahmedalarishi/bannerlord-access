using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Doors and passages in settlement scenes ("Tavern, door", "Center, door") as
    /// points of interest. Passage is a SandBox script type; it is matched by type name
    /// on the core UsableMachine base so the mod keeps zero SandBox references, and its
    /// kind comes through IFocusable.GetDescriptionText (decompile-verified: Passage
    /// forwards its standing point's DescriptionMessage). Re-scans live per query.
    /// </summary>
    public sealed class PassageNavTargetSource : IMissionNavTargetSource, INavTargetCategories
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.PointsOfInterest;

        private readonly LogService _log;

        public PassageNavTargetSource(LogService log)
        {
            _log = log;
        }

        /// <summary>Every door and gate is under "Points of interest".</summary>
        public IReadOnlyList<string> Categories { get; } = new[] { Category };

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
                if (machine == null || !SceneObjectIdentity.IsPassage(machine))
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
                    SceneObjectIdentity.IdOf("passage", machine, origin),
                    name!,
                    origin.x, origin.y, origin.z,
                    Category));
            }
        }

        /// <summary>
        /// The sighted door prompt's two lines, destination first: "Center, door". The
        /// destination is ToLocation.DoorName (decompile-verified from PassageUsePoint;
        /// the location templates give every location its own name as its door name, so
        /// "Center", "Tavern"); the other line is the passage's own description, "Door",
        /// or "Exit" for a mission exit. ToLocation is read by reflection because the
        /// passage classes live in SandBox, while the Location type itself is
        /// CampaignSystem and typed directly. Since v1.5.7 the game passes the asking agent
        /// to GetDescriptionText (the focus information provider hands it the player); the
        /// caller supplies the same.
        /// </summary>
        internal static string? DescribePassage(UsableMachine machine, Agent? requester, Services.LogService log)
        {
            try
            {
                // The sighted prompt's two lines: the passage's own description ("Door",
                // or "Exit" for a mission exit) and the destination, which is the
                // location's door name — its plain name ("Center", "Tavern") in the
                // game's location templates (round 89).
                string? doorName = null;
                object? standingPoint = machine.PilotStandingPoint;
                if (standingPoint != null && standingPoint.GetType().Name == "PassageUsePoint")
                {
                    object? toLocation = ReflectionAccess.ReadProperty<object>(standingPoint, "ToLocation", log);
                    if (toLocation is Location location)
                    {
                        doorName = location.DoorName?.ToString();
                    }
                }

                return Services.SceneObjectWords.DescribeDoor(
                    doorName, machine.GetDescriptionText(default, requester)?.ToString());
            }
            catch (System.Exception exception)
            {
                log.Error("Reading passage name failed.", exception);
                return null;
            }
        }
    }
}
