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
    /// popup is open. A person's is the same since round 165, by the owner's choice: until then Space
    /// took its first action at once, and the others were never heard of.
    ///
    /// A panel that is a screen of the mod's own has to be gone before an action can open something
    /// of the game's (round 160). It passes what runs the action once it has closed.
    /// </summary>
    internal sealed class PortraitPopup
    {
        /// <summary>
        /// The actions that open nothing, as the game tells its actions apart
        /// (MenuOverlayContextList and GameMenuOverlay.ExecuteTroopAction, read from the game's code,
        /// v1.5.7): a party is dismissed from the player's army, the player's party joins the army of a
        /// person, or takes a companion along. The panel stays in front of the player then. What any
        /// other opens is a screen, a talk or a scene, and speaks for itself.
        /// </summary>
        private static readonly string[] OpenNothing = { "ArmyDismiss", "JoinArmy", "TakeToParty" };

        private readonly object _panel;
        private readonly LogService _log;
        private readonly Action<Func<bool>>? _later;

        /// <summary>The popup's lines and actions, in the place of the panel's list while a portrait's popup is open.</summary>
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
        /// <param name="panelRows">The panel's own rows, a portrait's made by <see cref="RowOf"/>.</param>
        internal ListSource InThePlaceOf(Func<List<PanelRow>> panelRows) => _popup.ToSource(panelRows, PopupRows, LandingRow, ItemOf);

        /// <summary>
        /// A portrait's row on the panel. Space on it opens the popup, and Ctrl plus Period the page
        /// of the person, or of the party's leader. The portrait is the row's identity: the game keeps
        /// the one of everybody who is still there when others come or go, also while time runs
        /// (SettlementMenuOverlayVM.InitLists and ArmyMenuOverlayVM.UpdateLists, read from the game's
        /// code, v1.5.7). So every other row of such a panel has an identity too.
        /// </summary>
        internal PanelRow RowOf(object portrait, Func<string> text, RowMarks marks = RowMarks.None) => new PanelRow(
            text: text,
            item: () => _later == null ? portrait : new PartyWhosePageWaits(portrait, _later, _log),
            activateForResult: () => Open(portrait),
            marks: marks,
            identity: portrait);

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

        /// <summary>What stands behind a row of the panel: for a portrait the game's own.</summary>
        private static object? ItemOf(PanelRow row) => row.Item?.Invoke() is object item ? PortraitOf(item) : null;

        /// <summary>The game's own portrait behind a party's item, whether its page waits or not. Any other item is itself.</summary>
        internal static object PortraitOf(object item) => item is PartyWhosePageWaits waits ? waits.Party : item;

        /// <summary>
        /// The popup's lines, top to bottom (OverlayPopup.xml and GameMenuPartyItemVM, read from the
        /// game's files, v1.5.7), each with what the mouse shows over it. The name, the description,
        /// a notable's power, the location, and a person's quests.
        ///
        /// A party's description starts with what it is doing, blank while it stays in a settlement,
        /// and its location has words only on its way to the army or to a battle. A person's
        /// description is one line, who they are, and is empty for the few that the game calls special.
        /// The game joins each label to its value as "Food : 0", tidied to "Food: 0". A label that no
        /// value follows, as where the game knows no place for somebody, is left out.
        /// </summary>
        private List<(string Text, Func<string?>? More)> Lines(object portrait)
        {
            var lines = new List<(string Text, Func<string?>? More)> { (ReflectionAccess.ReadProperty<string>(portrait, "NameText", _log) ?? "Portrait", null) };
            foreach (string property in new[] { "DescriptionText", "PowerText", "LocationText" })
            {
                string text = ReflectionAccess.ReadProperty<string>(portrait, property, _log) ?? string.Empty;
                foreach (string line in text.Split('\n').Select(LabelValue.Tidy))
                {
                    if (line.Length > 0 && !line.EndsWith(":", StringComparison.Ordinal))
                    {
                        lines.Add((line, null));
                    }
                }
            }

            foreach (object marker in QuestsListedFor(portrait))
            {
                object quest = marker;
                if (KnownScreens.QuestInWords(quest, _log) is string line)
                {
                    lines.Add((line, () => TooltipReader.ReadHint(quest, "QuestHint.HintText", _log)));
                }
            }

            return lines;
        }

        /// <summary>
        /// A person's quests as their popup lists them: those of the pictures on their portrait, in
        /// that order. The game empties the panel's own list at each portrait and fills it for a
        /// person alone who is not held prisoner (SettlementMenuOverlayVM.ExecuteOnSetAsActiveContextMenuItem,
        /// read from the game's code, v1.5.7); on the army's panel it is never filled. It has a picture
        /// and a title for each. What the picture means is said as on the portrait, so that one is read.
        /// </summary>
        private List<object> QuestsListedFor(object portrait) =>
            ReflectionAccess.ReadList(_panel, "IssueList", _log).Count > 0
                ? ReflectionAccess.ReadList(portrait, "Quests", _log)
                : new List<object>();

        /// <summary>Space stands on the first action, or on the last line where there is none (Q55).</summary>
        private int LandingRow(object portrait)
        {
            int lines = Lines(portrait).Count;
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

        private string TextOf(object action) => ReflectionAccess.ReadProperty<string>(action, "ActionText", _log) ?? "Action";

        private string? WhyDisabled(object action) => ReflectionAccess.ReadPropertyAsText(action, "Hint.HintText", _log);

        private string Open(object portrait)
        {
            Click(portrait);
            _popup.Open(portrait);

            // The lines above the row Space stands on, read as sentences; that row then
            // reads itself.
            List<string> above = Lines(portrait).Take(LandingRow(portrait)).Select(line => SentenceMarks.TrimFullStops(line.Text, ' ')).ToList();
            return above.Count == 0 ? string.Empty : string.Join(". ", above) + ".";
        }

        private void CloseInTheGame() => ReflectionAccess.InvokeParameterlessMethod(_panel, "ExecuteOnOverlayClosed", _log);

        /// <summary>
        /// Space on an action, and what to say. Null where it opens something, which speaks for
        /// itself: the list stays as it is until that has the focus, or until the panel has closed
        /// where it has to close first, and goes with it (<see cref="LetGo"/>). An action that opens
        /// nothing leaves the player on the panel, so its row reads itself, or the one in its place.
        /// </summary>
        private string? Take(object portrait, object action)
        {
            bool opensNothing = OpenNothing.Contains(ReflectionAccess.ReadPropertyAsText(action, "Identifier", _log));
            if (_later != null && !opensNothing)
            {
                _later(() =>
                {
                    // The popup closed with the panel. The game's action asks whose popup is open.
                    Click(portrait);
                    return Run(action);
                });
                return null;
            }

            bool ran = Run(action);
            if (ran && !opensNothing)
            {
                return null;
            }

            // The game's popup makes this close behind every action. The settlement's panel makes its
            // lists anew with it, and only then is somebody gone from them who was taken along.
            _popup.Close();
            return ran ? string.Empty : QuestionWords.DidNotWork;
        }

        /// <summary>
        /// The game's own action, which lets the time of the popup go as its last step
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

        /// <summary>The focus left the panel, or the panel closes: an open popup goes with it.</summary>
        internal void LetGo() => _popup.LetGo();

        private List<PanelRow> PopupRows(object portrait)
        {
            var rows = new List<PanelRow>();
            foreach ((string text, Func<string?>? more) in Lines(portrait))
            {
                rows.Add(new PanelRow(
                    text: () => text,
                    adjust: _popup.CloseOnLeft,
                    refusal: () => ListNavigator.NoActionHere,
                    item: more == null ? null : ScreenRows.Details(more),
                    marks: rows.Count == 0 ? RowMarks.Heading : RowMarks.None));
            }

            // The actions in the game's order; a greyed-out one says the game's reason.
            foreach (object action in ReflectionAccess.ReadList(_panel, "ContextList", _log))
            {
                object entry = action;
                rows.Add(new PanelRow(
                    text: () => TextOf(entry),
                    adjust: _popup.CloseOnLeft,
                    activateForResult: () => Take(portrait, entry),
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
