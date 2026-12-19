using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The chords each action has now (round 146): those it starts with, and since round 153
    /// those a player chose in their place (<see cref="KeyChoices"/>). A choice is taken as a
    /// whole, and the bindings are made anew in place: a reader asks them at every question,
    /// so it asks the keys of now.
    ///
    /// Two actions can wait for the same key with different things held: M, and Ctrl plus M.
    /// Which of them a press is for is worked out here once for each choice, so that a frame
    /// only looks it up.
    /// </summary>
    internal sealed class KeyBindings
    {
        private readonly IReadOnlyList<KeyAction> _actions;
        private Dictionary<KeyAction, IReadOnlyList<BoundChord>> _bound;

        /// <param name="actions">Every action there is: a chord gives way to those of all the others.</param>
        internal KeyBindings(IReadOnlyList<KeyAction> actions)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _bound = Bind(actions, KeyChoices.None);
        }

        /// <summary>Told after a choice is taken, for the claims (<see cref="KeyClaims.Reset"/>).</summary>
        internal event Action? Changed;

        /// <summary>Every action there is, in the catalog's order.</summary>
        internal IReadOnlyList<KeyAction> Actions => _actions;

        /// <summary>The keys a player chose, as the bindings have them now.</summary>
        internal KeyChoices Choices { get; private set; } = KeyChoices.None;

        /// <summary>Every chord that names a mode: the ones that the mod can have for itself.</summary>
        internal IEnumerable<KeyChord> OfAMode => _bound.Values.SelectMany(chords => chords).Select(bound => bound.Chord).Where(chord => chord.Mode != null);

        /// <summary>The action's chords, in the order in which the action has them.</summary>
        internal IReadOnlyList<BoundChord> Of(KeyAction action) => _bound[action];

        /// <summary>The slot's chords now: those it starts with, the one chosen for it, or none.</summary>
        internal IReadOnlyList<KeyChord> Of(KeySlot slot) => ChordsOf(slot, Choices);

        /// <summary>Takes the keys a player chose, in place of those before.</summary>
        internal void Choose(KeyChoices choices)
        {
            _bound = Bind(_actions, choices ?? throw new ArgumentNullException(nameof(choices)));
            Choices = choices;
            Changed?.Invoke();
        }

        private static Dictionary<KeyAction, IReadOnlyList<BoundChord>> Bind(IReadOnlyList<KeyAction> actions, KeyChoices choices)
        {
            Dictionary<KeyAction, IReadOnlyList<KeyChord>> now = actions.ToDictionary(action => action, action => ChordsOf(action, choices));
            return actions.ToDictionary(
                action => action,
                action => (IReadOnlyList<BoundChord>)now[action].Select(chord => new BoundChord(chord, RivalsOf(action, chord, actions, now))).ToArray());
        }

        /// <summary>The action's chords now, slot by slot in the order of its keys.</summary>
        private static IReadOnlyList<KeyChord> ChordsOf(KeyAction action, KeyChoices choices) =>
            choices.Count == 0 || action.Slots.Count == 0 ? action.Defaults : action.Slots.SelectMany(slot => ChordsOf(slot, choices)).ToArray();

        private static IReadOnlyList<KeyChord> ChordsOf(KeySlot slot, KeyChoices choices)
        {
            if (!choices.TryGet(slot, out KeyChord? chosen))
            {
                return slot.Defaults;
            }

            return chosen == null ? Array.Empty<KeyChord>() : new[] { slot.Holding(chosen.Value) };
        }

        /// <summary>
        /// The chords of other actions on the same key that go before this one, where both
        /// actions can be live at once. A key a player chose goes before a key of the game's
        /// that the same press meets: the mod has that press for itself, so the game does not
        /// act, and the mod does not say what the game did.
        /// </summary>
        private static IReadOnlyList<KeyChord> RivalsOf(
            KeyAction action, KeyChord chord, IReadOnlyList<KeyAction> actions, Dictionary<KeyAction, IReadOnlyList<KeyChord>> now) => actions
            .Where(other => other != action && other.Place.Overlaps(action.Place))
            .SelectMany(other => now[other].Where(rival => rival.Key == chord.Key
                && (rival.GoesBefore(chord) || (action.Owner == KeyOwner.Game && other.Owner == KeyOwner.Mod && rival.IsChosen && rival.IsMetBy(chord.Modifiers)))))
            .ToArray();
    }

    /// <summary>A chord that an action has, with those of other actions that it gives way to.</summary>
    internal sealed class BoundChord
    {
        internal BoundChord(KeyChord chord, IReadOnlyList<KeyChord> rivals)
        {
            Chord = chord;
            Rivals = rivals;
        }

        internal KeyChord Chord { get; }

        internal IReadOnlyList<KeyChord> Rivals { get; }

        /// <summary>Whether a press of the chord's key is for it, with what is held. A chord of another action that rests now keeps no press from it.</summary>
        internal bool Takes(KeyModifiers held, KeyModes modes)
        {
            for (int index = 0; index < Rivals.Count; index++)
            {
                if (Rivals[index].IsMetBy(held) && modes.IsLive(Rivals[index]))
                {
                    return false;
                }
            }

            return Chord.IsMetBy(held);
        }
    }
}
