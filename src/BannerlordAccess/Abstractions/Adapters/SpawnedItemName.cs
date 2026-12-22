using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// What a thing that lies about in a scene is called (round 158): the item's name with its
    /// quality, "Rusty Falchion", as the game's own prompt over it has it
    /// (SpawnedItemEntity.GetDescriptionMessage, read from the game's code, v1.5.7). The one
    /// place for it: the bracket list, the words as it is picked up or dropped, and the log.
    /// </summary>
    internal static class SpawnedItemName
    {
        /// <summary>The name; null where there is no item, for the game's own method fails there.</summary>
        internal static string? Of(SpawnedItemEntity? thing)
        {
            MissionWeapon? weapon = thing?.WeaponCopy;
            return weapon?.Item == null ? null : weapon.Value.GetModifiedItemName()?.ToString();
        }
    }
}
