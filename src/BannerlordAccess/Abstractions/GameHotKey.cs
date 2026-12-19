using System.Collections.Generic;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// A hot key of the game's (round 153): a key a screen reads by a name, such as the tabs'
    /// Q and E. Its keys are set in the game's code and kept: the game's options do not show
    /// it, and its file replaces a hot key's keys only where edited by hand
    /// (HotKeyManager.LoadAsync, read from the game's code, v1.5.7). The names are the game's
    /// own constants, and the keys are those its code registers.
    /// </summary>
    public readonly struct GameHotKey
    {
        public GameHotKey(string category, string name, params Key[] keys)
        {
            Category = category;
            Name = name;
            Keys = keys;
        }

        /// <summary>The game's name of the category, such as "GenericPanelGameKeyCategory".</summary>
        public string Category { get; }

        /// <summary>The game's name of the hot key, such as "SwitchToPreviousTab": its texts name the key by it.</summary>
        public string Name { get; }

        /// <summary>The keys of the keyboard it has, as the game's code registers them.</summary>
        public IReadOnlyList<Key> Keys { get; }

        internal static GameHotKey Confirm => Panel(GenericPanelGameKeyCategory.Confirm, Key.Enter, Key.NumpadEnter);

        internal static GameHotKey SwitchToPreviousTab => Panel(GenericPanelGameKeyCategory.SwitchToPreviousTab, Key.Q);

        internal static GameHotKey SwitchToNextTab => Panel(GenericPanelGameKeyCategory.SwitchToNextTab, Key.E);

        internal static GameHotKey TakeAll => Panel(GenericPanelGameKeyCategory.TakeAll, Key.A);

        internal static GameHotKey GiveAll => Panel(GenericPanelGameKeyCategory.GiveAll, Key.D);

        internal static GameHotKey Copy => new GameHotKey(CraftingHotkeyCategory.CategoryId, CraftingHotkeyCategory.Copy, Key.C);

        internal static GameHotKey Paste => new GameHotKey(CraftingHotkeyCategory.CategoryId, CraftingHotkeyCategory.Paste, Key.V);

        /// <summary>For the log: "GenericPanelGameKeyCategory SwitchToPreviousTab".</summary>
        public override string ToString() => Category + " " + Name;

        private static GameHotKey Panel(string name, params Key[] keys) => new GameHotKey(GenericPanelGameKeyCategory.CategoryId, name, keys);
    }
}
