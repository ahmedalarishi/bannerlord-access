using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A live delegate row for hand-built panel lists (kingdom screen, army
    /// management): every accessor re-reads game state at call time.
    /// </summary>
    internal sealed class PanelRow
    {
        public PanelRow(
            Func<string> text,
            Func<int, string?>? adjust = null,
            Action? activate = null,
            Func<bool>? disabled = null,
            Func<string?>? disabledReason = null,
            Func<object?>? item = null,
            Func<string?>? alternate = null,
            Func<string?>? activateForResult = null)
        {
            Text = text;
            Adjust = adjust;
            Activate = activate;
            Disabled = disabled;
            DisabledReason = disabledReason;
            Item = item;
            Alternate = alternate;
            ActivateForResult = activateForResult;
        }

        public Func<string> Text { get; }

        public Func<int, string?>? Adjust { get; }

        public Action? Activate { get; }

        public Func<bool>? Disabled { get; }

        public Func<string?>? DisabledReason { get; }

        /// <summary>The live game item behind a data row (ItemFocusMethod target); null for control rows.</summary>
        public Func<object?>? Item { get; }

        public Func<string?>? Alternate { get; }

        /// <summary>
        /// Space with a spoken outcome (the deployment lock toggle): the result is
        /// spoken instead of the row; null falls through to Activate.
        /// </summary>
        public Func<string?>? ActivateForResult { get; }

        /// <summary>Wraps a live row builder as a ListSource; rows are rebuilt on every access.</summary>
        internal static ListSource ToSource(Func<List<PanelRow>> buildRows)
        {
            return new ListSource(
                count: () => buildRows().Count,
                textAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Text() : "Unnamed item";
                },
                isDisabledAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count && rows[index].Disabled?.Invoke() == true;
                },
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var rows = buildRows();
                    if (index >= 0 && index < rows.Count)
                    {
                        rows[index].Activate?.Invoke();
                    }
                },
                itemAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Item?.Invoke() : null;
                },
                adjustAt: (index, direction) =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Adjust?.Invoke(direction) : null;
                },
                disabledReasonAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].DisabledReason?.Invoke() : null;
                },
                alternateAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Alternate?.Invoke() : null;
                },
                activateForResultAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].ActivateForResult?.Invoke() : null;
                });
        }
    }
}
