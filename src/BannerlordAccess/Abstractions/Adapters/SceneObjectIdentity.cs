using BannerlordAccess.Services;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The mod's own names for the scene objects whose game names say too little
    /// (rounds 77 to 91, user-approved), one answer for navigation, the interactables
    /// ring and the focus line (round 92): a seat by the game's word for it ("Chair",
    /// "Sofa", "Log", "Ground"), the tavern board game's player seat by its purpose
    /// ("Board game seat", the chair under the entity tagged "gambler_player" —
    /// MissionBoardGameLogic.AfterStart), with who sits there ("occupied by Townsman",
    /// "you" for the player's own) or who is on the way ("reserved",
    /// UsableMissionObject.HasAIMovingTo); a door by its destination first ("Center,
    /// door", PassageNavTargetSource). Chair and Passage are SandBox script types,
    /// matched by name on the core UsableMachine base, so the mod keeps zero SandBox
    /// references. Everything else reads by the game's own prompt. Never cached.
    /// </summary>
    internal static class SceneObjectIdentity
    {
        private const string ChairTypeName = "Chair";
        private const string PassageTypeName = "Passage";
        private const string BoardGamePlayerSeatTag = "gambler_player";
        private const int TagSearchDepth = 6;

        /// <summary>By what the lists find a thing again: the game's own number for it (<see cref="SceneObjectId"/>).</summary>
        public static string IdOf(string kind, MissionObject thing, Vec3 place)
        {
            return SceneObjectId.Of(kind, thing.Id.Id, thing.Id.CreatedAtRuntime, place.x, place.y, place.z);
        }

        public static bool IsChair(UsableMachine machine) => machine.GetType().Name == ChairTypeName;

        public static bool IsPassage(UsableMachine machine) => machine.GetType().Name == PassageTypeName;

        /// <summary>
        /// The usable machine a focus belongs to: the machine itself, or the one that owns
        /// a standing point — the provider's own walk up the entity tree
        /// (GetUsableMachineFromPoint, decompile-verified v1.5.7). Null for anything else.
        /// </summary>
        public static UsableMachine? MachineOf(object? focusable)
        {
            if (focusable is UsableMachine machine)
            {
                return machine;
            }

            if (!(focusable is StandingPoint point))
            {
                return null;
            }

            WeakGameEntity entity = point.GameEntity;
            while (entity.IsValid && !entity.HasScriptOfType<UsableMachine>())
            {
                entity = entity.Parent;
            }

            return entity.IsValid ? entity.GetFirstScriptOfType<UsableMachine>() : null;
        }

        /// <summary>
        /// The mod's name for a seat or a door; null for every other machine (the game's
        /// prompt names it). The seat the player sits in is listed without its occupancy
        /// ("Board game seat, Get Up", not "occupied by you").
        /// </summary>
        public static string? Describe(UsableMachine machine, Agent? player, LogService log, bool withOccupancy = true)
        {
            if (IsChair(machine))
            {
                return SceneObjectWords.DescribeChair(
                    machine.GetDescriptionText(machine.GameEntity, player)?.ToString(),
                    HasTagInAncestry(machine.GameEntity, BoardGamePlayerSeatTag),
                    withOccupancy ? Occupant(machine) : null,
                    withOccupancy && IsReserved(machine));
            }

            return IsPassage(machine) ? PassageNavTargetSource.DescribePassage(machine, player, log) : null;
        }

        /// <summary>
        /// Who sits here: null when vacant, "you" for the player's own seat, otherwise the
        /// game's name for the occupant (the standing point's user — the game tracks it
        /// per point). Round 91, the user's ask: among many chairs, which one is mine.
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
                    : user.IsMainAgent ? SceneObjectWords.You()
                    : user.Name ?? string.Empty;
            }

            return null;
        }

        /// <summary>A character is on the way to sit here (the game's own AI reservation on the standing point).</summary>
        private static bool IsReserved(UsableMachine machine)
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
        private static bool HasTagInAncestry(WeakGameEntity entity, string tag)
        {
            WeakGameEntity current = entity;
            for (int depth = 0; current.IsValid && depth < TagSearchDepth; depth++)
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
