using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The options screen's keys. Ctrl plus F11 opens and closes it: the user's choice
    /// in round 111 (it was Shift plus F11 in round 110). F11 alone is the sound check
    /// and Ctrl plus Shift plus F11 the hearing quiz; the game binds F11 for multiplayer
    /// polls only, and its keys take no notice of Shift or Ctrl.
    ///
    /// Escape closes it too. Both keys close it as the key comes UP. While the screen is
    /// open the game has no keys. If the screen closed as a key went down, the game would
    /// have the keyboard back before that key came up, and the game reads Escape on its
    /// release: its pause menu would open (round 96 found this for Enter and the event
    /// log). A key that went down before the screen was open does not close it either.
    ///
    /// The screen's own Close row follows the same rule: it asks, and the screen closes
    /// once Space and Enter are up.
    ///
    /// While a dialog of the game is over the screen, the keys are the dialog's: neither
    /// key closes the screen underneath it.
    /// </summary>
    internal sealed class ModOptionsHotkeys
    {
        private readonly IInputSource _input;
        private readonly ModOptionsScreen _screen;
        private bool _escapeWentDownHere;
        private bool _ownKeyWentDownHere;

        public ModOptionsHotkeys(IInputSource input, ModOptionsScreen screen)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _screen = screen ?? throw new ArgumentNullException(nameof(screen));
        }

        public void Tick()
        {
            bool shift = _input.IsKeyDown(Key.LeftShift) || _input.IsKeyDown(Key.RightShift);
            bool control = _input.IsKeyDown(Key.LeftControl) || _input.IsKeyDown(Key.RightControl);
            bool ownKeyPressed = _input.IsKeyPressed(Key.F11) && control && !shift;
            if (!_screen.IsOpen)
            {
                _escapeWentDownHere = false;
                _ownKeyWentDownHere = false;
                if (ownKeyPressed)
                {
                    _screen.Toggle();
                }

                return;
            }

            if (!_screen.HasKeyboard)
            {
                // A dialog of the game is over the screen: these presses are the dialog's.
                _escapeWentDownHere = false;
                _ownKeyWentDownHere = false;
                return;
            }

            if (_screen.CloseAsked)
            {
                if (!_input.IsKeyDown(Key.Space) && !_input.IsKeyDown(Key.Enter) && !_input.IsKeyDown(Key.NumpadEnter))
                {
                    _screen.Close();
                }

                return;
            }

            if (ownKeyPressed)
            {
                _ownKeyWentDownHere = true;
            }
            else if (_input.IsKeyReleased(Key.F11) && _ownKeyWentDownHere)
            {
                _ownKeyWentDownHere = false;
                _screen.Close();
                return;
            }

            if (_input.IsKeyPressed(Key.Escape))
            {
                _escapeWentDownHere = true;
            }
            else if (_input.IsKeyReleased(Key.Escape) && _escapeWentDownHere)
            {
                _escapeWentDownHere = false;
                _screen.Close();
            }
        }
    }
}
