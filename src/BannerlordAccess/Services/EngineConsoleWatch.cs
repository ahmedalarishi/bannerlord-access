using System;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Notices the console's key and keeps the engine's own window out of the way (round 149,
    /// the owner's report: the key brought it up, nothing spoke, and only a click got rid of
    /// it). The engine hides its key from the game, and nothing says whether its window is
    /// open. But the window hides every key while it has the focus. So the watch compares
    /// what is down for Windows with what the game is let see.
    ///
    /// One frame does not tell: the engine hides all keys in the frame of its key, it can hear
    /// of a key a frame after Windows, and the window can take the keys a frame after it came
    /// up. Should the window be switched by mistake, the next keys show it and it is switched
    /// back.
    ///
    /// Only a press of its key opens the window. Keys hidden from the mod's console without
    /// one were taken by something over the game, as a screen reader keeps its own commands
    /// from it: the window is left alone then, and the keys are named in the log (round 150,
    /// the owner's log, where such keys made the watch switch the window twice).
    /// </summary>
    internal sealed class EngineConsoleWatch
    {
        private enum KeysInSight
        {
            NoneIsDown,
            Hidden,
            Shown,
        }

        /// <summary>For how many frames the keys have to be hidden, or in sight, before it counts.</summary>
        internal const int FramesToBeSure = 5;

        /// <summary>How often the window is switched without a key coming into sight. An even number leaves it as it was.</summary>
        internal const int SwitchesInVain = 2;

        /// <summary>No sign of an open window: with its sticky keys Windows holds them down by itself, and the engine knows nothing of that.</summary>
        private static readonly Key[] Modifiers =
        {
            Key.LeftShift, Key.RightShift, Key.LeftControl, Key.RightControl, Key.LeftAlt, Key.RightAlt,
        };

        private readonly IEngineConsole _console;
        private readonly IInputSource _keyboard;
        private readonly LogService _log;
        private bool _tildeWasDown;

        /// <summary>The key went down, and it is not settled yet whether that opened the window or shut it.</summary>
        private bool _pressed;

        /// <summary>The window may be open: the keys are looked at until they were in sight.</summary>
        private bool _inDoubt;

        /// <summary>The watch has just begun, or the game has come to the front: a key that is still down was pressed before.</summary>
        private bool _awaitsEmptyHands = true;

        /// <summary>The frames with hidden keys since one was in sight, and those with keys in sight since one was hidden. A frame without a key changes neither.</summary>
        private int _hidden;
        private int _shown;

        /// <summary>How often the window was switched since a key was in sight.</summary>
        private int _switched;

        /// <param name="console">The engine's window, and what is down for Windows.</param>
        /// <param name="keyboard">The keyboard as the engine lets the game see it, beneath the mod's own filter.</param>
        /// <param name="log">Where a press of the key is noted.</param>
        internal EngineConsoleWatch(IEngineConsole console, IInputSource keyboard, LogService log)
        {
            _console = console ?? throw new ArgumentNullException(nameof(console));
            _keyboard = keyboard ?? throw new ArgumentNullException(nameof(keyboard));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Whether the mod's console takes the place of the engine's window: an option.</summary>
        internal bool IsWanted { get; set; }

        /// <summary>Whether the left Alt is held: what is pressed with it is the console's key, or Windows' own, such as Alt plus Tab.</summary>
        internal bool IsAltHeld { get; private set; }

        /// <summary>One frame.</summary>
        /// <param name="ownIsUp">Whether the mod's own console is up: keys hidden from it without a press of the key are named in the log.</param>
        /// <returns>Whether the player pressed the console's key. The engine's window is out of the way by then.</returns>
        internal bool Tick(bool ownIsUp)
        {
            IsAltHeld = false;
            if (!IsWanted || !_console.IsTheGameInFront)
            {
                _awaitsEmptyHands = true;
                _pressed = false;
                return false;
            }

            if (_awaitsEmptyHands)
            {
                if (LookAtTheKeys() != KeysInSight.NoneIsDown)
                {
                    return false;
                }

                _awaitsEmptyHands = false;
                _tildeWasDown = false;
            }

            // Both are asked in every frame. A question that is left out gets a yes later on for
            // a key that was tapped in between.
            IsAltHeld = _console.IsDownForWindows(Key.LeftAlt);
            bool tildeIsDown = _console.IsDownForWindows(Key.Tilde);
            if (IsAltHeld && tildeIsDown && !_tildeWasDown)
            {
                _pressed = true;
                _inDoubt = true;
                _hidden = 0;
                _shown = 0;
                _switched = 0;
            }

            _tildeWasDown = tildeIsDown;
            if (_inDoubt)
            {
                return SettleIt(LookAtTheKeys());
            }

            if (ownIsUp)
            {
                NameTheKeysTakenWithoutAPress(LookAtTheKeys());
            }

            return false;
        }

        /// <summary>What the game is let see of the keys that are down. Every key is asked about, or Windows would keep its yes for a later look.</summary>
        private KeysInSight LookAtTheKeys()
        {
            bool isOneDown = false;
            bool isOneShown = false;
            foreach (Key key in _keyboard.Keyboard)
            {
                isOneDown |= _console.IsDownForWindows(key) && !Modifiers.Contains(key);
                isOneShown |= _keyboard.IsKeyDown(key);
            }

            return isOneShown ? KeysInSight.Shown : isOneDown ? KeysInSight.Hidden : KeysInSight.NoneIsDown;
        }

        /// <summary>The keys that are down for Windows and hidden from the game, by their names in the mod. Every key is asked about, as in <see cref="LookAtTheKeys"/>.</summary>
        private string HiddenKeys()
        {
            string names = string.Join(", ", _keyboard.Keyboard
                .Where(key => _console.IsDownForWindows(key) && !Modifiers.Contains(key) && !_keyboard.IsKeyDown(key))
                .Select(key => key.ToString()));
            return names.Length > 0 ? names : "none by the time they were named";
        }

        /// <summary>Counts the frames with hidden keys as <see cref="SettleIt"/> does, and names the keys once they were hidden for long enough to count.</summary>
        private void NameTheKeysTakenWithoutAPress(KeysInSight sight)
        {
            if (sight == KeysInSight.Shown)
            {
                _hidden = 0;
            }
            else if (sight == KeysInSight.Hidden && ++_hidden == FramesToBeSure)
            {
                _log.DebugOnce("The keys were hidden from the game, with no press of the console's key: " + HiddenKeys() + ". The engine's window is left alone.");
            }
        }

        /// <summary>Shuts the window once it is sure that it is open. True where that settles what a press of the key did.</summary>
        private bool SettleIt(KeysInSight sight)
        {
            if (sight == KeysInSight.Hidden)
            {
                _hidden++;
                _shown = 0;
            }
            else if (sight == KeysInSight.Shown)
            {
                _shown++;
                _hidden = 0;
            }

            bool isOpen = _hidden >= FramesToBeSure;
            bool isShut = _shown >= FramesToBeSure;
            string hiddenKeys = string.Empty;
            if (_pressed && sight == KeysInSight.NoneIsDown)
            {
                // Let go before it was sure. The press opens the window, unless the keys came
                // into sight and stayed there.
                isShut = _shown > 1;
                isOpen = !isShut;
            }

            if (isShut)
            {
                _switched = 0;
                _inDoubt = false;
            }
            else if (isOpen)
            {
                _hidden = 0;
                if (!_pressed && _switched >= SwitchesInVain)
                {
                    LeaveItAlone();
                    return false;
                }

                hiddenKeys = _pressed ? string.Empty : HiddenKeys();
                _switched++;
                _inDoubt = true;
                _console.SwitchTheWindow();
            }
            else
            {
                return false;
            }

            bool itsKeyDidIt = _pressed;
            _pressed = false;
            if (itsKeyDidIt)
            {
                _log.Info("The console's key was pressed. " + (isOpen
                    ? "The engine's own window came up and is shut again."
                    : "It shut the engine's own window."));
            }
            else if (isOpen)
            {
                _log.Info("The keys were hidden from the game: " + hiddenKeys + ". The engine's console window was open and is shut again.");
            }

            return itsKeyDidIt;
        }

        /// <summary>The keys stay hidden whether the window is open or shut: something else takes them, and to switch the window helps nobody.</summary>
        private void LeaveItAlone()
        {
            if (_switched == SwitchesInVain)
            {
                _switched++;
                _log.Warn("The keys stay hidden from the game, whether the engine's console window is open or shut. It is left alone until the game sees a key.");
            }
        }
    }
}
