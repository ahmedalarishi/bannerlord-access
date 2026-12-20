namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One row of the game's own Keybindings tab (round 156, stage three of
    /// docs/INPUT-SYSTEM.md): the game's key, the group the tab lists it under, and the keyboard
    /// key it starts with. The key it has now is read apart, through
    /// <see cref="IGameKeyBindings"/>: a player can move it.
    /// </summary>
    public readonly struct GameKeyOption
    {
        public GameKeyOption(GameKeyId id, string group, Key atStart)
        {
            Id = id;
            Group = group;
            AtStart = atStart;
        }

        /// <summary>The game's key.</summary>
        public GameKeyId Id { get; }

        /// <summary>The game's name of the group its tab lists it under, such as "ActionCategory".</summary>
        public string Group { get; }

        /// <summary>
        /// The keyboard key the game's code gives it, which Backspace puts back. It may be a key
        /// the mod has no name for, as Backslash, or a mouse button: the game names those.
        /// </summary>
        public Key AtStart { get; }
    }
}
