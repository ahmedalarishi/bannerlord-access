using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Which modes are on now, and what that makes of a chord of the catalog (round 148, stage
    /// five of docs/INPUT-SYSTEM.md): whether it acts, and whether its key is the mod's alone.
    ///
    /// A mode is declared by the chords that name it, as in Services/SceneActions: no list of
    /// its keys stands anywhere else. While the modes are not in use, because the player
    /// switched them off or because no key can be kept from the game, every chord acts and no
    /// key is taken, as before there were any.
    /// </summary>
    internal sealed class KeyModes
    {
        private bool _combat;

        /// <summary>Whether the modes hold at all, and if not, why.</summary>
        internal KeyModeUse Use { get; set; } = KeyModeUse.SwitchedOff;

        /// <summary>Switches a mode on or off.</summary>
        internal void Set(KeyMode mode, bool on)
        {
            if (mode != KeyMode.Combat)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "Only the combat mode can be switched.");
            }

            _combat = on;
        }

        /// <summary>Whether the chord acts now: all do but one that rests outside its mode.</summary>
        internal bool IsLive(KeyChord chord) => Use != KeyModeUse.InUse || !chord.RestsOutsideItsMode || IsOn(chord.Mode);

        /// <summary>Whether the chord's key is the mod's alone now, so that the game is not to see its presses.</summary>
        internal bool IsTaken(KeyChord chord) => Use == KeyModeUse.InUse && chord.Mode != null && IsOn(chord.Mode);

        private bool IsOn(KeyMode? mode) => mode == KeyMode.Always || _combat;
    }

    /// <summary>The modes a chord can name: in them its key is the mod's alone.</summary>
    internal enum KeyMode
    {
        /// <summary>No mode that comes and goes: the key is the mod's alone wherever its action is live.</summary>
        Always,

        /// <summary>The combat mode, for the keys of a fight.</summary>
        Combat,
    }

    /// <summary>Whether the modes hold, and if not, why.</summary>
    internal enum KeyModeUse
    {
        /// <summary>The player switched them off on the options screen.</summary>
        SwitchedOff,

        /// <summary>No key can be kept from the game: the filter in front of its keyboard is not in place.</summary>
        NotAvailable,

        InUse,
    }
}
