using System;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What the smithy asks of the game beyond its view models (round 139, step 8 of
    /// docs/PLAN-2026-12.md): the hint a sighted player hovers on a piece of the Forge tab and on
    /// a weapon of the Smelt tab, each as the game's own tooltip gives it, and the game's text
    /// dialog that asks a finished weapon's new name. The game's side does each through the
    /// game's own calls; the tests set what they say, and answer the dialog.
    /// </summary>
    public interface ISmithyGame
    {
        /// <summary>The hint of a piece's card on the Forge tab: its kind, its own numbers, and the materials it takes; null where there is none.</summary>
        string? PieceStats(object? pieceCard);

        /// <summary>The stats of a weapon's row on the Smelt tab, its full name first; null where there are none.</summary>
        string? WeaponStats(object weaponRow);

        /// <summary>Asks for a name in the game's text dialog, under a title that is a text of the game's with its id, and hands the answer on.</summary>
        void AskName(string title, Action<string> named);
    }
}
