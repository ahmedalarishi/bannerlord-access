using System.Collections.Generic;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Riderless horses and other mounts as "Mounts" navigation targets (round 95):
    /// the nearby list offers "Mount" only within the game's reach of 1.75 meters, so a
    /// horse has to be found and walked to first. A mount with a rider is not listed
    /// (the game lets nobody else take it), and neither is the player's own while they
    /// ride it. Named by the game's own name for the animal (the horse item's name).
    /// Radius-limited. Re-queries live per call.
    /// </summary>
    public sealed class MountNavTargetSource : IMissionNavTargetSource
    {
        private const float MaxDistanceMeters = 75f;

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission == null || player == null)
            {
                return;
            }

            Vec3 playerPosition = player.Position;
            foreach (Agent agent in mission.Agents)
            {
                if (agent == null || !agent.IsMount || !agent.IsActive() || agent.RiderAgent != null)
                {
                    continue;
                }

                Vec3 position = agent.Position;
                if (position.DistanceSquared(playerPosition) > MaxDistanceMeters * MaxDistanceMeters)
                {
                    continue;
                }

                into.Add(new NavTarget(
                    $"agent:{agent.Index}",
                    string.IsNullOrWhiteSpace(agent.Name) ? "Mount" : agent.Name,
                    position.x, position.y, position.z,
                    NavTargetCategories.Mounts));
            }
        }
    }
}
