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
        /// What the log keeps of every notice, spoken or not: its kind, its title and its text.
        /// The game gives the notices that still stand once more after a load, and the line says
        /// which came that way.
        /// </summary>
        internal static string LogLine(MapNotice notice, bool fromALoad)
        {
            string words = Sentences.Finish(Sentences.Join(new[]
            {
                TextSanitizer.Sanitize(notice.Title),
                TextSanitizer.Sanitize(notice.Text),
            }));
            string came = fromALoad ? "Map notice, put up again by the load" : "Map notice";
            return $"{came} [{notice.Kind}]: {(words.Length == 0 ? "no text." : words)}";
        }
    }
}
