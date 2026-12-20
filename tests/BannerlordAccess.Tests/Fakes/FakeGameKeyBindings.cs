using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's keys as a test sets them: a key bound, or none, a name, and the words for a key of the keyboard. A key the test did not set cannot be read, nor a name or words it did not give.</summary>
    internal sealed class FakeGameKeyBindings : IGameKeyBindings
    {
        /// <summary>The key the game binds to each of its keys; null for none.</summary>
        internal Dictionary<GameKeyId, Key?> Keys { get; } = new Dictionary<GameKeyId, Key?>();

        /// <summary>The name the game's texts give each of its keys.</summary>
        internal Dictionary<GameKeyId, string> Names { get; } = new Dictionary<GameKeyId, string>();

        /// <summary>What the game's texts call each key of the keyboard.</summary>
        internal Dictionary<Key, string> KeyTexts { get; } = new Dictionary<Key, string>();

        /// <summary>How many times the game was asked for a key.</summary>
        internal int Reads { get; private set; }

        /// <summary>How many times the game was asked for a name.</summary>
        internal int NameReads { get; private set; }

        public bool TryRead(GameKeyId gameKey, out Key? bound)
        {
            Reads++;
            return Keys.TryGetValue(gameKey, out bound);
        }

        public bool TryReadName(GameKeyId gameKey, out string name)
        {
            NameReads++;
            bool named = Names.TryGetValue(gameKey, out string? given);
            name = given ?? string.Empty;
            return named;
        }

        public bool TryReadKeyText(Key key, out string text)
        {
            bool named = KeyTexts.TryGetValue(key, out string? given);
            text = given ?? string.Empty;
            return named;
        }
    }
}
