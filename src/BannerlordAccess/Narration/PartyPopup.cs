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
    ///
    /// A panel that is a screen of the mod's own has to be gone before an action can open something
    /// of the game's (round 160). It passes what runs the action once it has closed.
    /// </summary>
    internal sealed class PartyPopup
    {
        /// <summary>
        /// The one action that opens nothing, as the game tells its actions apart
        /// (MenuOverlayContextList, v1.5.7). Only the army's panel offers it, to the army's leader,
        /// and the game says in its message log that the party has left.
        /// </summary>
        private const string Dismissal = "ArmyDismiss";

        private readonly object _panel;
        private readonly LogService _log;
        private readonly Action<Func<bool>>? _later;

        /// <summary>The party whose popup is open; null while none is.</summary>
        private object? _party;

        /// <summary>Where that party's row stood in the panel: a dismissed one leaves its place to the next.</summary>
        private int _place;

        // Where the next rebuild stands: on the popup's first action once it opened, on
        // the party's row once it closed, also where the focus left the panel.
        private bool _landOnAction;
        private object? _returnTo;

        /// <param name="panel">The panel's view model, which holds the popup's actions.</param>
        /// <param name="later">
        /// Keeps what opens something until the panel has closed, and runs it then; what it runs
        /// says whether the game did it. Left out, all runs at once.
        /// </param>
        internal PartyPopup(object panel, LogService log, Action<Func<bool>>? later = null)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _later = later;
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

        /// <summary>A party's row on the panel. Space on it opens the popup, and Ctrl plus Period the page of the party's leader.</summary>
        internal PanelRow RowOf(object party, Func<string> text) => new PanelRow(
            text: text,
            item: () => _later == null ? party : new PartyWhosePageWaits(party, _later, _log),
            activateForResult: () => Open(party));

        /// <summary>
        /// A party as Ctrl plus Period finds it on a panel that closes before the game opens
        /// something: the key calls the method that the game's own party has, and the page waits for
        /// the close, as the popup's actions do.
        /// </summary>
        private sealed class PartyWhosePageWaits
        {
            private readonly Action<Func<bool>> _later;
            private readonly LogService _log;

            internal PartyWhosePageWaits(object party, Action<Func<bool>> later, LogService log)
            {
                Party = party;
                _later = later;
                _log = log;
            }

            internal object Party { get; }

            public void ExecuteOpenEncyclopedia() =>
                _later(() => ReflectionAccess.InvokeParameterlessMethod(Party, nameof(ExecuteOpenEncyclopedia), _log));
        }

        /// <summary>What stands behind a row of the panel: for a party the game's own.</summary>
        private static object? ItemOf(PanelRow row)
        {
            object? item = row.Item?.Invoke();
            return item is PartyWhosePageWaits waits ? waits.Party : item;
        }

        /// <summary>
        /// The popup's lines, top to bottom (GameMenuOverlay's popup, v1.5.7): the name, then
        /// the description's lines, then how far the party is. A party's description starts with
        /// what it is doing, blank while it stays in a settlement; its power and location are
        /// blank there. The location has words only for a party on its way to the army or to a
        /// battle. The game joins each label to its value as "Food : 0", tidied to "Food: 0".
        /// </summary>
        private List<string> Lines(object party)
        {
            var lines = new List<string> { ReflectionAccess.ReadProperty<string>(party, "NameText", _log) ?? "Party" };
            foreach (string property in new[] { "DescriptionText", "LocationText" })
            {
                string text = ReflectionAccess.ReadProperty<string>(party, property, _log) ?? string.Empty;
                foreach (string line in text.Split('\n'))
                {
                    if (line.Trim().Length > 0)
                    {
                        lines.Add(LabelValue.Tidy(line));
                    }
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

        /// <summary>
        /// The game's click on a party's portrait. Choosing it holds the game's time, and only the
        /// game's own open call makes every close let it go again
        /// (KnownScreens.CreateSettlementPeopleSource, TalkTo).
        /// </summary>
        private void Click(object party)
        {
            ReflectionAccess.InvokeParameterlessMethod(party, "ExecuteSetAsContextMenuItem", _log);
            ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayOpened", _log);
        }

        private string Open(object party)
        {
            Click(party);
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

        /// <summary>
        /// Space on an action, and what to say: nothing of its own where the game did it, so that
        /// the row the cursor comes back to reads itself. Null where the action waits for the panel
        /// to close: the popup stays as it is until then, and what the action opens speaks for itself.
        /// </summary>
        private string? Take(object party, object action)
        {
            if (_later != null && !IsDismissal(action))
            {
                _later(() =>
                {
                    // The popup closed with the panel. The game's action asks whose popup is open.
                    Click(party);
                    return Run(action);
                });
                return null;
            }

            _returnTo = _party;
            _party = null;
            return Run(action) ? string.Empty : QuestionWords.DidNotWork;
        }

        /// <summary>
        /// The game's own action, which closes the popup and lets its time go as its last step
        /// (GameMenuOverlay.ExecuteTroopAction, v1.5.7). One that failed did not come so far. False
        /// for that; the log says why.
        /// </summary>
        private bool Run(object action)
        {
            string actionText = ReflectionAccess.ReadProperty<string>(action, "ActionText", _log) ?? "action";
            bool ran = ReflectionAccess.InvokeParameterlessMethod(action, "ExecuteAction", _log);
            if (!ran)
            {
                ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayClosed", _log);
            }

            _log.Debug($"A party's popup: took '{actionText}'.");
            return ran;
        }

        private bool IsDismissal(object action) => ReflectionAccess.ReadPropertyAsText(action, "Identifier", _log) == Dismissal;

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
                    activateForResult: () => Take(party, entry),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(entry, "IsEnabled", _log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(entry, "Hint.HintText", _log),
                    marks: IsDismissal(entry) ? RowMarks.AnsweredByTheGame : RowMarks.None));
            }

            // The popup's X button (Q54).
            rows.Add(new PanelRow(text: () => "Close", adjust: CloseOnLeft, activateForResult: Close));
            return rows;
        }

        private int FocusAfterRebuild(int previous, Func<List<PanelRow>> buildRows)
        {
            bool opened = _landOnAction;
            object? party = _returnTo;
            _landOnAction = false;
            _returnTo = null;
            if (opened && _party != null)
            {
                _place = previous;
                return LandingRow(_party);
            }

            if (party == null)
            {
                return previous;
            }

            List<PanelRow> rows = buildRows();
            int row = rows.FindIndex(candidate => ReferenceEquals(ItemOf(candidate), party));
            return row >= 0 ? row : Math.Min(_place, rows.Count - 1);
        }
    }
}
