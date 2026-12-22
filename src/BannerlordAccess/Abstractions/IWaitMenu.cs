namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's menu that waits (round 158): a siege, "Wait here for some time", captivity.
    /// The game runs time while it is up and takes its own time keys there. The key table asks
    /// what became of such a key, and the log gets a line for each press. The game adapter reads
    /// the menu and the game's time anew at every call; the tests set them.
    /// </summary>
    public interface IWaitMenu
    {
        /// <summary>The menu that is up, as it is now, where it is one that waits; null for any other menu and for none.</summary>
        WaitMenuState? Read();
    }

    /// <summary>A menu that waits, and what decides about the game's time in it, at one moment.</summary>
    public readonly struct WaitMenuState
    {
        public WaitMenuState(string menuId, bool isWaiting, string timeMode, bool isTimeLocked = false, bool isGameStateOff = false)
        {
            MenuId = menuId;
            IsWaiting = isWaiting;
            TimeMode = timeMode;
            IsTimeLocked = isTimeLocked;
            IsGameStateOff = isGameStateOff;
        }

        /// <summary>The menu by the game's own name for it, such as "menu_siege_strategies" (GameMenu.StringId).</summary>
        public string MenuId { get; }

        /// <summary>The wait has started: only then the game takes its time keys there (GameMenu.IsWaitActive).</summary>
        public bool IsWaiting { get; }

        /// <summary>What time does, by the game's own name, such as "Stop" (Campaign.TimeControlMode).</summary>
        public string TimeMode { get; }

        /// <summary>The game keeps time as it is, whatever the key (Campaign.TimeControlModeLock).</summary>
        public bool IsTimeLocked { get; }

        /// <summary>The game's state is switched off, as it is under the pause menu: the map does not tick (GameStateManager.ActiveStateDisabledByUser).</summary>
        public bool IsGameStateOff { get; }
    }
}
