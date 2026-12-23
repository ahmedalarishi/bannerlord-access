using System;
using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>One line of a map incident's outcome tree, as the game's hint panel draws it.</summary>
    public sealed class IncidentHintLine
    {
        public IncidentHintLine(string? text, string? chance, IReadOnlyList<IncidentHintLine>? children = null)
        {
            Text = text;
            Chance = chance;
            Children = children ?? Array.Empty<IncidentHintLine>();
        }

        /// <summary>The bulleted text ("• Gain 1 Mercy", "• One of the following happens:"), or null.</summary>
        public string? Text { get; }

        /// <summary>The chance the panel shows beside a select branch ("60%"), or null.</summary>
        public string? Chance { get; }

        public IReadOnlyList<IncidentHintLine> Children { get; }
    }

    /// <summary>
    /// A map incident option's outcomes in words. v1.5.7 made the option's hint a tree
    /// (MapIncidentHintVM, decompile-verified): effect lines, groups that open with "N%
    /// chance of:", and a select line ("One of the following happens:") over branches that
    /// show only their chance beside their outcomes. Read in the panel's own order, a
    /// line's text, then its children; top-level outcomes are sentences, anything nested
    /// under a parent is a comma list, so a branch's outcomes never run into the next one.
    /// Pure; the incident source reads the tree from the game.
    /// </summary>
    public static class IncidentHintWords
    {
        public static string Describe(IncidentHintLine? root) => root == null ? string.Empty : Line(root, 0);

        private static string Line(IncidentHintLine line, int depth)
        {
            string head = Clean(line.Text);
            string chance = line.Chance?.Trim() ?? string.Empty;
            if (chance.Length > 0)
            {
                head = head.Length == 0 ? chance : $"{chance}: {head}";
            }

            var parts = new List<string>();
            foreach (IncidentHintLine child in line.Children)
            {
                string text = SentenceMarks.TrimFullStops(Line(child, depth + 1), ' ');
                if (text.Length > 0)
                {
                    parts.Add(text);
                }
            }

            string joined = string.Join(depth == 0 ? ". " : ", ", parts);
            if (joined.Length == 0)
            {
                return head;
            }

            if (head.Length == 0)
            {
                return joined;
            }

            // A head that brings its own colon, the game's wide one too (round 132), gets no other.
            return SentenceMarks.IsColon(head[head.Length - 1]) ? $"{head} {joined}" : $"{head}: {joined}";
        }

        /// <summary>The panel prefixes every text with a bullet ("• "); speech drops it.</summary>
        private static string Clean(string? text) =>
            text == null ? string.Empty : Sentences.WithoutTheListsSign(text.Trim());
    }
}
