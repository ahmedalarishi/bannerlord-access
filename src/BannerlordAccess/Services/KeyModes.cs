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
        /// <summary>Whether each mode is on, by its number. A mode that comes and goes needs no line in here.</summary>
        private readonly bool[] _isOn = new bool[Enum.GetValues(typeof(KeyMode)).Length];

        /// <summary>Whether the modes hold at all, and if not, why.</summary>
        internal KeyModeUse Use { get; set; } = KeyModeUse.SwitchedOff;

        /// <summary>
        /// Whether a player types now: a text field of the game, the console or the
        /// encyclopedia's search has the keyboard. A key a player chose without Ctrl rests then,
        /// and is not taken, so that it is typed (round 153). A key of the catalog's own is left
        /// to its table, which knows what typing means there.
        /// </summary>
        internal bool IsTyping { get; set; }

        /// <summary>
        /// Whether a player is choosing a key on the Controls tab (round 153), or answers a question
        /// on a screen of the mod's own: every chord rests and none is taken, so that the key they
        /// press is the choice and nothing else. Who asks for a key gives the keys back as it stops
        /// asking, whatever way it stops.
        /// </summary>
        internal bool IsChoosingAKey { get; set; }

        /// <summary>Switches a mode on or off.</summary>
        internal void Set(KeyMode mode, bool on)
        {
            if (mode == KeyMode.Always)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "A key that is always the mod's has no mode to switch.");
            }

            _isOn[(int)mode] = on;
        }

        /// <summary>Whether the chord acts now: all do but one that rests outside its mode.</summary>
        internal bool IsLive(KeyChord chord) =>
            !IsChoosingAKey && !RestsWhileTyping(chord) && (Use != KeyModeUse.InUse || !chord.RestsOutsideItsMode || IsOn(chord.Mode));

        /// <summary>Whether the chord's key is the mod's alone now, so that the game is not to see its presses.</summary>
        internal bool IsTaken(KeyChord chord) =>
            !IsChoosingAKey && Use == KeyModeUse.InUse && chord.Mode != null && IsOn(chord.Mode) && !RestsWhileTyping(chord);

        private bool RestsWhileTyping(KeyChord chord) => IsTyping && chord.IsChosen && (chord.Modifiers & KeyModifiers.Ctrl) == 0;

        private bool IsOn(KeyMode? mode) => mode is KeyMode named && (named == KeyMode.Always || _isOn[(int)named]);
    }

    /// <summary>The modes a chord can name: in them its key is the mod's alone.</summary>
    internal enum KeyMode
    {
        /// <summary>No mode that comes and goes: the key is the mod's alone wherever its action is live.</summary>
        Always,

        /// <summary>The combat mode, for the keys of a fight.</summary>
        Combat,

        /// <summary>
        /// On while a screen is up that takes keys of every screen from the game, as its
        /// declaration says (ScreenDescriptor.TakesScreenKeys): the deployment screen's Enter
        /// (round 150), and Enter on the panel beside a menu (round 158).
        /// </summary>
        Screen,

        /// <summary>
        /// On while a row of a menu that waits, or of the panel beside it, has the focus (round
        /// 158, the owner's choice): Space only chooses the row there. The game has it for its
        /// time key, and would stop time or run it with the same press.
        /// </summary>
        WaitRow,
    }

    /// <summary>
    /// The words of the modes where a player meets them (round 153): a mode's own keys stand
    /// under its heading on the Controls tab, as a place's keys under the place's. A mode that a
    /// key can act in alone has its heading here.
    /// </summary>
    internal static class KeyModeNames
    {
        internal static string Heading(KeyMode mode) => mode switch
        {
            KeyMode.Combat => "In the combat mode",
            KeyMode.Screen => "On a screen that takes the keys",
            KeyMode.WaitRow => "On a row of a menu that waits",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "A key that is always the mod's acts in no mode alone."),
        };
    }

    /// <summary>Whether the modes hold, and if not, why.</summary>
    internal enum KeyModeUse
    {
        /// <summary>The player switched them off, by a line of settings.txt.</summary>
        SwitchedOff,

        /// <summary>No key can be kept from the game: the filter in front of its keyboard is not in place.</summary>
        NotAvailable,

        InUse,
    }
}
