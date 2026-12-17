using TaleWorlds.InputSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's static input behind the seam: the one place where the mod's reading of
    /// keys touches TaleWorlds. Key mirrors InputKey's values, so the cast is the whole
    /// mapping, also for a key of the game's that the mod has no name for.
    /// </summary>
    public sealed class GameInputSource : IInputSource
    {
        /// <summary>The seam's value for a key of the game's: one the game has bound, or one out of its whole list.</summary>
        internal static Key Of(InputKey key) => (Key)(int)key;

        public bool IsKeyPressed(Key key) => TaleWorlds.InputSystem.Input.IsKeyPressed((InputKey)(int)key);

        public bool IsKeyReleased(Key key) => TaleWorlds.InputSystem.Input.IsKeyReleased((InputKey)(int)key);

        public bool IsKeyDown(Key key) => TaleWorlds.InputSystem.Input.IsKeyDown((InputKey)(int)key);
    }
}
