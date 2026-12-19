using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Makes the actions of one place, and keeps each in the order in which it was made
    /// (round 146). So an entry of the catalog is written once, and none can be left out of
    /// its place's list.
    /// </summary>
    internal sealed class KeyActionList
    {
        private readonly KeyPlace _place;
        private readonly List<KeyAction> _all = new List<KeyAction>();

        internal KeyActionList(KeyPlace place)
        {
            _place = place;
        }

        internal IReadOnlyList<KeyAction> All => _all;

        /// <summary>An action of the mod's that answers when its key goes down, as most do.</summary>
        internal KeyAction Mod(string id, string name, string explanation, params KeyChord[] keys)
            => Add(id, name, explanation, KeyOwner.Mod, KeyReads.WentDown, keys);

        /// <summary>An action of the mod's whose keys are read in the given ways.</summary>
        internal KeyAction Mod(string id, string name, string explanation, KeyReads reads, params KeyChord[] keys)
            => Add(id, name, explanation, KeyOwner.Mod, reads, keys);

        /// <summary>An action of the mod's whose keys a player cannot change, in a place where others can (round 153): the arrows of a scene, and the way to the options.</summary>
        internal KeyAction Fixed(string id, string name, string explanation, KeyReads reads, params KeyChord[] keys)
            => Add(id, name, explanation, KeyOwner.Mod, reads, keys, keysAreFixed: true);

        /// <summary>A key of the game's that the mod reads to say what came of it.</summary>
        internal KeyAction Game(string id, string name, string explanation, KeyReads reads, params KeyChord[] keys)
            => Add(id, name, explanation, KeyOwner.Game, reads, keys);

        private KeyAction Add(string id, string name, string explanation, KeyOwner owner, KeyReads reads, KeyChord[] keys, bool keysAreFixed = false)
        {
            var action = new KeyAction(_place, id, name, explanation, owner, reads, keys, keysAreFixed);
            _all.Add(action);
            return action;
        }
    }
}
