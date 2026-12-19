using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The Controls tab of the mod's options screen (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): a row for each key a player can change (<see cref="KeySlot"/>),
    /// under the place where it works, and the keys that act only in a mode under that mode.
    /// Its rows come from the catalog, so a new key of a place whose keys can change has its row
    /// without a line here. A row reads the key it has now from the bindings.
    /// </summary>
    internal sealed class ControlsTab
    {
        private readonly KeyBindings _bindings;
        private readonly IReadOnlyList<KeySlot> _slots;

        internal ControlsTab(KeyBindings bindings)
        {
            _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            _slots = KeySlot.InRowOrder(bindings.Actions);
        }

        /// <summary>The keys of the tab, said as the screen opens on it.</summary>
        internal string Hint =>
            "Tab switches tabs. Up and Down move through the keys, H jumps to the next heading. Period explains the key. Escape closes.";

        /// <summary>A row for each slot, with a heading where a new place or mode begins.</summary>
        internal IEnumerable<PanelRow> Rows()
        {
            string? above = null;
            foreach (KeySlot slot in _slots)
            {
                string heading = slot.Heading;
                if (heading != above)
                {
                    yield return PanelRow.Heading(() => heading);
                    above = heading;
                }

                yield return new PanelRow(() => KeyChoiceWords.Row(slot, _bindings.Of(slot)), item: () => slot);
            }
        }
    }
}
