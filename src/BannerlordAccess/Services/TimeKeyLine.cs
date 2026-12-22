using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The log's line for a press of one of the game's time keys while a menu that waits is up
    /// (round 158). In a siege time stood still after an event, no key was said to have started
    /// it again, and the log did not say what a key did there. The line names whatever can keep
    /// one from working: the lock on the time mode, a wait that has not started, a game state
    /// that is switched off, and the layer that has the keyboard. What changed with the press is
    /// said with both, and what stayed once; the mode always with both, for that is the answer.
    /// </summary>
    internal static class TimeKeyLine
    {
        /// <param name="key">The key that went down, as it is said.</param>
        /// <param name="gameKey">What the game has it for, by its own name, such as "MapTimeStop".</param>
        /// <param name="before">The menu a frame before the press: in the frame of the press the game has acted already.</param>
        /// <param name="after">The menu a frame after it; null where none that waits is up by then.</param>
        /// <param name="keyboard">The layer that had the keyboard at the press.</param>
        /// <param name="isKeptForTheRow">The press was Space on a row, and the filter kept it from the game.</param>
        internal static string Of(string key, string gameKey, WaitMenuState before, WaitMenuState? after, string keyboard, bool isKeptForTheRow = false)
        {
            string mode = after is WaitMenuState then
                ? $"mode {before.TimeMode} -> {then.TimeMode}" + (then.MenuId == before.MenuId ? string.Empty : $" in menu '{then.MenuId}'")
                : $"mode {before.TimeMode}, and then no menu that waits";
            WaitMenuState now = after ?? before;
            string kept = isKeptForTheRow ? ", kept from the game for the row in focus" : string.Empty;
            return $"Time key {key} ({gameKey}) in menu '{before.MenuId}'{kept}: {mode}, "
                + $"time locked: {YesOrNo(before.IsTimeLocked, now.IsTimeLocked)}, waiting: {YesOrNo(before.IsWaiting, now.IsWaiting)}, "
                + $"game state off: {YesOrNo(before.IsGameStateOff, now.IsGameStateOff)}, keyboard with {keyboard}.";
        }

        private static string YesOrNo(bool before, bool now) => before == now ? YesOrNo(now) : $"{YesOrNo(before)} -> {YesOrNo(now)}";

        private static string YesOrNo(bool isSo) => isSo ? "yes" : "no";
    }
}
