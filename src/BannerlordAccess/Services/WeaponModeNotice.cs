using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A weapon's mode (round 96, the user's ask: say what the mode keys did). Some
    /// weapons can be used in a second way, which X switches, and a short press of U
    /// (the game's ToggleWeaponMode and EquipmentSwitch keys; both end in the same
    /// ToggleAlternativeWeapon request, decompile-verified v1.5.7): a javelin thrown or
    /// held as a spear, a long sword in one hand or two. The game shows the switch as a
    /// change of grip and writes nothing. This class holds the two decisions, free of
    /// any game type: what to say the moment the key is pressed, and when a look at the
    /// weapon in hand shows that its mode changed.
    /// </summary>
    public sealed class WeaponModeNotice
    {
        public const string NoWeapon = "No weapon in hand.";

        public const string NoOtherMode = "No other mode.";

        private bool _hasWeapon;
        private int _slot;
        private object? _item;
        private int _mode;

        /// <summary>
        /// The mode key was pressed. Empty hands and a weapon with a single way to use it
        /// are answered at once; with another mode to go to nothing is said here, because
        /// the change speaks for itself when the game makes it (<see cref="Observe"/>).
        /// </summary>
        public static string? OnKeyPressed(bool hasWeapon, int modeCount)
        {
            if (!hasWeapon)
            {
                return NoWeapon;
            }

            return modeCount <= 1 ? NoOtherMode : null;
        }

        /// <summary>
        /// One look at the weapon in hand: its slot, its item, and which of the item's
        /// modes is active. Returns the line for a mode change of the same weapon since
        /// the last look. Another weapon coming to hand (another slot or item) is a wield
        /// change, announced on its own, and starts the comparison afresh. The mode's
        /// name is asked for only when there is a change to speak.
        /// </summary>
        public string? Observe(bool hasWeapon, int slot, object? item, int mode, Func<string?> modeName)
        {
            bool sameWeapon = hasWeapon && _hasWeapon && slot == _slot && ReferenceEquals(item, _item);
            bool changed = sameWeapon && mode != _mode;
            _hasWeapon = hasWeapon;
            _slot = slot;
            _item = item;
            _mode = mode;
            return changed ? Changed(modeName()) : null;
        }

        /// <summary>
        /// The player controls another body (a new round in the arena): its weapon is not
        /// the last one's, whatever slot and item they share.
        /// </summary>
        public void Forget()
        {
            _hasWeapon = false;
            _item = null;
        }

        /// <summary>"Two Handed Sword mode."; a mode the game has no name for is still announced.</summary>
        public static string Changed(string? modeName)
        {
            return string.IsNullOrWhiteSpace(modeName) ? "Weapon mode changed." : $"{modeName!.Trim()} mode.";
        }
    }
}
