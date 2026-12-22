using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What is said of a story notice's keys (round 159): how its buttons are reached and pressed,
    /// what takes the player on from it, and why a press did nothing. The buttons' names are the
    /// game's.
    /// </summary>
    internal static class StoryNoticeWords
    {
        /// <summary>The way on from a notice that has no button to press, or none any more.</summary>
        internal const string EnterClosesIt = "Enter closes it.";

        /// <summary>The same, as the last sentence of the notice itself.</summary>
        internal const string PressEnterToContinue = "Press Enter to continue.";

        /// <summary>The game is still making the notice's picture, and a press would fail in it.</summary>
        internal const string NotReadyYet = "The notice is not ready yet.";

        /// <summary>The way on from a notice that waits for one of these buttons.</summary>
        internal static string WayTo(IReadOnlyList<string> buttons) => buttons.Count == 1
            ? $"Enter presses {buttons[0]}."
            : $"Down goes to {string.Join(", then to ", buttons)}.";

        /// <summary>All of the keys to these buttons, as the last sentences of the notice itself.</summary>
        /// <param name="escapes">The button that Escape presses; null where it presses none.</param>
        internal static IEnumerable<string> KeysTo(IReadOnlyList<string> buttons, string? escapes)
        {
            yield return WayTo(buttons);
            if (buttons.Count > 1)
            {
                yield return "Enter or Space presses the one you are on.";
            }

            if (escapes != null)
            {
                yield return $"Escape is {escapes}.";
            }
        }

        /// <summary>Enter or Space, where there is more than one button and the cursor is on none.</summary>
        internal static string NoneChosenYet(IReadOnlyList<string> buttons) => "No button chosen yet. " + WayTo(buttons);

        /// <summary>The game broke the press off with an error, which the log has. The way out is the one that every notice has.</summary>
        internal static string DidNotWork(string button, bool isStillUp) =>
            $"{button} did not work." + (isStillUp ? " Enter closes the notice." : string.Empty);
    }
}
