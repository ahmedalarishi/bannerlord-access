using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The popup of a portrait, which stands in the place of the panel it was opened from (round 118,
    /// the owner's design: Q45, Q54 and Q55). The game's panels with portraits share it, as they share
    /// their base class (GameMenuOverlay, read from the game's code, v1.5.7).
    ///
    /// Space on a party opens the game's own popup, reads its name and its lines, and stands on its
    /// first action. Left, its Close row, one of its actions, or the focus leaving the panel closes
    /// it again (<see cref="ListInAListsPlace"/>): the game holds its time still while a portrait's
    /// popup is open. A person has the same popup, and Space takes its first action at once
    /// (<see cref="TakeTheFirstAction"/>).
    ///
    /// A panel that is a screen of the mod's own has to be gone before an action can open something
    /// of the game's (round 160). It passes what runs the action once it has closed.
    /// </summary>
    internal sealed class PortraitPopup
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

        /// <summary>The popup's lines and actions, in the place of the panel's list while a party's popup is open.</summary>
        private readonly ListInAListsPlace _popup;

        /// <param name="panel">The panel's view model, which holds the popup's actions.</param>
        /// <param name="later">
        /// Keeps what opens something until the panel has closed, and runs it then; what it runs
        /// says whether the game did it. Left out, all runs at once.
        /// </param>
        internal PortraitPopup(object panel, LogService log, Action<Func<bool>>? later = null)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _later = later;
            _popup = new ListInAListsPlace(CloseInTheGame);
        }

        /// <summary>The panel's list, with the popup in its place while one is open.</summary>
        /// <param name="panelRows">The panel's own rows, a party's made by <see cref="RowOf"/>.</param>
        internal ListSource InThePlaceOf(Func<List<PanelRow>> panelRows) => _popup.ToSource(panelRows, PopupRows, LandingRow, ItemOf);

        /// <summary>A party's row on the panel. Space on it opens the popup, and Ctrl plus Period the page of the party's leader.</summary>
        internal PanelRow RowOf(object party, Func<string> text) => new PanelRow(
            text: text,
            item: () => _later == null ? party : new PartyWhosePageWaits(party, _later, _log),
            activateForResult: () => Open(party));

        /// <summary>
        /// A party as Ctrl plus Period finds it on a panel that closes before the game opens
        /// something: the page waits for the close, as the popup's actions do.
        /// </summary>
        private sealed class PartyWhosePageWaits : IPageThatWaits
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

            /// <summary>The game gives a portrait another pointer only where a click opens a page (GameMenuPartyItemVM.RefreshProperties, read from the game's code, v1.5.7).</summary>
            public bool OpenLater()
            {
                if (string.IsNullOrEmpty(ReflectionAccess.ReadProperty<string>(Party, "EncyclopediaCursorEffect", _log)))
                {
                    return false;
                }

                _later(() => ReflectionAccess.InvokeParameterlessMethod(Party, "ExecuteOpenEncyclopedia", _log));
                return true;
            }
        }

        /// <summary>What stands behind a row of the panel: for a party the game's own.</summary>
        private static object? ItemOf(PanelRow row) => row.Item?.Invoke() is object item ? PortraitOf(item) : null;

        /// <summary>The game's own portrait behind a party's item, whether its page waits or not. Any other item is itself.</summary>
        internal static object PortraitOf(object item) => item is PartyWhosePageWaits waits ? waits.Party : item;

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
        /// The game's click on a portrait. Choosing it holds the game's time
        /// (OnCharacterPortraitPopUpOpened). Every close, the end of an action among them, goes
        /// through a gate (_closedHandled) that only the game's own open call opens, and which its
        /// popup makes as it comes up (GameMenuOverlay, read from the game's code, v1.5.7). Without
        /// that call the time stayed held for good (round 59).
        /// </summary>
        private void Click(object portrait)
        {
            ReflectionAccess.InvokeParameterlessMethod(portrait, "ExecuteSetAsContextMenuItem", _log);
            ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayOpened", _log);
        }

        /// <summary>
        /// Space on a person: the first action of their popup, which goes to them and talks, without
        /// the popup being read first. Null where the game did it, and what comes speaks for itself.
        /// Otherwise what keeps it from being done, as the popup's button has it (round 164): greyed
        /// out with the game's reason, or no button at all, as for somebody held prisoner.
        /// </summary>
        internal string? TakeTheFirstAction(object person)
        {
            Click(person);
            object? first = ReflectionAccess.ReadList(_panel, "ContextList", _log).FirstOrDefault();
            if (first != null && ReflectionAccess.ReadProperty<bool>(first, "IsEnabled", _log))
            {
                return Run(first) ? null : QuestionWords.DidNotWork;
            }

            CloseInTheGame();
            return first == null ? ListNavigator.NoActionHere : ListNavigator.DisabledRow(TextOf(first), WhyDisabled(first));
        }

        private string TextOf(object action) => ReflectionAccess.ReadProperty<string>(action, "ActionText", _log) ?? "Action";

        private string? WhyDisabled(object action) => ReflectionAccess.ReadPropertyAsText(action, "Hint.HintText", _log);

        private string Open(object party)
        {
            Click(party);
            _popup.Open(party);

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

        private void CloseInTheGame() => ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayClosed", _log);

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

            _popup.GoBack();
            return Run(action) ? string.Empty : QuestionWords.DidNotWork;
        }

        /// <summary>
        /// The game's own action, which closes the popup and lets its time go as its last step
        /// (GameMenuOverlay.ExecuteTroopAction, v1.5.7). One that failed did not come so far. False
        /// for that; the log says why.
        /// </summary>
        private bool Run(object action)
        {
            string text = TextOf(action);
            bool ran = ReflectionAccess.InvokeParameterlessMethod(action, "ExecuteAction", _log);
            if (!ran)
            {
                CloseInTheGame();
            }

            _log.Debug($"A portrait's popup: took '{text}'.");
            return ran;
        }

        private bool IsDismissal(object action) => ReflectionAccess.ReadPropertyAsText(action, "Identifier", _log) == Dismissal;

        /// <summary>The focus left the panel, or the panel closes: an open popup goes with it.</summary>
        internal void LetGo() => _popup.LetGo();

        private List<PanelRow> PopupRows(object party)
        {
            var rows = new List<PanelRow>();
            bool name = true;
            foreach (string line in Lines(party))
            {
                string text = line;
                rows.Add(new PanelRow(
                    text: () => text,
                    adjust: _popup.CloseOnLeft,
                    refusal: () => ListNavigator.NoActionHere,
                    marks: name ? RowMarks.Heading : RowMarks.None));
                name = false;
            }

            // The actions in the game's order; a greyed-out one says the game's reason.
            foreach (object action in ReflectionAccess.ReadList(_panel, "ContextList", _log))
            {
                object entry = action;
                rows.Add(new PanelRow(
                    text: () => TextOf(entry),
                    adjust: _popup.CloseOnLeft,
                    activateForResult: () => Take(party, entry),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(entry, "IsEnabled", _log),
                    disabledReason: () => WhyDisabled(entry),
                    item: ScreenRows.Details(() => TooltipReader.ReadHint(entry, "Hint.HintText", _log))));
            }

            // The popup's X button (Q54).
            rows.Add(new PanelRow(text: () => "Close", adjust: _popup.CloseOnLeft, activateForResult: _popup.Close));
            return rows;
        }
    }
}
