using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the inventory screen was opened for (round 147). One screen of the game's serves a
    /// market, the loot, a stash, a warehouse, the goods of another party, and the plain
    /// inventory from the map, where what is put on the other side is destroyed.
    ///
    /// Only that last one changes the words of a move. Wherever a thing goes, it has moved and
    /// no more: what is bought, kept or thrown away is settled by Enter (round 149, the owner's
    /// word).
    /// </summary>
    internal static class InventoryPurpose
    {
        /// <summary>What the other side is called where what lies there at the end is destroyed.</summary>
        internal const string DiscardPile = "the discard pile";

        /// <summary>
        /// The other side is nobody's, and what lies there at the end is gone. The game names no
        /// purpose then and no other party. With another party of yours it names no purpose
        /// either, and its own button says "Discard" there too, but the things change hands
        /// (InventoryScreenHelper and InventoryLogic.Initialize, v1.5.7).
        /// </summary>
        internal static bool IsDiscardPile(object viewModel, LogService log) =>
            ReflectionAccess.ReadPropertyAsText(viewModel, "_usageType", log) == "Default"
                && ReflectionAccess.ReadProperty<object>(viewModel, "_inventoryLogic.OtherParty", log) == null;
    }
}
