using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What U says on an animal in the inventory before one is slaughtered, and where none can be
    /// (round 165). Where it cannot be done the game shows no button and gives no reason, so the
    /// reasons are the mod's.
    /// </summary>
    public static class SlaughterWords
    {
        /// <summary>On a screen for storing alone: a stash, a warehouse, another party of yours.</summary>
        public const string NotHere = "Nothing can be slaughtered here.";

        /// <summary>Something was moved, and nothing is settled yet.</summary>
        public const string ConfirmFirst = "First confirm what you moved, then it can be slaughtered.";

        /// <summary>The game says no, for a reason that the mod does not know.</summary>
        public const string NotNow = "It cannot be slaughtered now.";

        /// <summary>On the other side of the screen.</summary>
        public const string NotYours = "Only your own animals can be slaughtered.";

        /// <summary>
        /// The first press: the two lines that the game writes over its button, how many would go
        /// where that is more than one, and which key does it. What stands behind those two lines
        /// is about the mouse with a key held (SPItemVM.UpdateHintTexts, read from the game's
        /// code, v1.5.7). Without the two the mod has words of its own: nobody is asked about
        /// this without hearing what it means.
        /// </summary>
        /// <param name="hint">The game's text over the button.</param>
        /// <param name="count">How many this press would take.</param>
        /// <param name="keys">What does it, the letter by its place: "Shift plus {U}".</param>
        public static string Ask(string? hint, int count, string keys)
        {
            string[] lines = (hint ?? string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
            (string name, string warning) = lines.Length > 1 ? (lines[0], lines[1]) : ("Slaughter", "This cannot be undone.");
            return Sentences.Join(new[] { count > 1 ? $"{name} {count}" : name, warning, KeyNames.In($"{keys} again does it.") });
        }
    }
}
