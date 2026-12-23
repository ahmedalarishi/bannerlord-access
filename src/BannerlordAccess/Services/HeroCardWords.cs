using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What U says on a hero's row of the party screen where it did nothing (round 159): how to
    /// choose between the buttons of the card, and what went wrong. What each button is called,
    /// and why one is grey, are the game's words.
    /// </summary>
    public static class HeroCardWords
    {
        /// <summary>There are several, and none was heard yet.</summary>
        public static string ChooseFirst(IReadOnlyList<string> buttons) =>
            $"{string.Join(" or ", buttons)}: {KeyNames.In("choose with Left and Right, then {U} does it.")}";

        /// <summary>The game did not open this hero's card, and its buttons act on the one that is open.</summary>
        public static string NotOpened(string hero) => $"The card of {hero} could not be opened. Nothing was done.";

        /// <summary>The game broke the press off with an error, which the log has.</summary>
        public static string DidNotWork(string button) => $"{button} did not work.";
    }
}
