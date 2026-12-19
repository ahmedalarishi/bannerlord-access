using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key in the smithy, beside what every screen has (round
    /// 122). The key table asks for it on every screen; only the smithy's screens give it
    /// something to do, a row marked as the main one. F1, which reads the smithy's numbers,
    /// became a key of every screen in round 150: character creation's panel is read by it too.
    /// </summary>
    internal static class SmithyActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Smithy);

        /// <summary>It acts as its key comes up, as Enter does: a key a player chose for it too (round 153).</summary>
        internal static readonly KeyAction MainRow = Here.Mod(
            "MainRow", "Forge, smelt or refine", "Presses the screen's big button from any row: forges, smelts or refines at once.",
            KeyReads.WentDown | KeyReads.CameUp, Shift(Key.Enter), Shift(Key.NumpadEnter));

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}
