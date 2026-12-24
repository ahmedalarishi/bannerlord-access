using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Living humans in the mission (trainers, the brother, soldiers) as navigation
    /// targets, named by the game's own agent names and, since round 79,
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
    /// Round 107 (the user's yes): every person carries a point to face, their chest
    /// (the game's own Agent.GetChestGlobalPosition). The facing key turned to the
    /// ground under a person's feet before. For talking it changes nothing: F acts on
    /// the chosen person wherever the view points, and the game's own crosshair takes
    /// a body more surely at the chest. Against an enemy it is an aiming aid, which is
    /// why it was asked first.
    ///
    /// Round 106: the people who are not enemies are two kinds, as the game has them.
    /// Friendly: on the player's own team or on a team of the player's side (companions
    /// who came along, the player's own and allied troops). Neutral: everyone else, such
    /// as townsfolk and guards, who are on no team. PersonRelationRule holds the rule;
    /// this class reads its facts. Until round 145 any team that was no enemy's made
    /// someone friendly, an arena's practice fighters among them.
    ///
    /// Round 105 (the user's ask): the people the game counts as the player's enemies
    /// go under "Hostile". The test is the engine's own,
    /// Agent.IsEnemyOf: the relation between the two agents' teams, which a mission sets
    /// and changes as it goes (an arena practice makes every fighter the enemy of every
    /// other; a street fight moves people onto the enemy team and back). It is the test
    /// the game's own lock-on, its block assistance and its prompt texts use, and it is
    /// asked afresh on every call. Someone hostile carries what shows at a glance
    /// (mounted, fleeing) and no talk verdict.
    ///
    /// Round 109: what a person is doing is read when their line is spoken, not for
    /// everyone on every query (NavTarget's readStatus). The path beacon looks its target
    /// up a few times a second and the arrival check twice a second, and neither speaks
    /// a status.
    ///
    /// Round 134 (the owner's choice): a person is named by PersonNames, the game's name
    /// unless the mod has a word for their character id. The tutorial's five trainers,
    /// all Training Master in the game, read "Melee trainer", "Rookie trainer" and so on.
    ///
    /// Round 144, for pulses: the same people as bare places, the same identities, sides
    /// and places and nothing else. Pulses read a few people many times a second and
    /// speak of nobody. Read from the game's code, v1.5.7: an agent's name is put
    /// together from its text on every call (Agent.Name, TextObject.ToString), and the
    /// chest and the talk verdict are calls into the engine. A bare place asks for none
    /// of the three. Who is listed, and on which side, is decided in one place for the
    /// whole target and the bare one (IsListed, SideOf).
    ///
    /// Round 145 (the owner's word): an arena's spectators are not listed. ListedPeople
    /// holds the rule and says why; this class reads its three facts.
    ///
    /// Round 156 (the owner's word): whoever the game's name markers name is listed at any
    /// distance, everyone else within 75 meters. ListedPeople holds that rule too; the
    /// people the game names are read once in each call, from the game's own list
    /// (NameMarkerTargets).
    ///
    /// Round 167 (the owner's word): some people have a list of their own in place of the one
    /// for their side, the tutorial's trainers as the first. PersonGroups says who and which.
    /// What they do and whether a talk is likely is read as before, by their side.
    /// </summary>
    public sealed class CharacterNavTargetSource : IMissionNavTargetSource, INavTargetKinds, IMissionNavSpotSource
    {
        /// <summary>The talk verdict is asked only this close; farther away nobody is reached by any rule.</summary>
        private const float VerdictWithinMeters = 6f;

        private readonly Func<object?> _nameMarkers;
        private readonly LogService _log;

        // The numbers asked for in one read by identity. Scratch, kept so that a read
        // many times a second takes no memory.
        private readonly List<int> _askedFor = new List<int>();

        // The people the game names, read once in each call. Scratch, as the numbers are.
        private readonly HashSet<Agent> _named = new HashSet<Agent>();

        /// <param name="nameMarkers">The game's name markers, the silent companion "NameMarker"; null in a scene without them.</param>
        /// <param name="log">Where a failed read is logged.</param>
        public CharacterNavTargetSource(Func<object?> nameMarkers, LogService log)
        {
            _nameMarkers = nameMarkers ?? throw new ArgumentNullException(nameof(nameMarkers));
            _log = log;
        }

        /// <summary>A person is hostile, friendly or neutral, and nothing else, whatever list they stand in.</summary>
        public IReadOnlyList<string> Kinds => PersonRelationRule.Categories;

        public void Collect(List<NavTarget> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission == null || player == null)
            {
                return;
            }

            ReadTheNamed();
            Vec3 playerPosition = player.Position;
            foreach (Agent agent in mission.Agents)
            {
                if (!IsListed(agent, player, playerPosition, out Vec3 position))
                {
                    continue;
                }

                string? characterId = agent.Character?.StringId;
                string name = PersonNames.Of(characterId, agent.Name);
                Agent person = agent; // for the status read, which may come after this loop
                Vec3 chest = agent.GetChestGlobalPosition();
                (float, float, float) facePoint = (chest.x, chest.y, chest.z);
                PersonRelation relation = SideOf(agent, player);
                string kind = PersonRelationRule.Category(relation);
                string list = PersonGroups.ListOf(characterId, relation);
                if (relation == PersonRelation.Hostile)
                {
                    into.Add(new NavTarget(
                        AgentId.Of(agent.Index),
                        name,
                        position.x, position.y, position.z,
                        list,
                        status: AgentActivityWords.DescribeHostile(agent.HasMount, agent.IsRunningAway),
                        facePoint: facePoint,
                        kind: kind));
                    continue;
                }

                bool? inReach = null;
                if (position.DistanceSquared(playerPosition) <= VerdictWithinMeters * VerdictWithinMeters)
                {
                    inReach = TalkRule.InReach(AgentStatusReader.Judge(player, agent, cameraElevation: 0f, out _));
                }

                into.Add(new NavTarget(
                    AgentId.Of(agent.Index),
                    name,
                    position.x, position.y, position.z,
                    list,
                    inReach: inReach,
                    facePoint: facePoint,
                    readStatus: () => ReadStatus(person),
                    kind: kind));
            }
        }

        /// <summary>Everyone <see cref="Collect"/> lists, as bare places.</summary>
        public void CollectSpots(List<NavSpot> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission == null || player == null)
            {
                return;
            }

            ReadTheNamed();
            Vec3 playerPosition = player.Position;
            foreach (Agent agent in mission.Agents)
            {
                if (IsListed(agent, player, playerPosition, out Vec3 position))
                {
                    into.Add(Bare(AgentId.Of(agent.Index), agent, player, position));
                }
            }
        }

        /// <summary>
        /// The people with these identities, as bare places: those <see cref="Collect"/>
        /// would still list. The game is asked by number: no identity is written for
        /// anyone who was not asked for.
        /// </summary>
        public void FindSpots(IReadOnlyList<string> ids, List<NavSpot> into)
        {
            Mission? mission = Mission.Current;
            Agent? player = Agent.Main;
            if (mission == null || player == null || ids == null)
            {
                return;
            }

            // The number in each identity, in the order asked; -1 for one that is nobody's.
            _askedFor.Clear();
            int toFind = 0;
            for (int index = 0; index < ids.Count; index++)
            {
                bool isSomeone = AgentId.TryIndex(ids[index], out int number);
                _askedFor.Add(isSomeone ? number : -1);
                toFind += isSomeone ? 1 : 0;
            }

            if (toFind > 0)
            {
                ReadTheNamed();
            }

            Vec3 playerPosition = player.Position;
            foreach (Agent agent in mission.Agents)
            {
                if (toFind == 0)
                {
                    break;
                }

                // An identity that is nobody's stands in the list as -1: no number of the game's is matched with it.
                int asked = agent == null || agent.Index < 0 ? -1 : _askedFor.IndexOf(agent.Index);
                if (asked < 0)
                {
                    continue;
                }

                toFind--;
                if (IsListed(agent!, player, playerPosition, out Vec3 position))
                {
                    into.Add(Bare(ids[asked], agent!, player, position));
                }
            }
        }

        /// <summary>
        /// The people the game names now, read from its name markers for this call. A list that
        /// cannot be read leaves nobody named: everyone is then listed within 75 meters, as before.
        /// </summary>
        private void ReadTheNamed()
        {
            _named.Clear();
            try
            {
                NameMarkerTargets.Collect(_nameMarkers(), _named, _log);
            }
            catch (Exception exception)
            {
                _named.Clear();
                _log.ErrorOnce("The game's name markers could not be read (CharacterNavTargetSource); the people it names are listed within 75 meters only.", exception);
            }
        }

        /// <summary>
        /// Whether someone is listed: a living person who is not the player and no
        /// spectator, near enough or named by the game (ListedPeople). With where they stand.
        /// </summary>
        private bool IsListed(Agent? agent, Agent player, Vec3 playerPosition, out Vec3 position)
        {
            position = default;
            if (agent == null || agent == player || !agent.IsActive() || !agent.IsHuman)
            {
                return false;
            }

            // Asked of a living agent only: what an agent does is read from the engine's
            // own memory for that agent.
            bool isSpectator = ListedPeople.IsSpectator(
                hasTeam: HasTeam(agent),
                isControlled: agent.Controller != AgentControllerType.None,
                inSpectatorsAction: agent.GetCurrentAction(0) == ActionIndexCache.act_arena_spectator);
            if (!ListedPeople.Lists(isSpectator))
            {
                return false;
            }

            position = agent.Position;
            return ListedPeople.InReach(DistanceSquared(playerPosition, position), _named.Contains(agent));
        }

        /// <summary>
        /// How someone stands to the player now: the engine's enemy test first, then
        /// whether their team is the player's own or of the player's side.
        /// </summary>
        private static PersonRelation SideOf(Agent agent, Agent player)
        {
            bool hasTeam = HasTeam(agent), playerHasTeam = HasTeam(player);
            return PersonRelationRule.Classify(
                agent.IsEnemyOf(player),
                isPlayersTeam: hasTeam && playerHasTeam && agent.Team == player.Team,
                side: hasTeam ? SideOf(agent.Team) : null,
                playersSide: playerHasTeam ? SideOf(player.Team) : null);
        }

        private static bool HasTeam(Agent agent) => agent.Team != null && agent.Team.IsValid;

        /// <summary>The side of the battle a team is of, as a number; none for a team of no side.</summary>
        private static int? SideOf(Team team) => team.Side == BattleSideEnum.None ? (int?)null : (int)team.Side;

        private static NavSpot Bare(string id, Agent agent, Agent player, Vec3 position)
        {
            return new NavSpot(id, PersonRelationRule.Category(SideOf(agent, player)), position.x, position.y, position.z);
        }

        /// <summary>What a person is doing, read now. A failure is logged and leaves them without a status.</summary>
        private string? ReadStatus(Agent agent)
        {
            try
            {
                return agent.IsActive() ? AgentStatusReader.DescribeStatus(agent, _log) : null;
            }
            catch (Exception exception)
            {
                _log.Error("Reading what a person is doing failed; they are read without a status.", exception);
                return null;
            }
        }

        private static double DistanceSquared(Vec3 player, Vec3 target)
        {
            double dx = target.x - player.x;
            double dy = target.y - player.y;
            double dz = target.z - player.z;
            return dx * dx + dy * dy + dz * dz;
        }
    }
}
