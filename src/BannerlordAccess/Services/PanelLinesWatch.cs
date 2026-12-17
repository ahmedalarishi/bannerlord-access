using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What is said of a panel whose lines the game keeps on the screen and changes one by
    /// one (round 129: the arena's practice fight, with the opponents beaten, the opponents
    /// remaining and what was earned; round 149: the objective of a raid). Pure: one look a
    /// frame, after the game's own update.
    ///
    /// A line is said when it differs from what the panel showed at the look before. What a
    /// panel shows as it comes up is said where it is news, such as an objective, and not
    /// where a count starts; the whole panel can be read at any time (the review of the
    /// overlays, Ctrl plus O). While the panel is hidden nothing is said and what it showed is
    /// forgotten: the game goes on changing the lines of a hidden panel.
    ///
    /// Every spoken line is the game's text as it stands at the look. What the panel showed
    /// at the look before is kept only to tell what changed.
    /// </summary>
    internal sealed class PanelLinesWatch
    {
        private readonly bool _saysWhatItShowsAtFirst;

        /// <summary>The places of the lines that were said since the last that was heard.</summary>
        private readonly HashSet<int> _said = new HashSet<int>();

        /// <summary>The panel's lines at the look before; null while it is hidden.</summary>
        private string[]? _shownBefore;

        /// <param name="saysWhatItShowsAtFirst">Whether the panel is said whole as it comes up.</param>
        public PanelLinesWatch(bool saysWhatItShowsAtFirst) => _saysWhatItShowsAtFirst = saysWhatItShowsAtFirst;

        /// <summary>Whether the panel was up at the last look.</summary>
        public bool IsUp => _shownBefore != null;

        /// <param name="lines">The panel's lines as the game has them now, in the panel's order; null while it is hidden.</param>
        /// <param name="lastWordsMayBeUnheard">Whether what was said of the panel last may have been cut off by a held key.</param>
        /// <returns>The lines that are news, a sentence each, or null when there is nothing to say.</returns>
        public string? Look(IReadOnlyList<PanelLine>? lines, bool lastWordsMayBeUnheard = false)
        {
            if (!lastWordsMayBeUnheard)
            {
                _said.Clear();
            }

            if (lines == null)
            {
                _shownBefore = null;
                return null;
            }

            string[] now = WithoutMarkup(lines);
            string[]? before = _shownBefore;
            _shownBefore = now;
            bool IsNews(int i) => before == null
                ? _saysWhatItShowsAtFirst
                : !lines[i].OnlyWithTheWhole
                    && (i >= before.Length || !string.Equals(now[i], before[i], StringComparison.Ordinal));

            int[] news = Enumerable.Range(0, now.Length).Where(IsNews).ToArray();
            _said.UnionWith(news);
            return Joined(news.Select(i => before == null ? now[i] : AsAChange(lines[i], now[i])));
        }

        /// <summary>
        /// The lines that were said and not heard, all that were named since the last that was
        /// heard, as they stand now; null when there are none or the panel is hidden.
        /// </summary>
        public string? Unheard(IReadOnlyList<PanelLine>? lines) =>
            lines == null ? null : Joined(WithoutMarkup(lines).Where((_, i) => _said.Contains(i)));

        /// <summary>The whole panel as one spoken line, a sentence a line; null when it is hidden or shows nothing.</summary>
        public static string? Whole(IReadOnlyList<PanelLine>? lines) => lines == null ? null : Joined(WithoutMarkup(lines));

        /// <summary>A line that changed, in the words it has for that. One the game emptied has none.</summary>
        private static string AsAChange(PanelLine line, string now) =>
            line.AsAChange == null || now.Length == 0 ? now : TextSanitizer.Sanitize(line.AsAChange);

        private static string? Joined(IEnumerable<string> lines)
        {
            List<string> said = lines.Where(line => line.Length > 0).ToList();
            return said.Count == 0 ? null : Sentences.Join(said);
        }

        /// <summary>
        /// The lines as speech gets them. A picture the game puts into a line (the coin
        /// behind what was earned) is no part of it, and it must not stand between a line
        /// and the period that follows it.
        /// </summary>
        private static string[] WithoutMarkup(IReadOnlyList<PanelLine> lines)
        {
            var clean = new string[lines.Count];
            for (int i = 0; i < clean.Length; i++)
            {
                clean[i] = TextSanitizer.Sanitize(lines[i].Text);
            }

            return clean;
        }
    }
}
