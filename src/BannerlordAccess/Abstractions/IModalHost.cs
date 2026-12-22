namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What lets a screen of the mod's own have the keyboard to itself (round 110).
    ///
    /// The mod reads its keys from the keyboard directly, so it hears them whatever the
    /// game is doing. A screen of the mod that only listened would therefore sit over a
    /// game that listens too: in a scene Space would jump and Enter open the event log,
    /// on the map the arrows would steer the party. That is why the hearing quiz of round
    /// 106 opens at the main menu alone. An options screen has to open everywhere, so
    /// the keyboard has to be taken from the game for as long as it is open, and the
    /// game paused where one is running.
    ///
    /// The game side does this the way the game's own dialogs do (see GameModalHost).
    /// The tests script it.
    /// </summary>
    internal interface IModalHost
    {
        /// <summary>True from a successful take until the release.</summary>
        bool IsHeld { get; }

        /// <summary>
        /// True while the keyboard is with the mod at this moment. It is held and yet not
        /// with the mod while a dialog of the game has come up over the mod's screen: the
        /// dialog has the keys until it closes, and the mod's screen must not act on them.
        /// </summary>
        bool HasKeyboard { get; }

        /// <summary>
        /// Takes the keyboard and the mouse from the game, and pauses a game that is
        /// running. False when it cannot, with a sentence to speak; nothing is held then.
        /// </summary>
        /// <param name="screen">The screen that asks, as the sentence names it, with its article: "The options".</param>
        bool TryTake(string screen, out string? refusal);

        /// <summary>Gives back everything that was taken. Harmless when nothing is held.</summary>
        void Release();

        /// <summary>
        /// One frame while held: keeps what was taken. False when it is lost and cannot
        /// be had back; nothing is held then, and the screen that asked has to close.
        /// </summary>
        bool Keep();
    }
}
