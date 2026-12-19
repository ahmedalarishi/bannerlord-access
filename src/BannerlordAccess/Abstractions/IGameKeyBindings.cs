namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The keys the game binds to its own actions, read afresh on every call (round 153). A
    /// player can move one in the game's options, and the game changes it in place: the mod
    /// says what came of the game's key that the player has now. The tests set the keys.
    /// </summary>
    public interface IGameKeyBindings
    {
        /// <summary>
        /// The key the game binds to that key of its own now: null where it binds none. False
        /// where the game could not be read, and then the key is the one the action starts with.
        /// </summary>
        bool TryRead(GameKeyId gameKey, out Key? bound);
    }
}
