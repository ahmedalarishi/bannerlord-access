using System;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Reads the key the game binds to a key of its own, and the name its options screen gives
    /// that key, afresh on every call (round 153). The game's options change a key in place, a
    /// load can put a new one in its place, and the game's language can change, so nothing is
    /// kept. A category lists its keys by their numbers (GameKeyContext.RegisteredGameKeys, read
    /// from the game's code, v1.5.7), and is found among all of them: the game's own lookup by
    /// name throws for one it does not have. A key that is not there is logged once, and its
    /// action keeps the key it starts with.
    /// </summary>
    internal sealed class GameKeyBindings : IGameKeyBindings
    {
        /// <summary>
        /// The game's text that names its keys on its options screen. Its variation is the key's
        /// group and the name of its number among the game's key definitions, joined by "_", as
        /// CombatHotKeyCategory_Action, "Interact" (GameKeyOptionVM.RefreshValues, read from the
        /// game's code, v1.5.7). The module's texts hold it from the start, the main menu included.
        /// </summary>
        private const string KeyNameText = "str_key_name";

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
                GameKey? key = Find(gameKey);
                if (key == null)
                {
                    return false;
                }

                // A key with no keyboard key, or one set to none, is bound to nothing. A mouse
                // button is a key the keyboard seam can ask about as well.
                InputKey input = key.KeyboardKey?.InputKey ?? InputKey.Invalid;
                bound = input == InputKey.Invalid ? (Key?)null : GameInputSource.Of(input);
                return true;
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The game's key {gameKey} could not be read (GameKeyBindings.TryRead); the mod's answer to it stays on the key it starts with.", exception);
                return false;
            }
        }

        public bool TryReadName(GameKeyId gameKey, out string name)
        {
            name = string.Empty;
            try
            {
                GameKey? key = Find(gameKey);
                GameTextManager? texts = TaleWorlds.MountAndBlade.Module.CurrentModule?.GlobalTextManager;
                if (key == null || texts == null
                    || !texts.TryGetText(KeyNameText, key.GroupId + "_" + ((GameKeyDefinition)key.Id).ToString(), out TextObject text)
                    || text == null)
                {
                    return false;
                }

                name = text.ToString();
                return !string.IsNullOrWhiteSpace(name);
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The game's name for its key {gameKey} could not be read (GameKeyBindings.TryReadName); the mod names it as the game's code does.", exception);
                return false;
            }
        }

        /// <summary>The game's key as its category lists it now; null, logged once, where the game has no such key or no such category.</summary>
        private GameKey? Find(GameKeyId gameKey)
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
                    return null;
                }

                return key;
            }

            _log.WarnOnce($"The game has no key category {gameKey.Category}: the mod's answers to its keys stay on the keys they start with.");
            return null;
        }
    }
}
