using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// One key of an action that a player can change (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): a row of the Controls tab. An action has one slot, and one more
    /// for keys that act only in a mode: the fight's letters, in the combat mode, are a slot
    /// apart from its numpad. Keys that do the same in the same way are one slot, as the
    /// smithy's Enter and the numpad's Enter: a key chosen for it takes the place of both.
    /// </summary>
    internal sealed class KeySlot
    {
        internal KeySlot(KeyAction action, KeyMode? onlyIn, IReadOnlyList<KeyChord> defaults)
        {
            Action = action;
            OnlyIn = onlyIn;
            Defaults = defaults;
            Id = onlyIn == null ? action.Id : action.Id + "." + onlyIn;
        }

        internal KeyAction Action { get; }

        /// <summary>What a chosen key is kept under: the action's id, with the mode's after it for keys that act only in that mode, as "Scene.SwingLeft.Combat".</summary>
        internal string Id { get; }

        /// <summary>The mode in which alone its keys act; none for keys that act wherever their action works.</summary>
        internal KeyMode? OnlyIn { get; }

        /// <summary>The chords it starts with.</summary>
        internal IReadOnlyList<KeyChord> Defaults { get; }

        /// <summary>
        /// The heading its row stands under on the Controls tab: its place's, as the manual has
        /// it, or for keys that act only in a mode that mode's (<see cref="KeyModeNames"/>).
        /// </summary>
        internal string Heading => OnlyIn is KeyMode mode ? KeyModeNames.Heading(mode) : Action.Place.Name;

        /// <summary>
        /// A key chosen for the slot, as the slot holds it. It is the mod's alone where its action
        /// works, by the owner's word: the game does not see it there, so it acts once. One chosen
        /// for keys that act only in a mode acts only there, and is the mod's alone there. A slot
        /// whose keys want nothing else held wants that of the chosen one too.
        /// </summary>
        internal KeyChord Holding(KeyChord chosen)
        {
            var plain = new KeyChord(chosen.Key, chosen.Modifiers, Defaults.All(chord => chord.IsExact), isChosen: true);
            return OnlyIn == null ? KeyChord.TakenIn(KeyMode.Always, plain) : KeyChord.OnlyIn(OnlyIn.Value, plain);
        }

        /// <summary>
        /// The slots of these actions in the order of the Controls tab: place by place, and in a
        /// place first the keys that act wherever their action works, then those of each mode.
        /// So a mode's keys stand under one heading of their own, after their place.
        /// </summary>
        internal static IReadOnlyList<KeySlot> InRowOrder(IEnumerable<KeyAction> actions) => actions
            .SelectMany(action => action.Slots)
            .GroupBy(slot => slot.Action.Place)
            .SelectMany(place => place.OrderBy(slot => slot.OnlyIn == null ? -1 : (int)slot.OnlyIn.Value))
            .ToArray();

        /// <summary>The slots of an action's keys, in the order of its keys: one for those that act wherever the action works, and one for each mode in which alone some act.</summary>
        internal static IReadOnlyList<KeySlot> Of(KeyAction action) => action.Defaults
            .GroupBy(chord => chord.RestsOutsideItsMode ? chord.Mode : null)
            .Select(chords => new KeySlot(action, chords.Key, chords.ToArray()))
            .ToArray();
    }
}
