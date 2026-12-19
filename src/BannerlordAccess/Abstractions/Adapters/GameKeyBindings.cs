using System;
using BannerlordAccess.Services;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Reads the key the game binds to a key of its own, afresh on every call (round 153). The
    /// game's options change a key in place, and a load can put a new one in its place, so
    /// nothing is kept. A category lists its keys by their numbers (GameKeyContext.RegisteredGameKeys,
    /// read from the game's code, v1.5.7), and is found among all of them: the game's own lookup
    /// by name throws for one it does not have. A key that is not there is logged once, and its
    /// action keeps the key it starts with.
    /// </summary>
    internal sealed class GameKeyBindings : IGameKeyBindings
    {
        private readonly LogService _log;

        internal GameKeyBindings(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public bool TryRead(GameKeyId gameKey, out Key? bound)
        {
            bound = null;
            try
            {
                foreach (GameKeyContext category in HotKeyManager.GetAllCategories())
                {
                    if (category == null || !string.Equals(category.GameKeyCategoryId, gameKey.Category, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    MBReadOnlyList<GameKey> keys = category.RegisteredGameKeys;
                    GameKey? key = gameKey.Number >= 0 && gameKey.Number < keys.Count ? keys[gameKey.Number] : null;
                    if (key == null || key.Id != gameKey.Number)
                    {
                        _log.WarnOnce($"The game has no key {gameKey}: the mod's answer to it stays on the key it starts with.");
                        return false;
                    }

                    // A key with no keyboard key, or one set to none, is bound to nothing. A mouse
                    // button is a key the keyboard seam can ask about as well.
                    InputKey input = key.KeyboardKey?.InputKey ?? InputKey.Invalid;
                    bound = input == InputKey.Invalid ? (Key?)null : GameInputSource.Of(input);
                    return true;
                }

                _log.WarnOnce($"The game has no key category {gameKey.Category}: the mod's answers to its keys stay on the keys they start with.");
                return false;
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The game's key {gameKey} could not be read (GameKeyBindings.TryRead); the mod's answer to it stays on the key it starts with.", exception);
                return false;
            }
        }
    }
}
