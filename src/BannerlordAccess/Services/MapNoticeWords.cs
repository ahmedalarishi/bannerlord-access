using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The words for the campaign map's notices (round 158), built from the game's own title and
    /// text of each, and those of the list that holds them. Pure, with tests.
    /// </summary>
    internal static class MapNoticeWords
    {
        /// <summary>The list's name.</summary>
        internal const string List = "Notices";

        internal const string None = "No notices.";

        private const string One = "1 notice.";

        /// <summary>The game's notices could not be read; the log says why.</summary>
        internal const string NotAvailable = "Notices not available.";

        internal const string Closed = "Notices closed.";

        internal const string PutAway = "Put away.";

        /// <summary>The two that the game keeps on the map until they are opened: a child's education, and an execution by one of the clan.</summary>
        internal const string HasToBeOpened = "This one has to be opened.";

        /// <summary>The game did not do it, and the log says what is known of it.</summary>
        internal const string NotOpened = "The notice could not be opened.";

        internal const string NotPutAway = "The notice could not be put away.";

        /// <summary>
        /// A notice in one line, as it is spoken when it comes: "Peace Offer. A courier bearing
        /// ...". Of a kind with a word of the game's in the title's place: "Decision: Owner of
        /// Vostrum."
        /// </summary>
        internal static string Line(MapNotice notice)
        {
            GameText? label = MapNoticeKinds.Of(notice.Kind).Label;
            return Sentences.Finish(label == null
                ? TitleAndText(notice)
                : LabelValue.Join(Words.Say(label), TextSanitizer.Sanitize(notice.Text)));
        }

        /// <summary>
        /// What the log keeps of every notice, spoken or not: its kind, its title and its text,
        /// and why it was not spoken where the table says so. The game gives the notices that
        /// still stand once more after a load, and the line says which came that way.
        /// </summary>
        internal static string LogLine(MapNotice notice, bool fromALoad)
        {
            string words = Sentences.Finish(TitleAndText(notice));
            string came = fromALoad ? "Map notice, put up again by the load" : "Map notice";
            return $"{came} [{notice.Kind}]: {(words.Length == 0 ? "no text." : words)}{(fromALoad ? string.Empty : Why(MapNoticeKinds.Of(notice.Kind)))}";
        }

        /// <summary>
        /// The one line after a load: how many notices stand, and the key that opens them, which
        /// is the player's. Empty where there is none.
        /// </summary>
        /// <param name="isInAnArmy">The key opens the short list of the two then (<see cref="NoticesOrArmyWords"/>), so the line names the army too.</param>
        internal static string HowMany(int count, KeyBindings keys, bool isInAnArmy) => count < 1 ? string.Empty : KeySentence.Say(keys, new[]
        {
            KeySentence.Plain(count == 1 ? One : $"{count} notices."),
            KeySentence.Of(MapActions.Notices, (count == 1 ? "{0} opens it" : "{0} opens them") + (isInAnArmy ? " or the army." : ".")),
        });

        /// <summary>What the list says after its name. A bare "1." is no sentence to the ear (round 162).</summary>
        /// <param name="count">Null where the game's notices could not be read.</param>
        internal static string InTheList(int? count) =>
            count == null ? NotAvailable : count < 1 ? None : count == 1 ? One : $"{count}, the newest first.";

        /// <summary>The list's keys. Once the last notice is put away, only the way out is left.</summary>
        internal static string Hint(int count) =>
            (count < 1 ? string.Empty : KeyNames.In("Up and Down browse. Space opens a notice, {U} puts it away. ")) + "Escape closes.";

        /// <summary>The question before a notice is put away with which something is lost.</summary>
        /// <param name="whatIsLost">What putting it away does (<see cref="MapNoticeKind.PuttingItAway"/>).</param>
        internal static string AskFirst(string whatIsLost) => $"Putting this away {whatIsLost}. Enter puts it away, Escape keeps it.";

        private static string TitleAndText(MapNotice notice) => Sentences.Join(new[]
        {
            TextSanitizer.Sanitize(notice.Title),
            TextSanitizer.Sanitize(notice.Text),
        });

        /// <summary>Why a notice is not spoken, or why one is that the table does not know. A known one that is spoken has its own line.</summary>
        private static string Why(MapNoticeKind kind) =>
            !kind.IsSaid ? $" Not said: {kind.Reason}."
            : !kind.IsKnown ? $" Said: {kind.Reason}."
            : string.Empty;
    }
}
