using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The key that Windows repeats while it is held (round 149): the one that went down last.
    /// A key that was held before it repeats no more, also not once the newer one is up. A
    /// screen reader takes each repeat for a press and breaks off what it says (read from
    /// NVDA's source), so a line that comes by itself under such a key is not heard.
    ///
    /// It asks for every key once a frame. In a scene the game itself asks between four and
    /// five hundred such questions in a frame, and one takes 0.02 microseconds (measured in a
    /// session, the log's lines of the filter).
    /// </summary>
    internal sealed class RepeatingKey
    {
        private readonly IInputSource _keyboard;
        private Key _key;

        internal RepeatingKey(IInputSource keyboard)
        {
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
        }

        /// <summary>How long the key has been down, in seconds; null while none repeats.</summary>
        internal float? HeldFor { get; private set; }

        internal void Tick(float dt)
        {
            if (HeldFor != null)
            {
                HeldFor = _keyboard.IsKeyDown(_key) ? HeldFor + dt : null;
            }

            IReadOnlyList<Key> keys = _keyboard.Keyboard;
            for (int i = 0; i < keys.Count; i++)
            {
                if (_keyboard.IsKeyPressed(keys[i]))
                {
                    _key = keys[i];
                    HeldFor = 0f;
                }
            }
        }
    }
}
