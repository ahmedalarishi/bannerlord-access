namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The frame-polled keyboard state a key table reads: IsKeyPressed is the edge (went
    /// down this frame), IsKeyReleased the other edge (came up this frame), IsKeyDown the
    /// level (held). The game adapter is GameInputSource; tests script presses through a
    /// fake, so every gesture-to-intent rule is provable offline.
    /// </summary>
    public interface IInputSource
    {
        bool IsKeyPressed(Key key);

        bool IsKeyReleased(Key key);

        bool IsKeyDown(Key key);
    }
}
