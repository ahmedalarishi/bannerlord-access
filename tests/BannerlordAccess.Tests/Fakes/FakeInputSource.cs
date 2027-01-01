using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A scripted keyboard, one Press call per frame: the keys named go down in that
    /// frame, and the keys of the frame before come up in it, as a tapped key does. Hold
    /// keeps a key down across frames: a modifier, or a key that has just gone down. LetGo
    /// lets such a key come up in the next frame.
    /// </summary>
    public sealed class FakeInputSource : IInputSource
    {
        /// <summary>Every key there is, in one list that every stand-in begins with and none writes to.</summary>
        private static readonly Key[] EveryKey = Enum.GetValues(typeof(Key)).Cast<Key>().ToArray();

        private readonly HashSet<Key> _pressed = new HashSet<Key>();
        private readonly HashSet<Key> _released = new HashSet<Key>();
        private readonly HashSet<Key> _held = new HashSet<Key>();
        private readonly HashSet<Key> _letGo = new HashSet<Key>();

        /// <summary>Every key of the keyboard. A test can add one the mod has no name for, as the game's keyboard has.</summary>
        public IReadOnlyList<Key> Keyboard { get; set; } = EveryKey;

        /// <summary>Every key that was asked about, whatever the question was.</summary>
        public HashSet<Key> AskedFor { get; } = new HashSet<Key>();

        public void Press(params Key[] keys)
        {
            _released.Clear();
            _released.UnionWith(_pressed);
            _released.ExceptWith(_held);
            _released.UnionWith(_letGo);
            _letGo.Clear();

            _pressed.Clear();
            foreach (Key key in keys)
            {
                _pressed.Add(key);
                _released.Remove(key);
            }
        }

        public void Hold(params Key[] keys)
        {
            foreach (Key key in keys)
            {
                _held.Add(key);
            }
        }

        /// <summary>A key that was held comes up in the next frame.</summary>
        public void LetGo(Key key)
        {
            _held.Remove(key);
            _letGo.Add(key);
        }

        public void ReleaseAll()
        {
            _held.Clear();
            _letGo.Clear();
            _pressed.Clear();
            _released.Clear();
        }

        public bool IsKeyPressed(Key key)
        {
            AskedFor.Add(key);
            return _pressed.Contains(key);
        }

        public bool IsKeyReleased(Key key)
        {
            AskedFor.Add(key);
            return _released.Contains(key);
        }

        public bool IsKeyDown(Key key)
        {
            AskedFor.Add(key);
            return _held.Contains(key) || _pressed.Contains(key);
        }
    }
}
