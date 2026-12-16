using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key in the smithy, beside what every screen has (round
    /// 122). The key table asks for both on every screen; only the smithy's screens give them
    /// something to do, a row marked as the main one and a summary.
    /// </summary>
    internal static class SmithyActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Smithy);

        internal static readonly KeyAction MainRow = Here.Mod(
            "MainRow", "Forge, smelt or refine", "Presses the screen's big button from any row: forges, smelts or refines at once.",
            Shift(Key.Enter), Shift(Key.NumpadEnter));

        internal static readonly KeyAction Summary = Here.Mod(
            "Summary", "The weapon's numbers", "Reads all the weapon's numbers in one line.", Key.F1);

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}
