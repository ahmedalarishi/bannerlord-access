namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The keys the game binds to its own actions, and the names it gives them, read afresh on
    /// every call (round 153). A player can move one in the game's options, and the game changes
    /// it in place: the mod says what came of the game's key that the player has now. The tests
    /// set the keys and the names.
    /// </summary>
    public interface IGameKeyBindings
    {
        /// <summary>
        /// The key the game binds to that key of its own now: null where it binds none. False
        /// where the game could not be read, and then the key is the one the action starts with.
        /// </summary>
        bool TryRead(GameKeyId gameKey, out Key? bound);

        /// <summary>
        /// The name the game's options screen gives that key of its own, in the game's language.
        /// False where the game's texts have none for it, as after an update that renamed one.
        /// </summary>
        bool TryReadName(GameKeyId gameKey, out string name);

        /// <summary>
        /// What the game's options screen calls a key of the keyboard, by the keyboard's layout,
        /// such as "Left Shift" (round 156). False where its texts have nothing for it.
        /// </summary>
        bool TryReadKeyText(Key key, out string text);
    }
}
