namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Whether the game takes its time keys under the screens on top, and whose Space is there
    /// (round 158). It takes them on the open map and in a menu that waits, whether or not that
    /// menu has something to choose (MapScreen.BeforeTick, read from the game's code, v1.5.7).
    /// The map's other keys reach less far: <see cref="MapKeysReach"/>.
    /// </summary>
    public enum TimeKeysReach
    {
        /// <summary>The game's alone: on the open map, in a wait while no row has the focus, and where the player turned from one to the map.</summary>
        Alone,

        /// <summary>A row of a wait, or of the panel beside it, has the focus: Space is the row's, and the filter keeps it from the game (<see cref="Services.KeyMode.WaitRow"/>).</summary>
        BesideARow,

        /// <summary>
        /// The player turned to the map from a menu in which the game runs no time, such as a
        /// town's first one (round 159). It takes none of its time keys there, and the mod says
        /// that time stands still: on the map a key without a word would seem broken.
        /// </summary>
        TimeStands,

        /// <summary>Another screen owns the keyboard, or a story notice.</summary>
        Nothing,
    }

    /// <summary>What follows from how far the game's time keys reach.</summary>
    internal static class TimeKeysReachMeaning
    {
        /// <summary>Whether the game takes them now, so that time can go on: on the open map, and in a wait.</summary>
        internal static bool TheGameTakesThem(this TimeKeysReach reach) => reach == TimeKeysReach.Alone || reach == TimeKeysReach.BesideARow;
    }
}
