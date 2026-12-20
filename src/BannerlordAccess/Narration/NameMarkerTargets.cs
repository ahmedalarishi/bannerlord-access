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
    /// it names, the agent for a person; two kinds stand at a place over nothing and have no
    /// Target. The marker classes live in SandBox, which the mod never references, so the two
    /// names are read by reflection, and the contract test holds them to the game.
    /// </summary>
    internal static class NameMarkerTargets
    {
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
                object? marker = targets[index];
                PropertyInfo? target = marker?.GetType().GetProperty("Target", BindingFlags.Instance | BindingFlags.Public);
                if (target != null && target.GetValue(marker) is T found)
                {
                    into.Add(found);
                }
            }
        }
    }
}
