using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What is said of a panel whose lines the game keeps on the screen and changes one by
    /// one (round 129: the arena's practice fight, with the opponents beaten, the opponents
    /// remaining and what was earned). Pure: one look a frame, after the game's own update.
    ///
    /// A line is said when it differs from what the panel showed at the look before. The
    /// first look at a panel that has just come up says nothing: what it shows then is
    /// where the count starts, and the whole panel can be read at any time (the review of
    /// the overlays, Ctrl plus O). While the panel is hidden nothing is said and what it
    /// showed is forgotten: the game goes on changing the lines of a hidden panel.
    ///
    /// Every spoken line is the game's text as it stands at the look. What the panel showed
    /// at the look before is kept only to tell what changed.
    /// </summary>
    internal sealed class PanelLinesWatch
    {
        /// <summary>The panel's lines at the look before; null while it is hidden.</summary>
        private string[]? _shownBefore;

        /// <param name="shown">Whether the game shows the panel in this frame.</param>
        /// <param name="lines">The panel's lines as the game has them now, in the panel's order.</param>
        /// <returns>The lines that changed, a sentence each, or null when there is nothing to say.</returns>
        public string? Look(bool shown, IReadOnlyList<string?> lines)
        {
            if (!shown)
            {
                _shownBefore = null;
                return null;
            }

            string[] now = WithoutMarkup(lines);
            string[]? before = _shownBefore;
            _shownBefore = now;
            if (before == null)
            {
                return null;
            }

            var changed = new List<string>();
            for (int i = 0; i < now.Length; i++)
            {
                bool isNew = i >= before.Length || !string.Equals(now[i], before[i], StringComparison.Ordinal);
                if (isNew && now[i].Length > 0)
                {
                    changed.Add(now[i]);
                }
            }

            return changed.Count == 0 ? null : Sentences.Join(changed);
        }

        /// <summary>The whole panel as one spoken line, a sentence a line; null when it shows nothing.</summary>
        public static string? Whole(IReadOnlyList<string?> lines)
        {
            var said = new List<string>();
            foreach (string line in WithoutMarkup(lines))
            {
                if (line.Length > 0)
                {
                    said.Add(line);
                }
            }

            return said.Count == 0 ? null : Sentences.Join(said);
        }

        /// <summary>
        /// The lines as speech gets them. A picture the game puts into a line (the coin
        /// behind what was earned) is no part of it, and it must not stand between a line
        /// and the period that follows it.
        /// </summary>
        private static string[] WithoutMarkup(IReadOnlyList<string?> lines)
        {
            var clean = new string[lines.Count];
            for (int i = 0; i < clean.Length; i++)
            {
                clean[i] = TextSanitizer.Sanitize(lines[i]);
            }

            return clean;
        }
    }
}
