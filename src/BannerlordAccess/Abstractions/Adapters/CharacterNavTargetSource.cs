using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Living humans in the mission (trainers, the brother, soldiers) as "Characters"
    /// navigation targets, named by the game's own agent names and, since round 79,
    /// carrying what they are doing — "Game Host, playing a board game", "Townsman,
    /// walking", "Tavern Keeper, busy" — so a blind player knows before walking over
    /// whether a talk is likely (the user's ask). Radius-limited; the player's own
    /// agent is excluded. Re-queries live per call.
    /// </summary>
    public sealed class CharacterNavTargetSource : IMissionNavTargetSource
    {
        private const float MaxDistanceMeters = 75f;

        private readonly LogService _log;

        public CharacterNavTargetSource(LogService log)
        {
            _log = log;
        }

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
                if (agent == null || agent == player || !agent.IsActive() || !agent.IsHuman)
                {
                    continue;
                }

                Vec3 position = agent.Position;
                if (!WithinRange(playerPosition, position))
                {
                    continue;
                }

                string name = agent.Name;
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = "Character";
                }

                string? status = AgentStatusReader.DescribeStatus(agent, _log);
                into.Add(new NavTarget(
                    $"agent:{agent.Index}",
                    AgentActivityWords.WithStatus(name, status),
                    position.x, position.y, position.z,
                    NavTargetCategories.Characters));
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
