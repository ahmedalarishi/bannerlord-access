using System;
using System.Collections.Generic;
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
        internal static string? ReadBasicTooltip(object? hintViewModel, LogService log)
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

                return ComposeRows(rows, log);
            });
        }

        /// <summary>
        /// Composes a spoken line from TooltipProperty rows — the shared walker behind
        /// hover hints and the item-stats tooltip. Extended-only rows are skipped to
        /// match the default hover view; delegate-backed labels are refreshed first.
        /// </summary>
        internal static string? ComposeRows(System.Collections.IEnumerable rows, LogService log)
        {
            var lines = new List<string>();
            foreach (object? row in rows)
            {
                if (row == null
                    || ReflectionAccess.ReadProperty<bool>(row, "OnlyShowWhenExtended", log))
                {
                    continue;
                }

                // Delegate-backed rows refresh their labels through these; rows
                // without the methods are skipped quietly.
                ReflectionAccess.TryInvokeParameterlessMethod(row, "RefreshDefinition", log);
                ReflectionAccess.TryInvokeParameterlessMethod(row, "RefreshValue", log);
                string definition = Clean(ReflectionAccess.ReadProperty<string>(row, "DefinitionLabel", log));
                string value = Clean(ReflectionAccess.ReadProperty<string>(row, "ValueLabel", log));
                if (definition.Length > 0 && value.Length > 0)
                {
                    lines.Add(LabelValue.Join(definition, value));
                }
                else if (definition.Length > 0 || value.Length > 0)
                {
                    lines.Add(definition + value);
                }
            }

            return lines.Count == 0 ? null : Sentences.Join(lines);
        }

        /// <summary>A tooltip cell without its period, and without the dash that stands before a name in a list ("- Ira"); "-3" keeps its sign.</summary>
        private static string Clean(string? cell)
        {
            string text = (cell ?? string.Empty).Trim().TrimEnd('.', ' ');
            return text.StartsWith("- ", StringComparison.Ordinal) ? text.Substring(2).TrimStart() : text;
        }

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
