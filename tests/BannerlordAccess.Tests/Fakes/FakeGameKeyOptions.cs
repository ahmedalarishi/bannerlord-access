using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's own Keybindings tab as a test sets it: its keys group by group, the words it
    /// shows, and whether the game's options screen is open. A change lands in the keys the game
    /// binds, so a row reads it at once, as in the game.
    /// </summary>
    internal sealed class FakeGameKeyOptions : IGameKeyOptions
    {
        private readonly FakeGameKeyBindings _bindings;

        internal FakeGameKeyOptions(FakeGameKeyBindings bindings)
        {
            _bindings = bindings;
        }

        /// <summary>The keys the tab lists, in its order.</summary>
        internal List<GameKeyOption> Listed { get; } = new List<GameKeyOption>();

        /// <summary>The name the tab gives each group.</summary>
        internal Dictionary<string, string> GroupNames { get; } = new Dictionary<string, string>();

        /// <summary>What the tab calls each key of the keyboard.</summary>
        internal Dictionary<Key, string> KeyTexts { get; } = new Dictionary<Key, string>();

        /// <summary>The tab's explanation of each key of the game's.</summary>
        internal Dictionary<GameKeyId, string> Descriptions { get; } = new Dictionary<GameKeyId, string>();

        /// <summary>Every change the game was asked for, as "DropWeapon=H", or "=none".</summary>
        internal List<string> Changes { get; } = new List<string>();

        /// <summary>Whether the game refuses every change.</summary>
        internal bool RefusesChanges { get; set; }

        /// <summary>The keys of the game's whose change it refuses.</summary>
        internal HashSet<GameKeyId> Refused { get; } = new HashSet<GameKeyId>();

        public bool IsTheGamesScreenOpen { get; set; }

        /// <summary>Lists a key of the game's under a group, bound to the key it starts with, with the name the game gives it.</summary>
        internal GameKeyOption Add(string group, string category, int number, string name, Key atStart, string shownName)
        {
            var option = new GameKeyOption(new GameKeyId(category, number, name, atStart), group, atStart);
            Listed.Add(option);
            _bindings.Keys[option.Id] = atStart;
            _bindings.Names[option.Id] = shownName;
            return option;
        }

        public IReadOnlyList<GameKeyOption> Keys() => Listed.ToArray();

        public bool TryReadGroupName(string group, out string name)
        {
            bool named = GroupNames.TryGetValue(group, out string? given);
            name = given ?? string.Empty;
            return named;
        }

        public bool TryReadKeyText(Key key, out string text)
        {
            bool named = KeyTexts.TryGetValue(key, out string? given);
            text = given ?? string.Empty;
            return named;
        }

        public bool TryReadDescription(GameKeyId gameKey, out string description)
        {
            bool given = Descriptions.TryGetValue(gameKey, out string? text);
            description = text ?? string.Empty;
            return given;
        }

        public bool TryChange(GameKeyId gameKey, Key? key)
        {
            Changes.Add(gameKey.Name + "=" + (key?.ToString() ?? "none"));
            if (RefusesChanges || Refused.Contains(gameKey))
            {
                return false;
            }

            _bindings.Keys[gameKey] = key;
            return true;
        }
    }
}
