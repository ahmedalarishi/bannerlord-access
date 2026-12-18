namespace BannerlordAccess.Narration
{
    /// <summary>
    /// How far the map's own keys reach under the screens on top (round 152). A screen owns the
    /// keyboard, except a wait with nothing to choose: there the game reads its own time keys
    /// (MapScreen.BeforeTick, read from the game's code, v1.5.7), and nothing of the map moves.
    /// </summary>
    public enum MapKeysReach
    {
        /// <summary>No screen is up: every key of the map's.</summary>
        Everything,

        /// <summary>A wait with nothing to choose, such as captivity's: the time keys, and the keys that only read the map.</summary>
        TimeAndLook,

        /// <summary>A screen owns the keyboard.</summary>
        Nothing,
    }
}
