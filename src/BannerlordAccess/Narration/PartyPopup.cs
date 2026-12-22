using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A party's popup, which stands in the place of the panel it was opened from (round 118, the
    /// owner's design: Q45, Q54 and Q55). The game's panels with portraits of parties share it, as
    /// they share their base class (GameMenuOverlay, read from the game's code, v1.5.7).
    ///
    /// Space on a party opens the game's own popup, reads its name and its lines, and stands on its
    /// first action. Left, its Close row, one of its actions, or the focus leaving the panel closes
    /// it again: the game holds its time still while a portrait's popup is open.
    /// </summary>
    internal sealed class PartyPopup
    {
        private readonly object _panel;
        private readonly LogService _log;

        /// <summary>The party whose popup is open; null while none is.</summary>
        private object? _party;

        // Where the next rebuild stands: on the popup's first action once it opened, on
        // the party's row once it closed, also where the focus left the panel.
        private bool _landOnAction;
        private object? _returnTo;

        /// <param name="panel">The panel's view model, which holds the popup's actions.</param>
        internal PartyPopup(object panel, LogService log)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>The panel's list, with the popup in its place while one is open.</summary>
        /// <param name="panelRows">The panel's own rows, a party's made by <see cref="RowOf"/>.</param>
        internal ListSource InThePlaceOf(Func<List<PanelRow>> panelRows)
        {
            List<PanelRow> Rows() => _party == null ? panelRows() : PopupRows(_party);

            return PanelRow.ToSource(
                Rows,
                previous => FocusAfterRebuild(previous, Rows),
                headerAdjust: direction => _party == null ? null : CloseOnLeft(direction),
                leave: LetGo);
        }

        /// <summary>A party's row on the panel. Space on it opens the popup.</summary>
        internal PanelRow RowOf(object party, Func<string> text) => new PanelRow(
            text: text,
            item: () => party,
            activateForResult: () => Open(party));

        /// <summary>
        /// The popup's lines, top to bottom (GameMenuOverlay's popup, v1.5.7): the name, then
        /// the description's lines. A party's description starts with what it is doing,
        /// blank while it stays in a settlement; its power and location are blank there.
        /// The game joins each label to its value as "Food : 0", tidied to "Food: 0".
        /// </summary>
        private List<string> Lines(object party)
        {
            var lines = new List<string> { ReflectionAccess.ReadProperty<string>(party, "NameText", _log) ?? "Party" };
            string description = ReflectionAccess.ReadProperty<string>(party, "DescriptionText", _log) ?? string.Empty;
            foreach (string line in description.Split('\n'))
            {
                if (line.Trim().Length > 0)
                {
                    lines.Add(LabelValue.Tidy(line));
                }
            }

            return lines;
        }

        /// <summary>Space stands on the first action, or on the last line where there is none (Q55).</summary>
        private int LandingRow(object party)
        {
            int lines = Lines(party).Count;
            return ReflectionAccess.ReadList(_panel, "ContextList", _log).Count > 0 ? lines : lines - 1;
        }

        private string Open(object party)
        {
            // Choosing the portrait holds the game's time, and only the game's own open call
            // makes every close let it go again (KnownScreens.CreateSettlementPeopleSource, TalkTo).
            ReflectionAccess.InvokeParameterlessMethod(party, "ExecuteSetAsContextMenuItem", _log);
            ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayOpened", _log);
            _party = party;
            _landOnAction = true;

            // The lines above the row Space stands on, read as sentences; that row then
            // reads itself.
            List<string> lines = Lines(party);
            int landing = LandingRow(party);
            var above = new List<string>();
            for (int line = 0; line < landing; line++)
            {
                above.Add(SentenceMarks.TrimFullStops(lines[line], ' '));
            }

            return above.Count == 0 ? string.Empty : string.Join(". ", above) + ".";
        }

        private string Close()
        {
            _returnTo = _party;
            _party = null;
            ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayClosed", _log);
            return string.Empty; // the party's row reads itself
        }

        private string? CloseOnLeft(int direction) => direction < 0 ? Close() : null;

        private void Take(object action)
        {
            // The game's own action closes the popup and lets its time go
            // (GameMenuOverlay.ExecuteTroopAction's last step, v1.5.7).
            _returnTo = _party;
            _party = null;
            string actionText = ReflectionAccess.ReadProperty<string>(action, "ActionText", _log) ?? "action";
            ReflectionAccess.InvokeParameterlessMethod(action, "ExecuteAction", _log);
            _log.Debug($"A party's popup: took '{actionText}'.");
        }

        /// <summary>The focus left the panel, or the panel closes: an open popup goes with it.</summary>
        internal void LetGo()
        {
            _landOnAction = false;
            _returnTo = _party;
            if (_party != null)
            {
                _party = null;
                ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayClosed", _log);
            }
        }

        private List<PanelRow> PopupRows(object party)
        {
            var rows = new List<PanelRow>();
            bool name = true;
            foreach (string line in Lines(party))
            {
                string text = line;
                rows.Add(new PanelRow(
                    text: () => text,
                    adjust: CloseOnLeft,
                    refusal: () => ListNavigator.NoActionHere,
                    marks: name ? RowMarks.Heading : RowMarks.None));
                name = false;
            }

            // The actions in the game's order; a greyed-out one says the game's reason.
            foreach (object action in ReflectionAccess.ReadList(_panel, "ContextList", _log))
            {
                object entry = action;
                rows.Add(new PanelRow(
                    text: () => ReflectionAccess.ReadProperty<string>(entry, "ActionText", _log) ?? "Action",
                    adjust: CloseOnLeft,
                    activate: () => Take(entry),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(entry, "IsEnabled", _log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(entry, "Hint.HintText", _log)));
            }

            // The popup's X button (Q54).
            rows.Add(new PanelRow(text: () => "Close", adjust: CloseOnLeft, activateForResult: Close));
            return rows;
        }

        private int FocusAfterRebuild(int previous, Func<List<PanelRow>> rows)
        {
            bool opened = _landOnAction;
            object? party = _returnTo;
            _landOnAction = false;
            _returnTo = null;
            if (opened && _party != null)
            {
                return LandingRow(_party);
            }

            return party == null
                ? previous
                : rows().FindIndex(row => ReferenceEquals(row.Item?.Invoke(), party));
        }
    }
}
