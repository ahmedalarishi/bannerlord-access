using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The keys of the game's text fields (round 150), which the mod reads to say what they did.
    /// They are the game's own: a field moves its cursor by a letter, by a word with Ctrl, and
    /// toward the start or the end with Home and End; it selects as the cursor moves with Shift,
    /// and selects all with Ctrl plus A (EditableTextWidget.HandleInput, read from the game's
    /// code, v1.5.7). Where a field has the keyboard, the screen behind gives way to them.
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

        internal static readonly KeyAction ToAnEnd = Here.Game(
            "ToAnEnd", "Toward the start or the end", "Moves the cursor toward the start or the end. The letter where it lands is said.",
            KeyReads.WentDown, Key.Home, Key.End);

        internal static readonly KeyAction Select = Here.Game(
            "Select", "Select", "Selects as the cursor moves, by a letter, by a word with Ctrl, or toward an end. What comes into the selection or goes out of it is said.",
            KeyReads.WentDown, Shift(Key.Left), Shift(Key.Right), CtrlShift(Key.Left), CtrlShift(Key.Right), Shift(Key.Home), Shift(Key.End));

        internal static readonly KeyAction SelectAll = Here.Game(
            "SelectAll", "Select all", "Selects the whole text, and says it.", KeyReads.WentDown, Ctrl(Key.A));

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}
