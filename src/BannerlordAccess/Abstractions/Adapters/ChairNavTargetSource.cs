using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Sittable objects in the scene — chairs, benches, sofas, logs — as the "Objects"
    /// navigation category (round 77, the user's ask: the tavern board game asks the
    /// player to sit, and the seat was unreachable). Chair is a SandBox script type,
    /// matched by type name on the core UsableMachine base so the mod keeps zero SandBox
    /// references; its name is the game's own description ("Chair", "Sofa", "Log",
    /// "Ground" by ChairType — decompile-verified). The board game's player seat is the
    /// chair under the entity tagged "gambler_player" (MissionBoardGameLogic.AfterStart);
    /// the host's seat under "gambler_npc" has its standing points disabled for players
    /// and is skipped like any other seat a player cannot use. Occupied seats name who
    /// sits there, "you" included (a standing point's user), and a seat a character is walking to says
    /// "reserved" (UsableMissionObject.HasAIMovingTo — the game refuses the seat to the
    /// player once they arrive; round 78, the user's ask). Re-scans live per query.
    /// </summary>
    public sealed class ChairNavTargetSource : IMissionNavTargetSource
    {
        private const string ChairTypeName = "Chair";
        private const string BoardGamePlayerSeatTag = "gambler_player";
        private const float RangeMeters = 60f;
        private const int TagSearchDepth = 6;

        private readonly LogService _log;

        public ChairNavTargetSource(LogService log)
        {
            _log = log;
        }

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
            foreach (GameEntity entity in entities)
            {
                UsableMachine? machine = entity.GetFirstScriptOfType<UsableMachine>();
                if (machine == null || machine.GetType().Name != ChairTypeName)
                {
                    continue;
                }

                try
                {
                    if (!IsUsableByPlayer(machine))
                    {
                        continue;
                    }

                    var origin = entity.GetGlobalFrame().origin;
                    if (origin.Distance(player.Position) > RangeMeters)
                    {
                        continue;
                    }

                    string name = SceneObjectWords.DescribeChair(
                        machine.GetDescriptionText(default, player)?.ToString(),
                        HasTagInAncestry(entity, BoardGamePlayerSeatTag),
                        Occupant(machine),
                        IsReserved(machine));
                    into.Add(new NavTarget(
                        $"chair:{origin.x:F0}:{origin.y:F0}:{origin.z:F0}",
                        name,
                        origin.x, origin.y, origin.z,
                        NavTargetCategories.Objects));
                }
                catch (System.Exception exception)
                {
                    _log.Error("Reading a chair failed.", exception);
                }
            }
        }

        private static bool IsUsableByPlayer(UsableMachine machine)
        {
            foreach (StandingPoint point in machine.StandingPoints)
            {
                if (!point.IsDisabledForPlayers && !point.IsDeactivated)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Who sits here: null when vacant, "you" for the player's own seat, otherwise the
        /// game's name for the occupant (the standing point's user — the game tracks it
        /// per point). Round 91, the user's ask: round 90 had left the player's own seat
        /// out of "occupied"; among many chairs the player wants to know which is theirs.
        /// </summary>
        private static string? Occupant(UsableMachine machine)
        {
            foreach (StandingPoint point in machine.StandingPoints)
            {
                if (!point.HasUser)
                {
                    continue;
                }

                Agent? user = point.UserAgent;
                return user == null ? string.Empty
                    : user.IsMainAgent ? SceneObjectWords.You
                    : user.Name ?? string.Empty;
            }

            return null;
        }

        /// <summary>A character is on the way to sit here (the game's own AI reservation on the standing point).</summary>
        internal static bool IsReserved(UsableMachine machine)
        {
            foreach (StandingPoint point in machine.StandingPoints)
            {
                if (point.HasAIMovingTo)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The chair script may sit on a child of the tagged entity; walk up a few levels.</summary>
        internal static bool HasTagInAncestry(GameEntity entity, string tag)
        {
            GameEntity? current = entity;
            for (int depth = 0; current != null && depth < TagSearchDepth; depth++)
            {
                if (current.HasTag(tag))
                {
                    return true;
                }

                current = current.Parent;
            }

            return false;
        }
    }
}
