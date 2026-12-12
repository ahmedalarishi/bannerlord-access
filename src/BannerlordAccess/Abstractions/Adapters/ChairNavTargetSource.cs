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
    /// and is skipped like any other seat a player cannot use. Seats read by the shared
    /// SceneObjectIdentity: occupied ones name who sits there, "you" included, and a seat
    /// a character is walking to says "reserved" (the game refuses it to the player once
    /// they arrive; round 78, the user's ask). Re-scans live per query.
    /// </summary>
    public sealed class ChairNavTargetSource : IMissionNavTargetSource, INavTargetCategories
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.Objects;

        private const float RangeMeters = 60f;

        private readonly LogService _log;

        public ChairNavTargetSource(LogService log)
        {
            _log = log;
        }

        /// <summary>Every seat is under "Objects".</summary>
        public IReadOnlyList<string> Categories { get; } = new[] { Category };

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
                if (machine == null || !SceneObjectIdentity.IsChair(machine))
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

                    string name = SceneObjectIdentity.Describe(machine, player, _log) ?? SceneObjectWords.DefaultSeat;
                    into.Add(new NavTarget(
                        SceneObjectIdentity.IdOf("chair", machine, origin),
                        name,
                        origin.x, origin.y, origin.z,
                        Category));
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
    }
}
