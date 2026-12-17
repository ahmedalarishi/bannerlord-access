namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The window in which the engine itself takes commands (round 149), read from the
    /// engine's native code, v1.5.7. The engine draws it over the game, so no screen reader
    /// sees into it. It opens and shuts as Tilde goes down while the left Alt is held. While it
    /// is open and has the focus, the engine hides the whole keyboard from the game, and so from
    /// the mod; in the frame of the key itself it does so as well. Nothing tells whether it is
    /// open.
    /// </summary>
    internal interface IEngineConsole
    {
        /// <summary>Whether the game's window is in front. Elsewhere the keys are another program's.</summary>
        bool IsTheGameInFront { get; }

        /// <summary>
        /// Whether a key is down for Windows, from which the engine cannot hide it. Windows also
        /// says yes, once, for a key that went down and came up since it was asked about it last.
        /// </summary>
        bool IsDownForWindows(Key key);

        /// <summary>Shuts the window where it is open, and opens it where it is shut.</summary>
        void SwitchTheWindow();
    }
}
