using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The engine's console window as its native code has it (v1.5.7): Tilde going down with the
    /// left Alt held opens it and shuts it, every key is hidden in that frame, and they all stay
    /// hidden while the window is open and has the focus. Frame sets which keys are down in the
    /// frame that begins. As Windows does, it says yes once for a key that was tapped since it
    /// was asked about it last. It is also the keyboard as the engine lets the game see it.
    /// </summary>
    internal sealed class FakeEngineConsole : IEngineConsole, IInputSource
    {
        private static readonly Key[] Keys = { Key.LeftShift, Key.LeftControl, Key.LeftAlt, Key.Tilde, Key.A };

        private readonly HashSet<Key> _tappedSinceAsked = new HashSet<Key>();
        private Key[] _down = Array.Empty<Key>();
        private Key[] _engineHas = Array.Empty<Key>();
        private bool _hidesForItsKey;
        private bool _hasFocus;
        private bool _wasOpenAFrameAgo;

        /// <summary>Whether the window is open. A test sets it for a window that was open before.</summary>
        public bool IsOpen { get; set; }

        /// <summary>The window takes the keyboard a frame after it came up: for that one frame the key that opened it is in sight.</summary>
        public bool TakesTheKeysAFrameLater { get; set; }

        /// <summary>The engine hears of a key a frame after Windows does.</summary>
        public bool HearsOfAKeyAFrameLater { get; set; }

        /// <summary>The keys never reach the engine, whether its window is open or shut: they went down in another window, or a program over the game takes them.</summary>
        public bool NeverHearsOfAKey { get; set; }

        /// <summary>A key that Windows holds down by itself, as its sticky keys do with a Shift that was tapped. The engine reads the keyboard itself and knows nothing of it.</summary>
        public Key? HeldByWindows { get; set; }

        /// <summary>How often the mod switched the window.</summary>
        public int Switched { get; private set; }

        /// <summary>How often the mod looked through the whole keyboard.</summary>
        public int Looks { get; private set; }

        public bool IsTheGameInFront { get; set; } = true;

        public IReadOnlyList<Key> Keyboard
        {
            get
            {
                Looks++;
                return Keys;
            }
        }

        public void Frame(params Key[] down)
        {
            Key[] hears = NeverHearsOfAKey ? Array.Empty<Key>() : HearsOfAKeyAFrameLater ? _down : down;
            _hidesForItsKey = IsTheGameInFront && hears.Contains(Key.LeftAlt) && hears.Contains(Key.Tilde) && !_engineHas.Contains(Key.Tilde);
            _engineHas = hears;
            bool wasOpen = IsOpen;
            if (_hidesForItsKey)
            {
                IsOpen = !IsOpen;
            }

            _hasFocus = !TakesTheKeysAFrameLater || _wasOpenAFrameAgo;
            _wasOpenAFrameAgo = wasOpen;
            _tappedSinceAsked.UnionWith(down.Except(_down));
            _down = down;
        }

        public bool IsDownForWindows(Key key) => _tappedSinceAsked.Remove(key) | _down.Contains(key) | key == HeldByWindows;

        public bool IsKeyDown(Key key) => _engineHas.Contains(key) && !_hidesForItsKey && !(IsOpen && _hasFocus);

        public bool IsKeyPressed(Key key) => throw new NotSupportedException("The watch asks what is held.");

        public bool IsKeyReleased(Key key) => throw new NotSupportedException("The watch asks what is held.");

        public void SwitchTheWindow()
        {
            Switched++;
            IsOpen = !IsOpen;
        }
    }
}
