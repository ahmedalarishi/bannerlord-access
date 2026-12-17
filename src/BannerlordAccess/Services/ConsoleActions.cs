using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key in the mod's console (round 149). The keys are those of
    /// the engine's own window (read from its native code, v1.5.7): Enter runs, Tab completes,
    /// and with nothing typed Up and Down go through the commands from before. That window also
    /// shows a list of what fits, which Up and Down choose in; here Tab goes through it.
    /// Whatever else is pressed is typed into the game's field, or moves the cursor in it.
    /// </summary>
    internal static class ConsoleActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Console);

        /// <summary>These act as they go down, and go on while they are held.</summary>
        private const KeyReads AndGoesOn = KeyReads.WentDown | KeyReads.Held;

        /// <summary>It acts as the key comes up. A command can close the console, and the key would then come up in the game, which reads it.</summary>
        internal static readonly KeyAction Run = Here.Mod(
            "Run", "Run the command", "Runs the command that is typed, and reads its answer. On a group of commands it goes into the group.",
            KeyReads.WentDown | KeyReads.CameUp, Key.Enter, Key.NumpadEnter);

        internal static readonly KeyAction Complete = Here.Mod(
            "Complete", "Complete the command", "Completes what is typed to the next group or command that fits it.", AndGoesOn, Key.Tab);

        internal static readonly KeyAction CompleteBack = Here.Mod(
            "CompleteBack", "The completion before", "Goes back to the one before among what fits the typed text.",
            AndGoesOn, Shift(Key.Tab));

        internal static readonly KeyAction EarlierCommand = Here.Mod(
            "EarlierCommand", "Earlier command", "Brings back the command that was run before.", AndGoesOn, Key.Up);

        internal static readonly KeyAction LaterCommand = Here.Mod(
            "LaterCommand", "Later command", "Goes on to the command that was run after it, and last to the line being typed.", AndGoesOn, Key.Down);

        internal static readonly KeyAction NextLine = Here.Mod(
            "NextLine", "Next line of the answers", "Reads the next line of the answers.", AndGoesOn, Key.PageDown);

        internal static readonly KeyAction PreviousLine = Here.Mod(
            "PreviousLine", "Previous line of the answers", "Reads the line before, and on to the answers from before.", AndGoesOn, Key.PageUp);

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}
