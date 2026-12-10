namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's screens as the mod's frame reads them (round 132): which screen is on top,
    /// which layer has the keyboard, whether the loading window is up, and whether the engine
    /// is paused. The game adapter asks the game anew at every call; the tests set them.
    /// </summary>
    public interface IGameScreens
    {
        /// <summary>The type name of the screen on top, or "no screen".</summary>
        string TopScreenName { get; }

        /// <summary>The name of the layer that has the keyboard, or "nothing".</summary>
        string KeyboardOwner { get; }

        /// <summary>The game's loading window is up.</summary>
        bool IsLoading { get; }

        /// <summary>The engine is paused, as the game's own dialogs pause it.</summary>
        bool IsPaused { get; }
    }
}
