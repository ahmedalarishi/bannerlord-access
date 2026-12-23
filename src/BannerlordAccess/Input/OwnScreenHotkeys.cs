using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The keys of a screen of the mod's own that has the keyboard to itself, such as the options
    /// screen. The one that opens the screen closes it too, and so does the back key. Each closes
    /// it as the key comes UP. While the screen is open the game has no keys. If the screen closed
    /// as a key went down, the game would have the keyboard back before that key came up, and the
    /// game reads Escape on its release: its pause menu would open (round 96 found this for Enter
    /// and the event log). A key that went down before the screen was open does not close it either.
    ///
    /// A row of the screen's own that closes it follows the same rule: it asks, and the screen
    /// closes once the keys that press a row are up, Space, Enter and Left.
    ///
    /// The options open anywhere. The map's notices (round 158), and in an army the short list of
    /// these and the army's panel (round 160), open by their key on the open map alone, where it is
    /// no other key's, and under a menu by the screens' own table. A siege's engines (round 163)
    /// open from a row of the siege's menu and have no key at all.
    ///
    /// While a dialog of the game is over the screen, the keys are the dialog's: neither
    /// key closes the screen underneath it.
    /// </summary>
    internal sealed class OwnScreenHotkeys
    {
        private readonly KeyReader _keys;
        private readonly OwnScreen _screen;
        private readonly KeyAction? _ownKey;
        private readonly Func<bool>? _opensHere;

        /// <summary>The keys that press a row, with Shift and Ctrl beside them as they come: a row that asks for the close waits for each.</summary>
        private static readonly KeyAction[] PressARow =
        {
            ScreenActions.Activate, ScreenActions.Confirm, ScreenActions.StepBack, ScreenActions.BigStepBack, ScreenActions.BiggestStepBack,
        };

        /// <summary>The keys that close it, each with whether it went down on the open screen.</summary>
        private readonly KeyAction[] _closers;
        private readonly bool[] _wentDownHere;

        /// <summary>Whether the table has seen the screen open. What opened it from elsewhere did so with a key that is still down.</summary>
        private bool _knowsItIsOpen;

        /// <param name="ownKey">The action that opens the screen, and closes it. Null for a screen that a row opens: the back key alone closes that one.</param>
        /// <param name="opensHere">
        /// Whether that key opens the screen where the player is: elsewhere it is not even asked.
        /// Left out, it opens it everywhere.
        /// </param>
        /// <param name="alsoCloses">A further key that closes it, for a screen that another table opens with that key.</param>
        internal OwnScreenHotkeys(
            KeyReader keys, OwnScreen screen, KeyAction? ownKey = null, Func<bool>? opensHere = null, KeyAction? alsoCloses = null)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _screen = screen ?? throw new ArgumentNullException(nameof(screen));
            _ownKey = ownKey;
            _opensHere = opensHere;
            _closers = new[] { ownKey, ScreenActions.Back, alsoCloses }.OfType<KeyAction>().ToArray();
            _wentDownHere = new bool[_closers.Length];
        }

        /// <summary>For a key of the map's: it opens its screen on the campaign map, while no other screen is over it, or the player turned to the map from one (round 158).</summary>
        /// <param name="reach">How far the map's keys reach under the screens on top.</param>
        internal static Func<bool> OnTheOpenMap(IGameLocation location, Func<MapKeysReach> reach) =>
            () => location.IsOnCampaignMap && reach().IsAtTheMap();

        public void Tick()
        {
            if (!_screen.IsOpen)
            {
                Forget();
                if (_ownKey != null && (_opensHere == null || _opensHere()) && _keys.WentDown(_ownKey))
                {
                    _screen.Toggle();
                }

                _knowsItIsOpen = _screen.IsOpen;
                return;
            }

            if (!_knowsItIsOpen)
            {
                _knowsItIsOpen = true;
                return;
            }

            if (!_screen.HasKeyboard)
            {
                // A dialog of the game is over the screen: these presses are the dialog's.
                Forget();
                return;
            }

            if (_screen.CloseAsked)
            {
                if (!PressARow.Any(_keys.IsHeld))
                {
                    _screen.CloseAsAsked();
                }

                return;
            }

            for (int key = 0; key < _closers.Length && _screen.IsOpen; key++)
            {
                if (_keys.WentDown(_closers[key]))
                {
                    _wentDownHere[key] = true;
                }
                else if (_keys.CameUp(_closers[key]) && _wentDownHere[key])
                {
                    _screen.Close();
                }
            }
        }

        private void Forget() => Array.Clear(_wentDownHere, 0, _wentDownHere.Length);
    }
}
