using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The words for the campaign map's notices (round 158), built from the game's own title and
    /// text of each. Pure, with tests.
    /// </summary>
    internal static class MapNoticeWords
    {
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
