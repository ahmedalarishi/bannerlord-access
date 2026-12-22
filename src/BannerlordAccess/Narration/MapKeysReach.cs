namespace BannerlordAccess.Narration
{
    /// <summary>
    /// How far the map's own keys reach under the screens on top (round 152). A screen owns the
    /// keyboard, except a wait with nothing to choose: there the game reads its own time keys
    /// (MapScreen.BeforeTick, read from the game's code, v1.5.7), and nothing of the map moves.
    /// Under every other menu the player has to turn to the map first (round 158).
    /// </summary>
    public enum MapKeysReach
    {
        /// <summary>No screen is up: every key of the map's.</summary>
        Everything,

        /// <summary>A wait with nothing to choose, such as captivity's: the time keys, and the keys that only read the map.</summary>
        TimeAndLook,

        /// <summary>
        /// The player turned to the map from a menu (round 158, <see cref="MapTurn"/>): the keys
        /// that only read the map, as under a wait with nothing to choose. Whether the game takes
        /// its time keys there is said beside it (<see cref="TimeKeysReach"/>).
        /// </summary>
        TurnedTo,

        /// <summary>A screen owns the keyboard, or a story notice.</summary>
        Nothing,
    }

    /// <summary>What follows from how far the map's keys reach.</summary>
    internal static class MapKeysReachMeaning
    {
        /// <summary>Whether the player is at the map: no screen is over it, or they turned to it from one. A prisoner looks at it from their wait and is not.</summary>
        internal static bool IsAtTheMap(this MapKeysReach reach) => reach == MapKeysReach.Everything || reach == MapKeysReach.TurnedTo;
    }
}
