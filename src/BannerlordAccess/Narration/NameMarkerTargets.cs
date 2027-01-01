using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the game's name markers stand over (round 156): the people, doors and workshops
    /// that a sighted player sees named when they hold Alt. Read afresh on every call from the
    /// game's own list, MissionNameMarkerVM.Targets, the screen the mod keeps as the silent
    /// companion "NameMarker". The game keeps that list whether Alt is held or not, and builds
    /// it again when someone comes or goes (MissionGauntletNameMarkerView and
    /// MissionNameMarkerVM.Tick, read from the game's code, v1.5.7). A marker's Target is what
    /// it names, the agent for a person; two kinds have none: the generic one, at a place over
    /// nothing, and that of a hideout's "Call Troops". The generic one and a workshop's keep
    /// their place in a field of their own. The marker classes live in SandBox, which the mod
    /// never references, so the names are read by reflection, and the contract test holds them
    /// to the game.
    /// </summary>
    internal static class NameMarkerTargets
    {
        /// <summary>What a marker stands over, the agent for a person; null for a marker without a Target, which is no failure.</summary>
        internal static object? TargetOf(object? marker)
        {
            return marker?.GetType().GetProperty("Target", BindingFlags.Instance | BindingFlags.Public)?.GetValue(marker);
        }

        /// <summary>
        /// The place that a marker keeps in a field of its own: where the generic one stands, and a
        /// workshop's sign. Null where it keeps none, as a person's and a door's, which are found
        /// by their target.
        /// </summary>
        internal static object? OwnPlaceOf(object marker)
        {
            return ReflectionAccess.TryReadInheritedField(marker, "_position", out object? place)
                || ReflectionAccess.TryReadInheritedField(marker, "_signPosition", out place)
                    ? place
                    : null;
        }

        /// <summary>Adds the target of every marker whose target is a <typeparamref name="T"/>.</summary>
        /// <param name="markers">The game's MissionNameMarkerVM; null where a scene has no layer of name markers, as a battle.</param>
        /// <param name="into">Where the targets go.</param>
        /// <param name="log">Where a list that cannot be read is logged.</param>
        internal static void Collect<T>(object? markers, ICollection<T> into, LogService log)
            where T : class
        {
            if (markers == null || !(ReflectionAccess.ReadProperty<object>(markers, "Targets", log) is IList targets))
            {
                return;
            }

            // By number: an enumerator of the game's list would be made on every read, and
            // pulses read many times a second.
            for (int index = 0; index < targets.Count; index++)
            {
                if (TargetOf(targets[index]) is T found)
                {
                    into.Add(found);
                }
            }
        }
    }
}
