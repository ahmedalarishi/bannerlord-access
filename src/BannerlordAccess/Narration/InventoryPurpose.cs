using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the inventory screen was opened for, which says what moving a thing across it is
    /// (round 147). One screen of the game's serves a market, the loot, a stash, a warehouse,
    /// the goods of another party, and the plain inventory from the map, where what is put on
    /// the other side is destroyed.
    /// </summary>
    internal static class InventoryPurpose
    {
        /// <summary>What you did with a thing that came to you, and what was done with it: "Took", "taken".</summary>
        internal static (string Did, string Done) Taken(object viewModel, LogService log) =>
            IsTrade(viewModel, log) ? ("Bought", "bought") : ("Took", "taken");

        /// <summary>What you did with a thing that went to the other side, and what was done with it: "Gave", "given".</summary>
        internal static (string Did, string Done) Given(object viewModel, LogService log) =>
            IsTrade(viewModel, log) ? ("Sold", "sold")
            : IsDiscardPile(viewModel, log) ? ("Discarded", "discarded")
            : ("Gave", "given");

        /// <summary>
        /// The other side is nobody's, and what lies there at the end is gone. The game names no
        /// purpose then and no other party. With another party of yours it names no purpose
        /// either, and its own button says "Discard" there too, but the things change hands
        /// (InventoryScreenHelper and InventoryLogic.Initialize, v1.5.7).
        /// </summary>
        internal static bool IsDiscardPile(object viewModel, LogService log) =>
            ReflectionAccess.ReadPropertyAsText(viewModel, "_usageType", log) == "Default"
                && ReflectionAccess.ReadProperty<object>(viewModel, "_inventoryLogic.OtherParty", log) == null;

        /// <summary>Money changes hands.</summary>
        private static bool IsTrade(object viewModel, LogService log) =>
            ReflectionAccess.ReadProperty<bool>(viewModel, "IsTrading", log);
    }
}
