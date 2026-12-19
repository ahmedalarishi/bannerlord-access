using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's keys as a test sets them: a key bound, or none. A key the test did not set cannot be read.</summary>
    internal sealed class FakeGameKeyBindings : IGameKeyBindings
    {
        /// <summary>The key the game binds to each of its keys; null for none.</summary>
        internal Dictionary<GameKeyId, Key?> Keys { get; } = new Dictionary<GameKeyId, Key?>();

        /// <summary>How many times the game was asked.</summary>
        internal int Reads { get; private set; }

        public bool TryRead(GameKeyId gameKey, out Key? bound)
        {
            Reads++;
            return Keys.TryGetValue(gameKey, out bound);
        }
    }
}
