namespace BannerlordAccess.Services
{
    /// <summary>
    /// Why a screen of the mod's own does not open now, said in its place: something else has
    /// the keyboard, or is about to. One wording for all of them. Behind a story notice every key
    /// of the screens and of the map says its line too (round 158).
    /// </summary>
    internal static class ScreenRefusals
    {
        internal const string ADialogIsUp = "A dialog of the game has the keyboard. Close it first.";
        internal const string TheQuizIsOpen = "Close the hearing quiz first.";
        internal const string TheOptionsAreOpen = "Close the options first.";
        internal const string TheConsoleIsOpen = "Close the console first.";
        internal const string TheNoticesAreOpen = "Close the notices first.";
        internal const string TheArmyPanelIsOpen = "Close the army panel first.";
        internal const string TheSiegeEnginesAreOpen = "Close the siege engines first.";

        /// <summary>The short list of the notices and the army's panel.</summary>
        internal const string TheShortListIsOpen = "Close this list first.";

        /// <param name="wayOn">What takes the player on from the notice, as a sentence (StoryNoticeWords).</param>
        internal static string AStoryNoticeIsUp(string wayOn) => $"A story notice is up. {wayOn}";

        /// <summary>The game did not let it open, and the log says what is known of it.</summary>
        /// <param name="screen">With its article: "The options".</param>
        internal static string CannotOpenNow(string screen) => $"{screen} cannot open right now.";

        /// <summary>A load would stand still behind a screen that pauses the game.</summary>
        /// <param name="screen">With its article: "The options".</param>
        internal static string TheGameIsLoading(string screen) => $"{screen} cannot open while the game is loading.";
    }
}
