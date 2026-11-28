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
    ///
    /// Round 98, from the field ("Reached Horse Trader." at two meters, then "too far
    /// to talk to, 2.3 meters"): the game talks within two meters, the same two meters
    /// the mod called arrival, and a person who keeps walking is past them a moment
    /// later. A person close by now carries the game's own talk verdict as "in reach"
    /// (TalkRule.InReach), so "Reached" is said where F would talk.
    ///
    /// Round 105 (the user's ask): the people the game counts as the player's enemies
    /// go under "Hostile" and not under "Characters". The test is the engine's own,
    /// Agent.IsEnemyOf: the relation between the two agents' teams, which a mission sets
    /// and changes as it goes (an arena practice makes every fighter the enemy of every
    /// other; a street fight moves people onto the enemy team and back). It is the test
    /// the game's own lock-on, its block assistance and its prompt texts use, and it is
    /// asked afresh on every call. Someone hostile carries what shows at a glance
    /// (mounted, fleeing) and no talk verdict.
    /// </summary>
    public sealed class CharacterNavTargetSource : IMissionNavTargetSource
    {
        private const float MaxDistanceMeters = 75f;

        /// <summary>The talk verdict is asked only this close; farther away nobody is reached by any rule.</summary>
        private const float VerdictWithinMeters = 6f;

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

                if (agent.IsEnemyOf(player))
                {
                    into.Add(new NavTarget(
                        $"agent:{agent.Index}",
                        name,
                        position.x, position.y, position.z,
                        NavTargetCategories.Hostile,
                        status: AgentActivityWords.DescribeHostile(agent.HasMount, agent.IsRunningAway)));
                    continue;
                }

                bool? inReach = null;
                if (position.DistanceSquared(playerPosition) <= VerdictWithinMeters * VerdictWithinMeters)
                {
                    inReach = TalkRule.InReach(AgentStatusReader.Judge(player, agent, cameraElevation: 0f, out _));
                }

                into.Add(new NavTarget(
                    $"agent:{agent.Index}",
                    name,
                    position.x, position.y, position.z,
                    NavTargetCategories.Characters,
                    status: AgentStatusReader.DescribeStatus(agent, _log),
                    inReach: inReach));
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
