using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the Controls tab of the mod's options says (round 153, stage two of
    /// docs/INPUT-SYSTEM.md): a row with the key it has now, and what Period reads of it. A key
    /// is said in the manual's words (<see cref="KeyChord.Spoken"/>).
    /// </summary>
    internal static class KeyChoiceWords
    {
        internal const string NoKey = "no key";

        /// <summary>A row: "Next target: right bracket", or "Turn to the path: no key".</summary>
        internal static string Row(KeySlot slot, IReadOnlyList<KeyChord> keys) => slot.Action.Name + ": " + Keys(keys);

        /// <summary>What Period reads on a row: what the action does, and the key it starts with.</summary>
        internal static string Explain(KeySlot slot) => $"{slot.Action.Explanation} The default is {Keys(slot.Defaults)}.";

        /// <summary>Keys that do the same, as one says them: "Shift plus Enter or Shift plus Numpad Enter".</summary>
        internal static string Keys(IReadOnlyList<KeyChord> keys) =>
            keys.Count == 0 ? NoKey : string.Join(" or ", keys.Select(key => key.Spoken));
    }
}
