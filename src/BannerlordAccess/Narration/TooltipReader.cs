using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Reads a BasicTooltipViewModel — the hover tooltips sighted players see on stat
    /// icons, hints, and buttons. The content lives in private DELEGATE fields
    /// (_hintProperty / _tooltipProperties, decompile-verified v1.4.8, unchanged in v1.5.7) that the game
    /// invokes on hover; invoking the same delegates yields the same tooltip (user
    /// parity rule: if sighted players can see it, the mod reads it). Rows marked
    /// extended-only are skipped, matching the tooltip's default view.
    /// </summary>
    internal static class TooltipReader
    {
        /// <param name="longerView">The tooltip as it is while the game's key for more is held, for one whose first view leaves out what matters.</param>
        /// <param name="inWords">What puts a cell into words that the screen writes in signs (<see cref="ComposeRows"/>).</param>
        internal static string? ReadBasicTooltip(
            object? hintViewModel, LogService log, bool longerView = false, Func<string, string, string>? inWords = null)
        {
            if (hintViewModel == null)
            {
                return null;
            }

            return ReflectionAccess.Guard<string?>(log, "tooltip read", null, () =>
            {
                string? simple = InvokeDelegate(hintViewModel, "_hintProperty", log) as string;
                if (!string.IsNullOrWhiteSpace(simple))
                {
                    return simple;
                }

                if (!(InvokeDelegate(hintViewModel, "_tooltipProperties", log)
                    is System.Collections.IEnumerable rows))
                {
                    return null;
                }

                return ComposeRows(rows, log, inWords: inWords, longerView: longerView);
            });
        }

        /// <summary>
        /// What the mouse shows over something with a hint of plain text (HintViewModel), each of
        /// its lines a sentence (round 164). Null where the hint is empty.
        /// </summary>
        /// <param name="path">The way from the owner to the hint's text, such as "ItemHint.HintText".</param>
        internal static string? ReadHint(object? owner, string path, LogService log)
        {
            string text = LabelValue.Tidy(Sentences.OfLines(ReflectionAccess.ReadPropertyAsText(owner, path, log)));
            return text.Length == 0 ? null : text;
        }

        /// <summary>
        /// Several tooltips one after the other, for a row that stands for more than one thing the
        /// mouse can be over (round 164). Null where none of them says anything.
        /// </summary>
        internal static string? Together(IEnumerable<string?> tooltips)
        {
            string said = Sentences.Join(tooltips.Select(tooltip => tooltip ?? string.Empty).ToList());
            return said.Length == 0 ? null : said;
        }

        /// <summary>
        /// The words of a tooltip's title row alone: what the game calls a picture that has no
        /// words of its own on the screen (round 152, the town management screen's consumption
        /// icon). Null where the tooltip has no title row.
        /// </summary>
        internal static string? ReadTitle(object? hintViewModel, LogService log)
        {
            if (hintViewModel == null)
            {
                return null;
            }

            return ReflectionAccess.Guard<string?>(log, "tooltip title read", null, () =>
            {
                if (!(InvokeDelegate(hintViewModel, "_tooltipProperties", log) is System.Collections.IEnumerable rows))
                {
                    return null;
                }

                foreach (object? row in rows)
                {
                    if (row != null && IsTitle(row, log))
                    {
                        string title = RowText(row, log);
                        return title.Length == 0 ? null : title;
                    }
                }

                return null;
            });
        }

        /// <summary>The game's mark on the row that is a tooltip's title (TooltipProperty.TooltipPropertyFlags.Title, v1.5.7).</summary>
        internal const int TitleFlag = 0x1000;

        /// <summary>The game's mark on the row before the two sides of a battle (TooltipPropertyFlags.BattleMode, v1.5.7).</summary>
        internal const int SidesFlag = 2;

        /// <summary>The game's mark on the row after them (TooltipPropertyFlags.BattleModeOver, v1.5.7).</summary>
        internal const int SidesOverFlag = 4;

        /// <summary>
        /// Composes a spoken line from TooltipProperty rows — the shared walker behind
        /// hover hints and the item-stats tooltip. Extended-only rows are skipped to
        /// match the default hover view; delegate-backed labels are refreshed first.
        /// </summary>
        /// <param name="title">
        /// A name to say in place of the tooltip's own title row, for a tooltip whose
        /// title is not what the screen calls the thing. Where no row is marked as the
        /// title, the name is said first and the rows follow as they stand.
        /// </param>
        /// <param name="inWords">
        /// What puts a cell into words that the screen writes in signs, for a tooltip that has
        /// such: the campaign map's numbers of troops (round 158). It gets the label in front of the
        /// cell, empty for a label's own cell, and then the cell as it reads.
        /// </param>
        /// <param name="longerView">
        /// The rows that show while the game's key for more is held (round 159), some of which
        /// stand in the place of others (TooltipProperty.OnlyShowWhenNotExtended, v1.5.7).
        /// </param>
        /// <param name="withoutTitle">Leaves the tooltip's title row out, for a row that has said the name itself.</param>
        internal static string? ComposeRows(
            System.Collections.IEnumerable rows, LogService log, string? title = null, Func<string, string, string>? inWords = null,
            bool longerView = false, bool withoutTitle = false)
        {
            List<string> lines = Lines(rows, log, title, inWords, longerView, withoutTitle);
            return lines.Count == 0 ? null : Sentences.Join(lines);
        }

        /// <summary>
        /// The same, line by line, for a row that says some of a tooltip and not all (round 163, how
        /// a siege's engine stands). Empty where nothing is read. The parameters are those of
        /// <see cref="ComposeRows"/>.
        /// </summary>
        internal static List<string> Lines(
            System.Collections.IEnumerable rows, LogService log, string? title = null, Func<string, string, string>? inWords = null,
            bool longerView = false, bool withoutTitle = false)
        {
            string isOnlyInTheOtherView = longerView ? "OnlyShowWhenNotExtended" : "OnlyShowWhenExtended";
            string name = Clean(title);
            bool named = name.Length == 0; // nothing to put in a title's place
            var lines = new List<string>();
            BattleSides? sides = null; // between the two marks around them
            foreach (object? row in rows)
            {
                if (row == null
                    || ReflectionAccess.ReadProperty<bool>(row, isOnlyInTheOtherView, log))
                {
                    continue;
                }

                if (withoutTitle && IsTitle(row, log))
                {
                    continue;
                }

                if (!named && IsTitle(row, log))
                {
                    named = true;
                    lines.Add(name);
                    continue;
                }

                if (HasMark(row, SidesFlag, log))
                {
                    sides = new BattleSides();
                }
                else if (HasMark(row, SidesOverFlag, log))
                {
                    sides?.AddTo(lines);
                    sides = null;
                }

                (string definition, string value) = Cells(row, log, inWords);
                if (sides != null)
                {
                    sides.Add(definition, value);
                    continue;
                }

                string text = Join(definition, value);
                if (text.Length > 0)
                {
                    lines.Add(text);
                }
            }

            sides?.AddTo(lines);
            if (!named && lines.Count > 0)
            {
                lines.Insert(0, name); // and never in front of nothing
            }

            return lines;
        }

        /// <summary>
        /// The two columns of a battle's tooltip, the attackers' on the left and the defenders' on
        /// the right (TooltipRefresherCollection.AddEncounterParties, read from the game's code,
        /// v1.5.7): each side's parties, its kingdom, its number. A row's label is no label there,
        /// so one side is read after the other. The words for the two are the mod's: the screen
        /// has only their places.
        /// </summary>
        private sealed class BattleSides
        {
            private readonly List<string> _attackers = new List<string>();
            private readonly List<string> _defenders = new List<string>();

            public void Add(string attacker, string defender)
            {
                AddUnlessEmpty(_attackers, attacker);
                AddUnlessEmpty(_defenders, defender);
            }

            public void AddTo(List<string> lines)
            {
                AddUnlessEmpty(lines, Say("Attackers", _attackers));
                AddUnlessEmpty(lines, Say("Defenders", _defenders));
            }

            private static string Say(string side, List<string> cells) =>
                cells.Count == 0 ? string.Empty : LabelValue.Join(side, string.Join(", ", cells));

            private static void AddUnlessEmpty(List<string> into, string text)
            {
                if (text.Length > 0)
                {
                    into.Add(text);
                }
            }
        }

        private static bool IsTitle(object row, LogService log) => HasMark(row, TitleFlag, log);

        private static bool HasMark(object row, int mark, LogService log) =>
            (ReflectionAccess.ReadProperty<int>(row, "PropertyModifier", log) & mark) != 0;

        /// <summary>A row's words as the tooltip shows them: its label and its value, or the one it has.</summary>
        private static string RowText(object row, LogService log)
        {
            (string definition, string value) = Cells(row, log, inWords: null);
            return Join(definition, value);
        }

        private static string Join(string definition, string value) =>
            definition.Length > 0 && value.Length > 0 ? LabelValue.Join(definition, value) : definition + value;

        /// <summary>
        /// A row's two cells. Delegate-backed rows refresh their labels first; rows without the
        /// methods are passed over quietly. A value the game withholds, "???", is a word (round 158).
        /// </summary>
        private static (string Definition, string Value) Cells(object row, LogService log, Func<string, string, string>? inWords)
        {
            ReflectionAccess.TryInvokeParameterlessMethod(row, "RefreshDefinition", log);
            ReflectionAccess.TryInvokeParameterlessMethod(row, "RefreshValue", log);
            string definition = Cell("DefinitionLabel", label: string.Empty);
            return (definition, Cell("ValueLabel", label: definition));

            string Cell(string property, string label)
            {
                string cell = Clean(ReflectionAccess.ReadProperty<string>(row, property, log));
                return MaskedValue.InWords(inWords == null ? cell : inWords(label, cell));
            }
        }

        /// <summary>
        /// A tooltip cell without its full stop, the game's own in Japanese and Chinese too (round
        /// 132), and without the sign that stands before a name in a list.
        /// </summary>
        private static string Clean(string? cell) =>
            Sentences.WithoutTheListsSign(SentenceMarks.TrimFullStops((cell ?? string.Empty).Trim(), ' '));

        private static object? InvokeDelegate(object target, string fieldName, LogService log)
        {
            if (!(ReflectionAccess.ReadProperty<object>(target, fieldName, log) is Delegate content))
            {
                return null;
            }

            return content.DynamicInvoke();
        }
    }
}
