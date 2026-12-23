using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A key with the modifiers that have to be held for it (round 146). It is met by its
    /// modifiers, whatever else is held: M acts with Shift down as it does alone, unless
    /// another action has Shift plus M. An exact chord wants nothing else held; F11 is one,
    /// the sound check's, so that Shift plus F11 stays nobody's.
    ///
    /// A chord can name a mode (round 148). While that mode is on, its key is the mod's alone:
    /// the game does not see the press. <see cref="KeyModes"/> knows which modes are on.
    /// </summary>
    internal readonly struct KeyChord
    {
        internal KeyChord(
            Key key, KeyModifiers modifiers = KeyModifiers.None, bool isExact = false, KeyMode? mode = null, bool restsOutsideItsMode = false,
            bool isChosen = false, GameKeyId? gameKey = null)
        {
            Key = key;
            Modifiers = modifiers;
            IsExact = isExact;
            Mode = mode;
            RestsOutsideItsMode = restsOutsideItsMode;
            IsChosen = isChosen;
            GameKey = gameKey;
        }

        internal Key Key { get; }

        internal KeyModifiers Modifiers { get; }

        internal bool IsExact { get; }

        /// <summary>The mode in which the key is the mod's alone; none for a key that the mod and the game always both see.</summary>
        internal KeyMode? Mode { get; }

        /// <summary>Whether the chord does nothing while its mode is off: the key is then the game's alone.</summary>
        internal bool RestsOutsideItsMode { get; }

        /// <summary>Whether a player chose it (round 153), in place of a key the action starts with.</summary>
        internal bool IsChosen { get; }

        /// <summary>
        /// The key of the game's that the chord stands for, on an action of the game's (round
        /// 153): its key is the one the game binds to it now, and this one where the game
        /// cannot be read. None for a key of the mod's.
        /// </summary>
        internal GameKeyId? GameKey { get; }

        /// <summary>The chord as it is said, its key as the player's keyboard has it: "Ctrl plus Shift plus F11".</summary>
        internal string Spoken => Joined(" plus ", KeyNames.Of(Key));

        /// <summary>The chord as it is said, with its key said so: a key of the game's by the game's words (round 156).</summary>
        internal string SpokenAs(string key) => Joined(" plus ", key);

        // The catalog's short ways to write one: a key by itself is a chord, and the others
        // read as "Shift(Key.M)".
        public static implicit operator KeyChord(Key key) => new KeyChord(key);

        internal static KeyChord Shift(Key key) => new KeyChord(key, KeyModifiers.Shift);

        internal static KeyChord Ctrl(Key key) => new KeyChord(key, KeyModifiers.Ctrl);

        internal static KeyChord CtrlShift(Key key) => new KeyChord(key, KeyModifiers.Ctrl | KeyModifiers.Shift);

        /// <summary>The key with nothing else held.</summary>
        internal static KeyChord Only(Key key) => new KeyChord(key, KeyModifiers.None, isExact: true);

        /// <summary>A key of the game's, on the key it starts with: the game's own keys take no notice of what is held.</summary>
        internal static KeyChord OfTheGame(GameKeyId gameKey) => new KeyChord(
            gameKey.AtStart ?? throw new ArgumentException($"{gameKey} starts on a key the mod has no name for.", nameof(gameKey)),
            gameKey: gameKey);

        /// <summary>The same chord on another key: a key of the game's where the game binds another.</summary>
        internal KeyChord On(Key key) => new KeyChord(key, Modifiers, IsExact, Mode, RestsOutsideItsMode, IsChosen, GameKey);

        /// <summary>The chord as the mod's alone while the mode is on. It acts while the mode is off too, beside the game.</summary>
        internal static KeyChord TakenIn(KeyMode mode, KeyChord chord) => new KeyChord(chord.Key, chord.Modifiers, chord.IsExact, mode, isChosen: chord.IsChosen);

        /// <summary>The chord as the mod's alone while the mode is on, and as nothing of the mod's while it is off.</summary>
        internal static KeyChord OnlyIn(KeyMode mode, KeyChord chord) =>
            new KeyChord(chord.Key, chord.Modifiers, chord.IsExact, mode, restsOutsideItsMode: true, isChosen: chord.IsChosen);

        internal bool IsMetBy(KeyModifiers held) => (held & Modifiers) == Modifiers && (!IsExact || held == Modifiers);

        /// <summary>
        /// Whether this chord acts where both are met: the one with the most modifiers, and of
        /// as many the one with Ctrl. The values of <see cref="KeyModifiers"/> say both.
        /// </summary>
        internal bool GoesBefore(KeyChord other) => Modifiers > other.Modifiers;

        /// <summary>The chord as it is written down: "Ctrl+Shift+F11", with the key's own name in <see cref="Abstractions.Key"/>.</summary>
        public override string ToString() => Joined("+", Key.ToString());

        private string Joined(string between, string key)
        {
            string ctrl = (Modifiers & KeyModifiers.Ctrl) != 0 ? nameof(KeyModifiers.Ctrl) + between : string.Empty;
            string shift = (Modifiers & KeyModifiers.Shift) != 0 ? nameof(KeyModifiers.Shift) + between : string.Empty;
            return ctrl + shift + key;
        }
    }

    /// <summary>
    /// The keys that are held with another. Their values are their rank: both go before Ctrl,
    /// and Ctrl before Shift. A third one would break that; then the count has to come first.
    /// </summary>
    [Flags]
    internal enum KeyModifiers
    {
        None = 0,
        Shift = 1,
        Ctrl = 2,
    }
}
