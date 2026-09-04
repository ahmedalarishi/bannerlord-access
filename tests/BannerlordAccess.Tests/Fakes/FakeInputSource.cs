using System.Collections.Generic;
using BannerlordAccess.Input;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A scripted keyboard: Press marks the edge presses of the next tick (replacing the
    /// previous tick's), Hold keeps modifiers down across ticks.
    /// </summary>
    public sealed class FakeInputSource : IInputSource
    {
        private readonly HashSet<Key> _pressed = new HashSet<Key>();
        private readonly HashSet<Key> _held = new HashSet<Key>();

        public void Press(params Key[] keys)
        {
            _pressed.Clear();
            foreach (Key key in keys)
            {
                _pressed.Add(key);
            }
        }

        public void Hold(params Key[] keys)
        {
            foreach (Key key in keys)
            {
                _held.Add(key);
            }
        }

        public void ReleaseAll()
        {
            _held.Clear();
            _pressed.Clear();
        }

        public bool IsKeyPressed(Key key) => _pressed.Contains(key);

        public bool IsKeyDown(Key key) => _held.Contains(key) || _pressed.Contains(key);
    }
}
