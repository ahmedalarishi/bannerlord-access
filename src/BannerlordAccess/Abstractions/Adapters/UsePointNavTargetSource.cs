using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The things to use that belong to no machine as points of interest, however far away
    /// (round 179): "Call Troops" in a hideout, which the game writes over its campfire while
    /// Alt is held, and for which it lights the ground there. One is listed for as long as F
    /// could use it. Within reach the nearby list has it too, and F acts on it there.
    /// </summary>
    public sealed class UsePointNavTargetSource : IMissionNavTargetSource, INavTargetKinds
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.PointsOfInterest;

        private readonly LogService _log;

        public UsePointNavTargetSource(LogService log)
        {
            _log = log;
        }

        /// <summary>Every thing to use is under "Points of interest".</summary>
        public IReadOnlyList<string> Kinds { get; } = new[] { Category };

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission == null || player == null)
            {
                return;
            }

            foreach (NearbyInteractable thing in LoneUsePoints.Gather(player, mission, _log))
            {
                into.Add(new NavTarget(thing.Id, thing.Name, thing.X!.Value, thing.Y!.Value, thing.Z!.Value, Category));
            }
        }
    }
}
