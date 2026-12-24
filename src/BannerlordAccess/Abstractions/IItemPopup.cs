using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The item popup a sighted player hovers on the inventory and trade screen (round 137, step 8
    /// of docs/PLAN-2026-12.md): the stats the game's own tooltip gives an item row, the words of
    /// the small pictures on its card (round 167), and the trade rumors below them. The stats of an
    /// item on a barter's table come from here too, by the owner's word (round 158): the table shows
    /// its picture and its name alone. The game's side reads each through the game's own calls; the
    /// tests set what they say.
    /// </summary>
    public interface IItemPopup
    {
        /// <summary>The stats of an item row, or of an item in a barter, its full name first; null where there are none.</summary>
        string? Stats(object itemRow);

        /// <summary>The words of the small pictures on an item row's card, as the mouse brings them up over each, in the card's order; empty where there are none.</summary>
        IReadOnlyList<string> Pictures(object itemRow);

        /// <summary>The trade rumors of an item row: where it buys cheaper or sells higher than here; null where there are none.</summary>
        string? TradeRumors(object itemRow);
    }
}
