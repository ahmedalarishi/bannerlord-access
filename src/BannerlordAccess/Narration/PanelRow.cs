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
            Func<string?>? activateForResult = null,
            Func<string?>? refusal = null,
            Action? focus = null,
            Func<string?>? popupOutcome = null,
            RowMarks marks = RowMarks.None,
            object? identity = null,
            string? sound = null,
            Func<string?>? details = null,
            Func<string?>? putBack = null,
            Func<string?>? enter = null,
            RowStock? stock = null)
        {
            Text = text;
            Adjust = adjust;
            Activate = activate;
            Disabled = disabled;
            DisabledReason = disabledReason;
            Item = item;
            Alternate = alternate;
            ActivateForResult = activateForResult;
            Refusal = refusal;
            Focus = focus;
            PopupOutcome = popupOutcome;
            Marks = marks;
            Identity = identity;
            Sound = sound;
            Details = details;
            PutBack = putBack;
            Enter = enter;
            Stock = stock;
        }

        /// <summary>The same row with a kind added: a formation row that heads its share rows (round 95).</summary>
        internal PanelRow Marked(RowMarks marks) => With(Adjust, Marks | marks);

        /// <summary>The same row with this for Left and Right, as on a panel that Left closes from every row (round 166).</summary>
        internal PanelRow Adjusted(Func<int, string?> adjust) => With(adjust, Marks);

        private PanelRow With(Func<int, string?>? adjust, RowMarks marks) => new PanelRow(
            Text, adjust, Activate, Disabled, DisabledReason, Item, Alternate, ActivateForResult, Refusal, Focus,
            PopupOutcome, marks, Identity, Sound, Details, PutBack, Enter, Stock);

        /// <summary>
        /// A heading over the rows that follow: read with "heading", a stop for the heading key
        /// (round 95). In a list whose rows have identities, it gives its own (round 130).
        /// </summary>
        /// <param name="alternate">What Ctrl plus Space does with the whole group under it, as in a barter (round 165).</param>
        internal static PanelRow Heading(
            Func<string> text, Func<string?>? refusal = null, object? identity = null, Func<object?>? item = null, Func<string?>? alternate = null) =>
            new PanelRow(text, refusal: refusal, item: item, alternate: alternate, marks: RowMarks.Heading, identity: identity);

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

        /// <summary>
        /// Why Space does nothing on this enabled row (ListSource.ActivationRefusalAt). A row that
        /// has nothing to press and that no arrow changes needs none: it says so by itself.
        /// </summary>
        public Func<string?>? Refusal { get; }

        /// <summary>What landing on this row means to the game (ListSource.FocusAt): a clan row selects itself.</summary>
        public Action? Focus { get; }

        /// <summary>What happened after a popup this row opened closed on Enter (ListSource.PopupOutcomeAt).</summary>
        public Func<string?>? PopupOutcome { get; }

        /// <summary>What kind of row this is: a heading, a section's first row, a row that opens another list (ListSource.MarksAt).</summary>
        public RowMarks Marks { get; }

        /// <summary>
        /// Who this row is, whatever place it stands at (ListSource.Identities, round 122):
        /// the cursor then follows the row. Where one row of a list has an identity, all of
        /// its rows should: a row without one is told by its place.
        /// </summary>
        public object? Identity { get; }

        /// <summary>The game's own sound for this button, by its name, in place of the click (ListSource.SoundAt).</summary>
        public string? Sound { get; }

        /// <summary>The rest of a long row, read after its name and its disabled reason (ListSource.DetailsAt).</summary>
        public Func<string?>? Details { get; }

        /// <summary>Backspace: the row's default back, and what came of it (ListSource.PutBackAt).</summary>
        public Func<string?>? PutBack { get; }

        /// <summary>What Enter does on this row, whatever it does on the screen's others (ListSource.EnterAt).</summary>
        public Func<string?>? Enter { get; }

        /// <summary>How many the row holds, where the arrows take them away and the last one takes the row with it (ListSource.StockAt).</summary>
        public RowStock? Stock { get; }

        /// <summary>
        /// What Space says where it does nothing: the row's own reason, and "No action here." on a
        /// row that is only there to be heard (round 162). Before that, each such row had to say so
        /// itself, and those that had forgotten were silent.
        /// </summary>
        private string? WhyNothingIsPressed()
        {
            bool isOnlyHeard = Activate == null && ActivateForResult == null && Adjust == null;
            return Refusal?.Invoke() ?? (isOnlyHeard ? ListNavigator.NoActionHere : null);
        }

        /// <summary>
        /// Wraps a live row builder as a ListSource; rows are rebuilt on every access.
        /// A drill source passes where the cursor stands after it rebuilds, and what Left
        /// and Right mean at the header position, where no row is focused. A source that
        /// holds something of the game's open passes what it lets go of once the player's
        /// focus has left it (ListSource.Leave). One whose press can end in a question of the
        /// game's passes what came of it (ListSource.WhatHappened), and one that puts another list
        /// in its place says which one is there (ListSource.WhichList).
        /// </summary>
        internal static ListSource ToSource(
            Func<List<PanelRow>> buildRows,
            Func<int, int>? focusIndexAfterRebuild = null,
            Func<int, string?>? headerAdjust = null,
            Action? leave = null,
            Func<string?>? whatHappened = null,
            Func<object?>? whichList = null)
        {
            return new ListSource(
                count: () => buildRows().Count,
                textAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Text() : Services.FallbackNames.UnnamedItem();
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
                    if (index >= 0 && index < rows.Count)
                    {
                        return rows[index].Adjust?.Invoke(direction);
                    }

                    return headerAdjust?.Invoke(direction);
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
                },
                activationRefusalAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].WhyNothingIsPressed() : null;
                },
                focusAt: index =>
                {
                    var rows = buildRows();
                    if (index >= 0 && index < rows.Count)
                    {
                        rows[index].Focus?.Invoke();
                    }
                },
                focusIndexAfterRebuild: focusIndexAfterRebuild,
                popupOutcomeAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].PopupOutcome?.Invoke() : null;
                },
                detailsAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Details?.Invoke() : null;
                },
                putBackAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].PutBack?.Invoke() : null;
                },
                enterAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Enter : null;
                },
                stockAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Stock : null;
                },
                marksAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Marks : RowMarks.None;
                },
                leave: leave,
                identities: () =>
                {
                    var rows = buildRows();
                    return rows.Exists(row => row.Identity != null) ? rows.ConvertAll(row => row.Identity) : null;
                },
                soundAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Sound : null;
                },
                whatHappened: whatHappened,
                allMarks: () => buildRows().ConvertAll(row => row.Marks),
                whichList: whichList);
        }
    }
}
