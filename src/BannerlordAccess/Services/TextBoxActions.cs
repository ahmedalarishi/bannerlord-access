using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The keys of the game's text fields (round 150), which the mod reads to say what they did.
    /// Most are the game's own: a field moves its cursor by a letter, and by a word with Ctrl; it
    /// selects as the cursor moves with Shift, and selects all with Ctrl plus A
    /// (EditableTextWidget.HandleInput, read from the game's code, v1.5.7). Home and End are the
    /// mod's (round 151). Where a field has the keyboard, the screen behind gives way to them.
    /// </summary>
    internal static class TextBoxActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.TextBox);

        internal static readonly KeyAction ByLetter = Here.Game(
            "ByLetter", "Letter by letter", "Moves the cursor by a letter. The letter it lands on is said, or blank past the last.",
            KeyReads.WentDown, Key.Left, Key.Right);

        internal static readonly KeyAction ByWord = Here.Game(
            "ByWord", "Word by word", "Moves the cursor by a word. The word from there is said.",
            KeyReads.WentDown, Ctrl(Key.Left), Ctrl(Key.Right));

        /// <summary>
        /// The game's own Home and End move one letter first, and jump only right after an arrow
        /// or at more than about 66 frames a second (docs/KEYS.md). By the owner's answer to Q79
        /// (round 151) the mod puts the cursor at an end itself, and the game does not see these
        /// keys: they are asked for only while a field has the keyboard, so only then are they
        /// the mod's alone.
        /// </summary>
        internal static readonly KeyAction ToAnEnd = Here.Mod(
            "ToAnEnd", "To the start or the end", "Puts the cursor at the start, or past the last letter. The letter there is said, or blank.",
            TakenIn(KeyMode.Always, Key.Home), TakenIn(KeyMode.Always, Key.End));

        internal static readonly KeyAction Select = Here.Game(
            "Select", "Select", "Selects as the cursor moves, by a letter, or by a word with Ctrl. What comes into the selection or goes out of it is said.",
            KeyReads.WentDown, Shift(Key.Left), Shift(Key.Right), CtrlShift(Key.Left), CtrlShift(Key.Right));

        /// <summary>Home and End with Shift, as <see cref="ToAnEnd"/> without (round 151).</summary>
        internal static readonly KeyAction SelectToAnEnd = Here.Mod(
            "SelectToAnEnd", "Select to the start or the end", "Selects from the cursor to the start, or to the end. What comes into the selection or goes out of it is said.",
            TakenIn(KeyMode.Always, Shift(Key.Home)), TakenIn(KeyMode.Always, Shift(Key.End)));

        internal static readonly KeyAction SelectAll = Here.Game(
            "SelectAll", "Select all", "Selects the whole text, and says it.", KeyReads.WentDown, Ctrl(Key.A));

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}
