namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The layout of the player's keyboard (round 164, stage six of docs/INPUT-SYSTEM.md): what
    /// the key at a place writes. A member of <see cref="Key"/> is a place on the keyboard, for the
    /// mod as for the game, and only a key's spoken name asks what is written there. A player can
    /// change the layout while the game runs, so it is asked anew at every question.
    /// </summary>
    public interface IKeyboardLayout
    {
        /// <summary>What the key writes on the layout in use now: false where the layout could not be asked.</summary>
        bool TryRead(Key key, out KeyWriting writing);
    }
}
