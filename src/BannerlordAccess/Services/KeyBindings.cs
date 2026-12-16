using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The chords each action has now (round 146). So far they are the ones it starts with;
    /// a player's own come with the second stage of docs/INPUT-SYSTEM.md.
    ///
    /// Two actions can wait for the same key with different things held: M, and Ctrl plus M.
    /// Which of them a press is for is worked out here once, so that a frame only looks it up.
    /// </summary>
    internal sealed class KeyBindings
    {
        private readonly Dictionary<KeyAction, IReadOnlyList<BoundChord>> _bound;

        /// <param name="actions">Every action there is: a chord gives way to those of all the others.</param>
        internal KeyBindings(IReadOnlyList<KeyAction> actions)
        {
            _bound = actions.ToDictionary(
                action => action,
                action => (IReadOnlyList<BoundChord>)action.Defaults.Select(chord => new BoundChord(chord, RivalsOf(action, chord, actions))).ToArray());
        }

        /// <summary>The action's chords, in the order in which the action has them.</summary>
        internal IReadOnlyList<BoundChord> Of(KeyAction action) => _bound[action];

        /// <summary>The chords of other actions on the same key that go before this one, where both actions can be live at once.</summary>
        private static IReadOnlyList<KeyChord> RivalsOf(KeyAction action, KeyChord chord, IReadOnlyList<KeyAction> actions) => actions
            .Where(other => other != action && other.Place.Overlaps(action.Place))
            .SelectMany(other => other.Defaults)
            .Where(other => other.Key == chord.Key && other.GoesBefore(chord))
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

        /// <summary>Whether a press of the chord's key is for it, with what is held.</summary>
        internal bool Takes(KeyModifiers held)
        {
            for (int index = 0; index < Rivals.Count; index++)
            {
                if (Rivals[index].IsMetBy(held))
                {
                    return false;
                }
            }

            return Chord.IsMetBy(held);
        }
    }
}
