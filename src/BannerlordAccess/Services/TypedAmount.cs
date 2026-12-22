using System.Globalization;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// An amount that the player types into a text dialog of the game's (round 158): a barter's
    /// gold. The dialog takes any text, so the mod says what counts: digits alone. How much
    /// there is, the screen knows, and holds the amount to it.
    /// </summary>
    internal static class TypedAmount
    {
        internal const string DigitsOnly = "Digits only.";

        /// <summary>Why this text is no amount, for the dialog's grey Done; null where nothing is wrong with it. An empty box may be confirmed.</summary>
        internal static string? Refusal(string? typed) =>
            typed == null || typed.All(sign => sign >= '0' && sign <= '9') ? null : DigitsOnly;

        /// <summary>The amount; null where none was typed. One too long to hold is the most that can be held.</summary>
        internal static int? Read(string? typed)
        {
            if (string.IsNullOrEmpty(typed) || Refusal(typed) != null)
            {
                return null;
            }

            return int.TryParse(typed, NumberStyles.None, CultureInfo.InvariantCulture, out int amount) ? amount : int.MaxValue;
        }
    }
}
