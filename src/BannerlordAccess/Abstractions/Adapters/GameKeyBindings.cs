using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ModuleManager;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.GauntletUI;
using TaleWorlds.MountAndBlade.Options;
using TaleWorlds.ScreenSystem;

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
    ///
    /// It is also the game's own Keybindings tab for the mod's Controls tab (round 156): it
    /// lists the keys as that tab lists them, and changes one as that tab does on Done, all read
    /// from the game's code, v1.5.7 (GameKeyOptionCategoryVM, GameKeyGroupVM, GameKeyOptionVM).
    /// </summary>
    internal sealed class GameKeyBindings : IGameKeyBindings, IGameKeyOptions
    {
        /// <summary>
        /// The game's text that names its keys on its options screen. Its variation is the key's
        /// group and the name of its number among the game's key definitions, joined by "_", as
        /// CombatHotKeyCategory_Action, "Interact" (GameKeyOptionVM.RefreshValues, read from the
        /// game's code, v1.5.7). The module's texts hold it from the start, the main menu included.
        /// </summary>
        private const string KeyNameText = "str_key_name";

        /// <summary>The texts the game's tab says a group with (GameKeyGroupVM), a key's explanation with (GameKeyOptionVM), and a key of the keyboard with (GetHotKeyGameTextFromKeyID).</summary>
        private const string GroupNameText = "str_key_category_name";

        private const string DescriptionText = "str_key_description";

        private const string KeyText = "str_game_key_text";

        /// <summary>The naval module: the game's tab hides one key while it is not active (OptionsVM, OptionsProvider.GetHiddenGameKeys).</summary>
        private const string NavalModule = "NavalDLC";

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

        /// <summary>
        /// The keys as the game's own tab lists them for the keyboard: the groups of single
        /// player in their order, each with the keys of every category of the default kind that
        /// name it as their main one, but the hidden, each once, as the game compares them; a key
        /// with no keyboard key to start with is the controller's alone, and left out.
        /// </summary>
        public IReadOnlyList<GameKeyOption> Keys()
        {
            try
            {
                string[] groups = OptionsProvider.GetGameKeyCategoriesList(false).Distinct().ToArray();
                var hidden = new HashSet<int>(OptionsProvider.GetHiddenGameKeys(ModuleHelper.IsModuleActive(NavalModule)));
                var listed = groups.ToDictionary(group => group, group => new List<(GameKey Key, string Category)>());
                foreach (GameKeyContext category in HotKeyManager.GetAllCategories())
                {
                    if (category == null || category.Type != GameKeyContext.GameKeyContextType.Default)
                    {
                        continue;
                    }

                    foreach (GameKey key in category.RegisteredGameKeys)
                    {
                        if (key != null && !hidden.Contains(key.Id)
                            && listed.TryGetValue(key.MainCategoryId ?? string.Empty, out List<(GameKey Key, string Category)> group)
                            && !group.Any(seen => seen.Key.Equals(key)))
                        {
                            group.Add((key, category.GameKeyCategoryId));
                        }
                    }
                }

                var options = new List<GameKeyOption>();
                foreach (string group in groups)
                {
                    foreach ((GameKey key, string category) in listed[group])
                    {
                        InputKey start = key.DefaultKeyboardKey?.InputKey ?? InputKey.Invalid;
                        if (start != InputKey.Invalid)
                        {
                            Key atStart = GameInputSource.Of(start);
                            options.Add(new GameKeyOption(new GameKeyId(category, key.Id, key.StringId, atStart), group, atStart));
                        }
                    }
                }

                return options;
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The game's own list of its keys could not be read (GameKeyBindings.Keys); the Controls tab shows the mod's keys alone.", exception);
                return Array.Empty<GameKeyOption>();
            }
        }

        public bool TryReadGroupName(string group, out string name) => TryReadText(GroupNameText, group, "a group's name", out name);

        public bool TryReadDescription(GameKeyId gameKey, out string description)
        {
            description = string.Empty;
            try
            {
                GameKey? key = Find(gameKey);
                return key != null && TryReadText(DescriptionText, key.GroupId + "_" + ((GameKeyDefinition)key.Id).ToString(), "a key's explanation", out description);
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The game's explanation of its key {gameKey} could not be read (GameKeyBindings.TryReadDescription).", exception);
                return false;
            }
        }

        /// <summary>As the game's tab says a key: the key's name by the keyboard's layout, which the game's text names (TaleWorlds.InputSystem.Key.ToString).</summary>
        public bool TryReadKeyText(Key key, out string text)
        {
            text = string.Empty;
            try
            {
                string id = new TaleWorlds.InputSystem.Key((InputKey)(int)key).ToString().ToLowerInvariant();
                return TryReadText(KeyText, id, "a key's text", out text);
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The game's text for the key {key} could not be read (GameKeyBindings.TryReadKeyText).", exception);
                return false;
            }
        }

        /// <summary>The game's options screen is the screen on top while it is open (GauntletOptionsScreen, pushed by the game).</summary>
        public bool IsTheGamesScreenOpen => ScreenManager.TopScreen is GauntletOptionsScreen;

        /// <summary>
        /// As the game's tab does on Done (GameKeyOptionVM.OnDone): the key's own keyboard key
        /// changes in place, and the game is told to write its key file, which it does in its
        /// next frame (HotKeyManager.MarkForSave). A controller's key is not touched.
        /// </summary>
        public bool TryChange(GameKeyId gameKey, Key? key)
        {
            try
            {
                TaleWorlds.InputSystem.Key? keyboard = Find(gameKey)?.KeyboardKey;
                if (keyboard == null)
                {
                    _log.Warn($"The game's key {gameKey} has no keyboard key to change (GameKeyBindings.TryChange).");
                    return false;
                }

                keyboard.ChangeKey(key is Key chosen ? (InputKey)(int)chosen : InputKey.Invalid);
                HotKeyManager.MarkForSave();
                return true;
            }
            catch (Exception exception)
            {
                _log.Error($"The game's key {gameKey} could not be changed (GameKeyBindings.TryChange).", exception);
                return false;
            }
        }

        /// <summary>One of the game's texts, by its id and variation; false where the game's texts have none.</summary>
        private bool TryReadText(string id, string variation, string what, out string text)
        {
            text = string.Empty;
            try
            {
                GameTextManager? texts = TaleWorlds.MountAndBlade.Module.CurrentModule?.GlobalTextManager;
                if (texts == null || !texts.TryGetText(id, variation, out TextObject found) || found == null)
                {
                    return false;
                }

                text = found.ToString();
                return !string.IsNullOrWhiteSpace(text);
            }
            catch (Exception exception)
            {
                _log.ErrorOnce($"The game's text for {what} could not be read ({id}.{variation}, GameKeyBindings).", exception);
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
