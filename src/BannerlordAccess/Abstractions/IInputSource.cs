using System.Collections.Generic;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The frame-polled state of the keyboard: IsKeyPressed is the edge (went down this
    /// frame), IsKeyReleased the other edge (came up this frame), IsKeyDown the level
    /// (held). The key tables ask for actions, through Services/KeyReader, which reads
    /// here. The game adapter is GameInputSource; tests script presses through a fake, so
    /// every gesture-to-intent rule is provable offline.
    /// </summary>
    public interface IInputSource
    {
        /// <summary>Every key of the keyboard, also those the mod has no name for. No button of the mouse.</summary>
        IReadOnlyList<Key> Keyboard { get; }

        bool IsKeyPressed(Key key);

        bool IsKeyReleased(Key key);

        bool IsKeyDown(Key key);
    }
}
