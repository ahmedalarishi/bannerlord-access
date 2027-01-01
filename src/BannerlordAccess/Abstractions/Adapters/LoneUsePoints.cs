using System;
using System.Collections.Generic;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The things in a scene that F could use at this moment and that belong to no machine
    /// (round 179). In the base game that is a hideout's campfire, where F calls the troops
    /// once the sentries around it are gone (StealthAreaUsePoint, read from the game's code,
    /// v1.5.7). Seats, doors and engines are machines with standing points, and what lies about
    /// are items; those have readers of their own. Read from the scene's own objects and not
    /// from the game's name markers: the game builds its markers again only when somebody
    /// comes, goes or stops talking, so "Call Troops" can be missing there, where somebody was
    /// still alarmed at that moment. Read again on every call.
    /// </summary>
    internal static class LoneUsePoints
    {
        /// <summary>
        /// Every one of them, however far away, named by the game's own prompt for it. Each has one
        /// id for both lists of a scene, so that F acts on the one that was chosen with the brackets.
        /// </summary>
        public static List<NearbyInteractable> Gather(Agent player, Mission mission, LogService log)
        {
            var found = new List<NearbyInteractable>();
            foreach (MissionObject thing in mission.ActiveMissionObjects)
            {
                if (!(thing is UsableMissionObject point) || point is StandingPoint || point is SpawnedItemEntity)
                {
                    continue;
                }

                try
                {
                    if (!point.IsFocusable || !player.ObjectHasVacantPosition(point) || !player.CanUseObject(point))
                    {
                        continue;
                    }

                    FocusPromptReader.TryRead(player, point, isInteractable: true, log, out string? identity, out string? action);
                    string? interactKey = FocusPromptReader.InteractKeyIcon(log);
                    string name = FocusPromptComposer.NameOf(identity, action, interactKey)
                        ?? CamelCase.Split(point.GetType().Name);
                    Vec3 place = point.GameEntity.GlobalPosition;
                    found.Add(new NearbyInteractable(
                        SceneObjectIdentity.IdOf("object", point, place),
                        name,
                        place.Distance(player.Position),
                        point,
                        action: FocusPromptComposer.Action(action, interactKey, name),
                        x: place.x,
                        y: place.y,
                        z: place.z));
                }
                catch (Exception exception)
                {
                    log.ErrorOnce($"Reading a thing to use of the kind {point.GetType().Name} failed.", exception);
                }
            }

            return found;
        }
    }
}
