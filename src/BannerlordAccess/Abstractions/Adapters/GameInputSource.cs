using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's static input behind the seam: the one place where the mod's reading of
    /// keys touches TaleWorlds. Key mirrors InputKey's values, so the cast is the whole
    /// mapping, also for a key of the game's that the mod has no name for.
    ///
    /// While the mod's filter stands in front of the game's keyboard (round 148), the mod
    /// reads beneath it: through the filter it would see only what the game is told.
    /// </summary>
    public sealed class GameInputSource : IInputSource
    {
        /// <summary>The game numbers the keyboard's keys first, then the controller and the mouse, from its left stick on.</summary>
        private static readonly IReadOnlyList<Key> KeyboardKeys = Enum.GetValues(typeof(InputKey)).Cast<InputKey>()
            .Where(key => key > InputKey.Invalid && key < InputKey.ControllerLStick).Distinct().Select(Of).ToArray();

        private IInputManager? _beneathTheFilter;

        /// <summary>
        /// The object the game itself asks, or the one beneath the filter. While the game's
        /// on-screen keyboard is up the game's answer stands, which is no key at all.
        /// </summary>
        private IInputManager Manager =>
            _beneathTheFilter == null || TaleWorlds.InputSystem.Input.IsOnScreenKeyboardActive
                ? TaleWorlds.InputSystem.Input.InputManager
                : _beneathTheFilter;

        /// <summary>The seam's value for a key of the game's: one the game has bound, or one out of its whole list.</summary>
        internal static Key Of(InputKey key) => (Key)(int)key;

        /// <summary>The filter was put in front of this keyboard; none when it was taken away.</summary>
        internal void ReadBeneath(IInputManager? keyboard) => _beneathTheFilter = keyboard;

        public IReadOnlyList<Key> Keyboard => KeyboardKeys;

        public bool IsKeyPressed(Key key) => Manager.IsKeyPressed((InputKey)(int)key);

        public bool IsKeyReleased(Key key) => Manager.IsKeyReleased((InputKey)(int)key);

        public bool IsKeyDown(Key key) => Manager.IsKeyDown((InputKey)(int)key);
    }
}
