using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The keys of a screen of the mod's own that has the keyboard to itself, such as the options
    /// screen. The one that opens the screen closes it too, and so does the back key. Both close
    /// it as the key comes UP. While the screen is open the game has no keys. If the screen closed
    /// as a key went down, the game would have the keyboard back before that key came up, and the
    /// game reads Escape on its release: its pause menu would open (round 96 found this for Enter
    /// and the event log). A key that went down before the screen was open does not close it either.
    ///
    /// A row of the screen's own that closes it follows the same rule: it asks, and the screen
    /// closes once Space and Enter are up.
    ///
    /// While a dialog of the game is over the screen, the keys are the dialog's: neither
    /// key closes the screen underneath it.
    /// </summary>
    internal sealed class OwnScreenHotkeys
    {
        private readonly KeyReader _keys;
        private readonly OwnScreen _screen;
        private readonly KeyAction _ownKey;
        private bool _backWentDownHere;
        private bool _ownKeyWentDownHere;

        /// <param name="ownKey">The action that opens the screen, and closes it.</param>
        internal OwnScreenHotkeys(KeyReader keys, OwnScreen screen, KeyAction ownKey)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _screen = screen ?? throw new ArgumentNullException(nameof(screen));
            _ownKey = ownKey ?? throw new ArgumentNullException(nameof(ownKey));
        }

        public void Tick()
        {
            bool ownKeyPressed = _keys.WentDown(_ownKey);
            if (!_screen.IsOpen)
            {
                _backWentDownHere = false;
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
                _backWentDownHere = false;
                _ownKeyWentDownHere = false;
                return;
            }

            if (_screen.CloseAsked)
            {
                if (!_keys.IsHeld(ScreenActions.Activate) && !_keys.IsHeld(ScreenActions.Confirm))
                {
                    _screen.Close();
                }

                return;
            }

            if (ownKeyPressed)
            {
                _ownKeyWentDownHere = true;
            }
            else if (_keys.CameUp(_ownKey) && _ownKeyWentDownHere)
            {
                _ownKeyWentDownHere = false;
                _screen.Close();
                return;
            }

            if (_keys.WentDown(ScreenActions.Back))
            {
                _backWentDownHere = true;
            }
            else if (_keys.CameUp(ScreenActions.Back) && _backWentDownHere)
            {
                _backWentDownHere = false;
                _screen.Close();
            }
        }
    }
}
