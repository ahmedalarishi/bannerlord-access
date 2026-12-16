using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// One thing a player can do with a key (round 146), an entry of the catalog that
    /// <see cref="KeyActions"/> holds. A key table asks whether an action was pressed and
    /// names no key: which keys those are stands in the entry alone.
    /// </summary>
    internal sealed class KeyAction
    {
        /// <param name="id">What it is called inside its place. It stays as it is when the name changes: a key that a player changes will be kept under it.</param>
        internal KeyAction(KeyPlace place, string id, string name, string explanation, KeyOwner owner, KeyReads reads, IReadOnlyList<KeyChord> defaults)
        {
            Place = place;
            Id = place.Id + "." + id;
            Name = name;
            Explanation = explanation;
            Owner = owner;
            Reads = reads;
            Defaults = defaults;
        }

        internal KeyPlace Place { get; }

        /// <summary>The place's id and its own: "Scene.NextTarget".</summary>
        internal string Id { get; }

        internal string Name { get; }

        /// <summary>What it does, in a sentence or two.</summary>
        internal string Explanation { get; }

        internal KeyOwner Owner { get; }

        /// <summary>How the mod reads its keys. The reader refuses any other question about it.</summary>
        internal KeyReads Reads { get; }

        /// <summary>The chords it starts with. Each does the same, unless the entry says that they count, as the answer keys 1 to 9 do.</summary>
        internal IReadOnlyList<KeyChord> Defaults { get; }
    }

    /// <summary>Whose an action is.</summary>
    internal enum KeyOwner
    {
        /// <summary>The mod's own.</summary>
        Mod,

        /// <summary>The game's: the game acts on the key, and the mod says what came of it.</summary>
        Game,
    }

    /// <summary>The ways a key is read.</summary>
    [Flags]
    internal enum KeyReads
    {
        None = 0,
        WentDown = 1,
        CameUp = 2,
        Held = 4,
    }
}
