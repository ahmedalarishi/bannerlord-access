using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The notices that stand on the campaign map now, and what a player can do with one (round
    /// 158): the game's click on its picture, and the right click that puts it away.
    /// </summary>
    internal interface IMapNotices
    {
        /// <summary>
        /// Every notice on the map, the newest first, read anew at each call: also those the game
        /// hides behind its "+N" for want of room. Null where they cannot be read; the log says why.
        /// </summary>
        IReadOnlyList<MapNotice>? Standing();

        /// <summary>The game's click on a notice. False where that notice is gone, or the click failed; the log says which.</summary>
        bool Open(MapNotice notice);

        /// <summary>
        /// Takes a notice off the map, as the game's right click does, which refuses an offer.
        /// False where that notice is gone, or it failed; the log says which.
        /// </summary>
        bool PutAway(MapNotice notice);
    }
}
