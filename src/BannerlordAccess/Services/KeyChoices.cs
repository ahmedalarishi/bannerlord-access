using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The keys a player chose (round 153, stage two of docs/INPUT-SYSTEM.md): for a slot, a key
    /// in place of those it starts with, or no key at all. A slot that is not here has its own.
    /// It is never changed: each choice makes a new one, which the bindings take as a whole.
    /// </summary>
    internal sealed class KeyChoices
    {
        internal static readonly KeyChoices None = new KeyChoices(new Dictionary<string, KeyChord?>());

        /// <summary>By the slot's id: the chord chosen, or null for no key.</summary>
        private readonly Dictionary<string, KeyChord?> _chosen;

        private KeyChoices(Dictionary<string, KeyChord?> chosen)
        {
            _chosen = chosen;
        }

        /// <summary>How many slots have a choice.</summary>
        internal int Count => _chosen.Count;

        /// <summary>Every choice, by the slot's id: the chord, or null for no key.</summary>
        internal IEnumerable<KeyValuePair<string, KeyChord?>> All => _chosen;

        /// <summary>Whether the slot has a choice, and which: the chord, or null for no key.</summary>
        internal bool TryGet(KeySlot slot, out KeyChord? chosen) => _chosen.TryGetValue(slot.Id, out chosen);

        /// <summary>The same, with this key for the slot.</summary>
        internal KeyChoices With(KeySlot slot, KeyChord chord) => Changed(slot.Id, chord);

        /// <summary>The same, with no key for the slot.</summary>
        internal KeyChoices WithNoKey(KeySlot slot) => Changed(slot.Id, null);

        /// <summary>The same, with the slot's own keys back.</summary>
        internal KeyChoices Without(KeySlot slot)
        {
            var chosen = new Dictionary<string, KeyChord?>(_chosen);
            chosen.Remove(slot.Id);
            return new KeyChoices(chosen);
        }

        private KeyChoices Changed(string slot, KeyChord? chord)
        {
            var chosen = new Dictionary<string, KeyChord?>(_chosen) { [slot] = chord };
            return new KeyChoices(chosen);
        }
    }
}
