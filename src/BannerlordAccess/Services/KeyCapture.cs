using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The key a player presses for a row of the Controls tab (round 153, stage two of
    /// docs/INPUT-SYSTEM.md). It counts once every key is up again, as on the game's own key
    /// tab: so no key that went into the choice comes up, or stays down, where the mod's keys
    /// act again. It is the last key that went down, with the Shift and Ctrl that were held as it
    /// went down; a Shift or a Ctrl pressed alone is a key of its own, which the rules refuse. A
    /// key that was down as the wait began is no choice, as the Space that asked for one.
    ///
    /// It looks at every key of the keyboard, also one the mod has no name for, and decides
    /// nothing of what the key means: Escape is a key here like any other.
    /// </summary>
    internal sealed class KeyCapture
    {
        private readonly IInputSource _keyboard;

        /// <summary>The keys that were down as the wait began, until each is up.</summary>
        private readonly HashSet<Key> _downBefore = new HashSet<Key>();

        private Key? _key;
        private KeyModifiers _held;

        /// <summary>The last Shift or Ctrl that went down: the choice where no other key did.</summary>
        private Key? _alone;

        internal KeyCapture(IInputSource keyboard)
        {
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
        }

        /// <summary>Whether it waits for a key.</summary>
        internal bool IsWaiting { get; private set; }

        /// <summary>Begins to wait for a key. What is down now counts for nothing.</summary>
        internal void Start()
        {
            IsWaiting = true;
            _key = null;
            _alone = null;
            _held = KeyModifiers.None;
            _downBefore.Clear();
            IReadOnlyList<Key> keys = _keyboard.Keyboard;
            for (int index = 0; index < keys.Count; index++)
            {
                if (_keyboard.IsKeyDown(keys[index]))
                {
                    _downBefore.Add(keys[index]);
                }
            }
        }

        /// <summary>Stops waiting.</summary>
        internal void Stop() => IsWaiting = false;

        /// <summary>One frame: the key pressed, once every key is up after it; null while it waits.</summary>
        internal KeyChord? Tick()
        {
            if (!IsWaiting)
            {
                return null;
            }

            bool anyDown = false;
            IReadOnlyList<Key> keys = _keyboard.Keyboard;
            for (int index = 0; index < keys.Count; index++)
            {
                Key key = keys[index];
                bool down = _keyboard.IsKeyDown(key);
                anyDown |= down;
                if (_downBefore.Contains(key))
                {
                    if (!down)
                    {
                        _downBefore.Remove(key);
                    }

                    continue;
                }

                if (!_keyboard.IsKeyPressed(key))
                {
                    continue;
                }

                if (KeyReader.IsHeldWithAKey(key))
                {
                    _alone = key;
                }
                else
                {
                    _key = key;
                    _held = KeyReader.ModifiersOn(_keyboard);
                }
            }

            if (anyDown || (_key == null && _alone == null))
            {
                return null;
            }

            IsWaiting = false;
            return _key is Key chosen ? new KeyChord(chosen, _held) : new KeyChord(_alone!.Value);
        }
    }
}
