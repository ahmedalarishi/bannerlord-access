using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Browsing and per-item gestures: arrows, Home and End, Left and Right adjustments, companion back, Period inspection, the alternate action, Ctrl+Period encyclopedia jumps, and panel focus cycling.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// Ctrl+Period: open the encyclopedia page of the focused person or troop
        /// (round 63, user design — the sighted click-the-name affordance). A declared
        /// ItemEncyclopediaMethod is invoked on the item; otherwise the unambiguous
        /// ExecuteOpenEncyclopedia is tried tolerantly (the people panel has it), then
        /// a declared link property opens through the game's own GoToLink. The opened
        /// page announces itself. A row without one says so, on every screen and whatever the
        /// reason (round 164): nothing is behind the row, or the game has no page for what is. The
        /// place above the first row is no row, and the key does nothing there.
        /// </summary>
        public void OpenEncyclopediaForCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || !IsOnARow(context))
            {
                return;
            }

            object? item = ItemInFocus(context);
            if (item == null || !OpensItsPage(context, item))
            {
                _screenReader.Announce(EngineWords.NoEncyclopediaEntry, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>False where the game has no page for the item. What keeps it from opening one that there is, is said here.</summary>
        private bool OpensItsPage(NarrationContext context, object item)
        {
            // Declared hooks first (computed link, then static path), then the
            // tolerant default method — so a screen's own wiring always wins.
            if (_openEncyclopediaLink != null)
            {
                string? link = null;
                if (context.Descriptor.ItemEncyclopediaLink != null)
                {
                    link = ReflectionAccess.Guard<string?>(_log, "encyclopedia link delegate", null,
                        () => context.Descriptor.ItemEncyclopediaLink(item, _log));
                }
                else if (context.Descriptor.ItemEncyclopediaLinkProperty != null)
                {
                    link = ReflectionAccess.ReadProperty<string>(
                        item, context.Descriptor.ItemEncyclopediaLinkProperty, _log);
                }

                if (!string.IsNullOrEmpty(link))
                {
                    OpenEncyclopediaPage(link!, item.GetType().Name);
                    return true;
                }
            }

            if (item is IPageThatWaits page)
            {
                return page.OpenLater();
            }

            // The game's method answers nothing, and for a caravan it does nothing. The page it
            // opens has attached by its end, as one opened by its link has.
            string method = context.Descriptor.ItemEncyclopediaMethod ?? "ExecuteOpenEncyclopedia";
            NarrationContext? topBefore = NewestContext;
            if (!ReflectionAccess.TryInvokeParameterlessMethod(item, method, _log))
            {
                return false;
            }

            PurgeDeadContexts();
            if (ReferenceEquals(topBefore, NewestContext))
            {
                _log.Debug($"No encyclopedia page came of {method} on {item.GetType().Name}.");
                return false;
            }

            _playActivationSound?.Invoke();
            _log.Debug($"Encyclopedia opened via {method} on {item.GetType().Name}.");
            return true;
        }

        /// <summary>
        /// Ctrl+Period on the campaign map (round 158): the page of what the player chose there, by
        /// the game's link to it, as no row of a screen is behind it. No link is no entry.
        /// </summary>
        public void OpenEncyclopediaPage(string? link)
        {
            if (string.IsNullOrEmpty(link) || _openEncyclopediaLink == null)
            {
                _screenReader.Announce(EngineWords.NoEncyclopediaEntry, AnnouncementPriority.Interrupt);
                return;
            }

            PurgeDeadContexts();
            OpenEncyclopediaPage(link!, "the campaign map");
        }

        /// <summary>
        /// The game's jump to a page, once there is a link and the start gave a way to jump. The page
        /// the game loads attaches synchronously (LoadMovie inside GoToLink); a jump the game
        /// took without a page following is reported, never left silent (round 87, the prisoner
        /// rows).
        /// </summary>
        private void OpenEncyclopediaPage(string link, string from)
        {
            NarrationContext? topBefore = NewestContext;
            string? refusal = ReflectionAccess.Guard<string?>(
                _log, "encyclopedia link", null, () => _openEncyclopediaLink!(link));
            if (refusal != null)
            {
                _log.Debug($"Encyclopedia link refused: {refusal} ({link}).");
                _screenReader.Announce(refusal, AnnouncementPriority.Interrupt);
                return;
            }

            PurgeDeadContexts();
            NarrationContext? topAfter = NewestContext;
            if (ReferenceEquals(topBefore, topAfter))
            {
                _log.Warn($"Encyclopedia link taken by the game but no page attached: {link}.");
                _screenReader.Announce(EngineWords.TheEncyclopediaDidNotOpen, AnnouncementPriority.Interrupt);
                return;
            }

            _playActivationSound?.Invoke();
            _log.Debug($"Encyclopedia opened via link on {from}: {link}.");
        }

        public void MoveNext()
        {
            _arrowStep = null;
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (TryGridGesture(context, grid => grid.MoveDown()))
            {
                return;
            }

            AnnounceMoveResult(context, navigator => navigator.MoveNext());
            _arrowStep = new ArrowStep(context, said: null);
        }

        public void MovePrevious()
        {
            _arrowStep = null;
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (TryGridGesture(context, grid => grid.MoveUp()))
            {
                return;
            }

            // The screen's own text is a real position ABOVE the first item (user
            // design): Up from the first item — or from nowhere — lands on it and reads
            // it; Down re-enters the list at item one. List-less screens keep their
            // full re-read (hint included) on every arrow.
            if (IsListUsable(context) && context.Navigator!.IsAtTop)
            {
                context.Navigator.MoveToHeader();
                ReadTheScreensText(context);
                return;
            }

            AnnounceMoveResult(context, navigator => navigator.MovePrevious());
            _arrowStep = new ArrowStep(context, said: null);
        }

        /// <summary>
        /// Home: jump to the header position and read the screen's text; on list-less
        /// screens, the usual full re-read.
        /// </summary>
        public void FocusHeader()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (IsListUsable(context))
            {
                context.Navigator!.MoveToHeader();
                ReadTheScreensText(context);
                return;
            }

            ReadTheScreensText(context, withItsHint: !context.Descriptor.RereadWithoutHint);
        }

        /// <summary>The screen's own text, read again for the player.</summary>
        private void ReadTheScreensText(NarrationContext context, bool withItsHint = false) => _screenReader.Announce(
            Sentences.Join(BuildAttachParts(context, includeHint: withItsHint, includeScreenName: RereadSpeaksName(context))),
            AnnouncementPriority.Interrupt);

        /// <summary>End: jump to the last item; on list-less screens, the usual full re-read.</summary>
        public void FocusLast()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || IsGridActive(context))
            {
                return;
            }

            AnnounceMoveResult(context, navigator => navigator.MoveToLast());
        }

        /// <summary>
        /// The heading key (round 95, the user's design): the next heading of a screen
        /// that has headings — the clan screen's Finances, Parties, Fiefs — read as the
        /// row it is, with the row's focus run as on any landing. At the last one it
        /// says so and stays. A screen without headings, without a list, or with its
        /// grid in focus gets nothing, not even speech: the same key is the letter h in
        /// every name field.
        /// </summary>
        public void FocusNextHeading() => FocusHeading(+1);

        /// <summary>Shift plus the heading key: the previous heading.</summary>
        public void FocusPreviousHeading() => FocusHeading(-1);

        private void FocusHeading(int direction)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || IsGridActive(context) || !IsListUsable(context)
                || !ReflectionAccess.Guard(_log, "heading check", false, () => context.Navigator!.HasHeadings))
            {
                return;
            }

            string? line = ReflectionAccess.Guard<string?>(
                _log, "heading move", null, () => context.Navigator!.MoveToHeading(direction));
            if (line == null)
            {
                _screenReader.Announce(EngineWords.NoMoreHeadings, AnnouncementPriority.Interrupt);
                return;
            }

            line = ReadAfterTheGamesChoice(context, line!);
            _screenReader.Announce(
                ComposeItemAnnouncement(context, context.Navigator!.CurrentIndex, line), AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// The screen that has just come up was opened for one of its parts, as the character sheet
        /// is by the notice of a trait (round 162, the owner's wish): the cursor begins at that
        /// part's heading, which is said behind the screen's name and keys. It is the newest screen,
        /// whether the game has given it its keyboard yet or not: that comes a frame later. A screen
        /// without such a heading stays at its top, and the log says so.
        /// </summary>
        public void BeginAtTheHeading(string heading)
        {
            PurgeDeadContexts();
            NarrationContext? context = NewestContext;
            string? line = context?.Navigator == null
                ? null
                : ReflectionAccess.Guard<string?>(_log, "move to a heading by its name", null, () => context.Navigator.MoveToHeading(heading));
            if (line == null)
            {
                _log.Warn($"The screen '{context?.Descriptor.ScreenName ?? "none"}' has no heading '{heading}': it begins at its top.");
                return;
            }

            SayWhereItBegins(context!, line);
        }

        /// <summary>
        /// The cursor begins at the row the screen names, where it names one (ScreenDescriptor.RowToBeginAt,
        /// round 164). A row that is gone, as after a talk that took somebody out of the party, leaves
        /// the screen at its top.
        /// </summary>
        private void BeginAtItsRow(NarrationContext context)
        {
            object? row = ReflectionAccess.Guard<object?>(
                _log, "row to begin at", null, () => context.Descriptor.RowToBeginAt?.Invoke(context.ViewModel, _log));
            if (row == null)
            {
                return;
            }

            string? line = ReflectionAccess.Guard<string?>(_log, "move to a row by its identity", null, () => context.Navigator?.MoveToRow(row));
            if (line == null)
            {
                _log.Debug($"The screen '{context.Descriptor.ScreenName}' has no row {row} any more: it begins at its top.");
                return;
            }

            SayWhereItBegins(context, line);
        }

        /// <summary>The row or the heading that a screen begins at, said behind its introduction.</summary>
        private void SayWhereItBegins(NarrationContext context, string line)
        {
            line = ReadAfterTheGamesChoice(context, line);
            _screenReader.Announce(
                ComposeItemAnnouncement(context, context.Navigator!.CurrentIndex, line), AnnouncementPriority.High);
        }

        /// <summary>The screen on top, whether it has the keyboard or not.</summary>
        private NarrationContext? NewestContext => _contexts.Count > 0 ? _contexts[_contexts.Count - 1] : null;

        private bool IsListUsable(NarrationContext context)
        {
            return context.Navigator != null
                && ReflectionAccess.Guard(_log, "list emptiness check", 0, () => context.Source?.Count() ?? 0) > 0;
        }

        private static bool IsGridActive(NarrationContext context) => context.Grid != null && context.GridActive;

        /// <summary>
        /// A gesture that belongs to the context's grid cursor (round 78): when the
        /// screen has a grid and the board, not its control list, holds focus, the
        /// grid's spoken result is announced and the list is left alone.
        /// </summary>
        private bool TryGridGesture(NarrationContext context, Func<GridNavigator, string> gesture)
        {
            if (!IsGridActive(context))
            {
                return false;
            }

            TheGameActsNow();
            string result = ReflectionAccess.Guard(
                _log, "grid gesture", EngineWords.TheBoardCouldNotBeRead, () => gesture(context.Grid!));
            _screenReader.Announce(result, BehindTheGame);
            return true;
        }

        public void ReadCurrent()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (TryGridGesture(context, grid => grid.Read()))
            {
                return;
            }

            AnnounceMoveResult(context, navigator => navigator.ReadCurrent());
        }

        /// <summary>
        /// Left/Right: adjust the focused option's value and announce the new value.
        /// On screens whose history lives in a companion bar (encyclopedia pages),
        /// Left goes back a page instead.
        /// </summary>
        public void AdjustCurrent(int direction, int magnitude = 1)
        {
            _arrowStep = null;
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (TryGridGesture(context, grid => direction < 0 ? grid.MoveLeft() : grid.MoveRight()))
            {
                return;
            }

            if (direction < 0 && TryCompanionBack(context))
            {
                return;
            }

            if (direction > 0 && context.Descriptor.RightActivatesItem && context.Navigator != null)
            {
                ActivateItemOn(context);
                return;
            }

            StepValue(context, direction, magnitude);
        }

        /// <summary>One step of the value under the cursor, or through a list's levels, and the words for what it came to.</summary>
        /// <param name="saidBefore">For an arrow that is held: what its last step said. The same again is the end of the scale, and is not said.</param>
        /// <returns>Whether a held arrow can go on from here.</returns>
        private bool StepValue(NarrationContext context, int direction, int magnitude, string? saidBefore = null)
        {
            if (context.AdjustAt == null || context.Navigator == null)
            {
                return false;
            }

            // Drilling out of a group needs no focused item; value adjustment does.
            if (context.Navigator.CurrentIndex < 0 && !context.Descriptor.AdjustRebuildsList)
            {
                return false;
            }

            // Asked before the step: Right can open a list that begins with an amount.
            bool onAScale = context.Navigator.IsOnAScale;

            // Only screens that OPT IN see magnified steps (round 66: barter gold in
            // hundreds and thousands) — everywhere else Shift/Ctrl leave Left/Right
            // exactly as they were.
            int step = context.Descriptor.AdjustMagnitudes ? direction * magnitude : direction;
            TheGameActsNow(cutsOff: false);
            string? newValueText = StepOfTheRow(context, step, out int gone);
            if (newValueText == null)
            {
                return false;
            }

            if (context.Descriptor.AdjustRebuildsList && context.Source != null)
            {
                newValueText = RestartBrowsing(context, context.Navigator.CurrentIndex, newValueText) ?? newValueText;
                IsSaidAsItIs(context); // the answer says what the list turned into, a hero of the character sheet's too
            }

            _arrowStep = onAScale ? new ArrowStep(context, newValueText, gone) : null;
            if (newValueText == saidBefore)
            {
                return false;
            }

            _screenReader.Announce(newValueText, BehindTheGame);
            return onAScale;
        }

        /// <summary>
        /// The list now shows a different level (a drill on Left or Right, a popup opened
        /// on Space): browsing restarts fresh, at the header unless the source names the
        /// row to stand on (Left out of a clan panel returns to the row it opened from).
        /// Returns what to say: an outcome changed in place speaks for itself, an empty
        /// one reads the row landed on, and a move to another row reads that row after
        /// whatever the source said. Null when there is no outcome and the cursor stayed.
        /// </summary>
        /// <param name="previous">
        /// Where the row that brought the other level up stands in the list that is there now. In
        /// another list it stands nowhere (ListSource.WhichList), so the row that the cursor comes to
        /// is another one, also in the same place.
        /// </param>
        private string? RestartBrowsing(NarrationContext context, int previous, string? outcome)
        {
            ListSource source = context.Source!;
            context.Navigator = new ListNavigator(source);
            int focus = source.FocusIndexAfterRebuild == null
                ? -1
                : ReflectionAccess.Guard(_log, "focus after rebuild", -1, () => source.FocusIndexAfterRebuild(previous));
            if (focus < 0 || !context.Navigator.TryFocusIndex(focus))
            {
                return outcome;
            }

            bool stayed = focus == previous;
            if (string.IsNullOrEmpty(outcome))
            {
                return outcome == null && stayed ? null : context.Navigator.ReadCurrent();
            }

            return stayed
                ? outcome
                : Sentences.Join(new List<string> { outcome!, context.Navigator.ReadCurrent() });
        }

        /// <summary>
        /// Left on a screen that declares a back companion: invoke its back method.
        /// True when this press was handled (even as an honest refusal).
        /// </summary>
        private bool TryCompanionBack(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            if (descriptor.BackCompanionName == null || descriptor.BackMethod == null)
            {
                return false;
            }

            if (_companions.TryGetValue(descriptor.BackCompanionName, out CompanionEntry companion)
                && ReflectionAccess.Guard(_log, "companion liveness probe", false, companion.IsAlive))
            {
                if (descriptor.BackEnabledProperty != null
                    && !ReflectionAccess.ReadProperty<bool>(
                        companion.ViewModel, descriptor.BackEnabledProperty, _log))
                {
                    _screenReader.Announce(EngineWords.NothingToGoBackTo, AnnouncementPriority.Interrupt);
                    return true;
                }

                if (ReflectionAccess.InvokeParameterlessMethod(
                        companion.ViewModel, descriptor.BackMethod, _log))
                {
                    // Silent on success: the restored page announces itself via the
                    // movie swap; the click confirms the press.
                    _playActivationSound?.Invoke();
                    return true;
                }
            }
            else
            {
                _log.Warn($"Back requested but companion '{descriptor.BackCompanionName}' is not available.");
            }

            _screenReader.Announce(EngineWords.NothingToGoBackTo, AnnouncementPriority.Interrupt);
            return true;
        }

        /// <summary>
        /// The controls on top of a page's list: the buttons of its companion (the encyclopedia's
        /// Forward), then the search it declares, by the search's name (round 150). Their state is
        /// read live: a dead or missing companion, or a false enabled flag, reads as disabled and
        /// refuses activation.
        /// </summary>
        private List<PanelRow> ControlRowsOf(ScreenDescriptor descriptor)
        {
            PanelRow Control(string label, Func<bool> isDisabled, Action activate) => new PanelRow(
                () => label,
                activate: activate,
                disabled: () => ReflectionAccess.Guard(_log, "companion entry state", true, isDisabled),
                identity: label);

            var rows = new List<PanelRow>();
            foreach (var entry in descriptor.CompanionListEntries ?? Array.Empty<(string Label, string Companion, string Method, string? EnabledProperty)>())
            {
                rows.Add(Control(
                    entry.Label,
                    () => !TryGetLiveCompanion(entry.Companion, out object companion)
                        || (entry.EnabledProperty != null
                            && !ReflectionAccess.ReadProperty<bool>(companion, entry.EnabledProperty, _log)),
                    () =>
                    {
                        if (TryGetLiveCompanion(entry.Companion, out object companion))
                        {
                            ReflectionAccess.InvokeParameterlessMethod(companion, entry.Method, _log);
                        }
                    }));
            }

            string? searchCompanion = descriptor.BackCompanionName;
            if (descriptor.Search != null && searchCompanion != null)
            {
                rows.Add(Control(
                    descriptor.Search.ScreenName,
                    () => !TryGetLiveCompanion(searchCompanion, out _),
                    () => TryOpenSearch()));
            }

            return rows;
        }

        /// <summary>
        /// The game's list with the mod's own rows around it: the controls (Forward, Search) on top,
        /// where a page without a list gets a list of just these, and the screen's added row behind.
        /// </summary>
        private ListSource? WithTheModsRows(ScreenDescriptor descriptor, object viewModel, ListSource? source)
        {
            List<PanelRow> controls = ControlRowsOf(descriptor);
            if (controls.Count > 0)
            {
                ListSource onTop = PanelRow.ToSource(() => controls);
                source = source == null ? onTop : ListsInOne.Join(onTop, source, _log);
            }

            if (descriptor.AddedRow != null)
            {
                ListSource behind = descriptor.AddedRow.ListOn(viewModel, _log);
                source = source == null ? behind : ListsInOne.Join(source, behind, _log);
            }

            return source;
        }

        /// <summary>The companion of that name, while the game keeps it alive.</summary>
        private bool TryGetLiveCompanion(string name, out object viewModel)
        {
            viewModel = null!;
            if (_companions.TryGetValue(name, out CompanionEntry companion)
                && ReflectionAccess.Guard(_log, "companion liveness probe", false, companion.IsAlive))
            {
                viewModel = companion.ViewModel;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether the screen in front has numbers of its own for F1. Over the map the key is
        /// then the screen's, and the map's date rests (MapStatusHotkeys).
        /// </summary>
        public bool HasASummary => PeekAvailableTop()?.Descriptor.ScreenSummary != null;

        /// <summary>F1: the screen's numbers in one line (ScreenSummary); a screen without them ignores the key.</summary>
        public void ReadSummary()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            Func<object, LogService, string?>? compose = context?.Descriptor.ScreenSummary;
            if (compose == null)
            {
                return;
            }

            string? summary = ReflectionAccess.Guard<string?>(
                _log, "screen summary", null, () => compose(context!.ViewModel, _log));
            if (!string.IsNullOrWhiteSpace(summary))
            {
                _screenReader.Announce(summary!, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Period: read the focused item's full inspection — the hover tooltip a
        /// sighted player gets (item stats on the trade screen). Every row of such a screen
        /// answers, also one with nothing behind it, such as a heading or a button (round 164).
        /// Screens without an inspector ignore the key, and so does the place above the first row.
        /// </summary>
        public void InspectCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || context.Descriptor.ItemInspect == null)
            {
                return;
            }

            // A board inspects as a whole (round 78): the screen's ViewModel is the item.
            bool isOnABoard = IsGridActive(context);
            if (!isOnABoard && !IsOnARow(context))
            {
                return;
            }

            object? item = isOnABoard ? context.ViewModel : ItemInFocus(context);
            string? inspection = item == null ? null : ReflectionAccess.Guard<string?>(_log, "item inspection", null,
                () => context.Descriptor.ItemInspect(item, _log));
            _screenReader.Announce(inspection ?? ListNavigator.NoDetails, AnnouncementPriority.Interrupt);
        }

        /// <summary>Whether the cursor is on a row of the list: not above the first one, not where a row has gone, and not on a board.</summary>
        private static bool IsOnARow(NarrationContext context) =>
            context.Source != null && context.Navigator != null && context.Navigator.CurrentIndex >= 0 && !IsGridActive(context);

        /// <summary>What the row under the cursor hands over, read anew; null for one with nothing behind it.</summary>
        private object? ItemInFocus(NarrationContext context) => ReflectionAccess.Guard<object?>(
            _log, "item in focus", null, () => context.Source?.ItemAt?.Invoke(context.Navigator!.CurrentIndex));

        /// <summary>
        /// U and Ctrl plus Space: the row's second action, beyond what Space does (equip and
        /// unequip on the trade screen). On a row without one they do nothing.
        /// </summary>
        /// <param name="saysIfThereIsNone">
        /// The key says so then (round 164), as Space does on a row without an action. False for
        /// the letter, which is also typed into text fields.
        /// </param>
        public void AlternateActivateCurrentItem(bool saysIfThereIsNone = false)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || !IsOnARow(context))
            {
                return;
            }

            TheGameActsNow(cutsOff: false);
            string? answer = DoTheSecondActionOf(context);
            if (answer != null)
            {
                _playActivationSound?.Invoke();
                _screenReader.Announce(answer, BehindTheGame);
            }
            else if (saysIfThereIsNone)
            {
                _screenReader.Announce(ListNavigator.NoSecondAction, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// The second action of the row under the cursor, and its answer; null where there is none,
        /// and one that failed says that it did. The source's own per-row handler wins: rows built in
        /// a source closure can consult the HOST (the trade screen's equipment-set mode, round 66).
        /// A null result falls through to the descriptor's per-item action.
        /// </summary>
        private string? DoTheSecondActionOf(NarrationContext context)
        {
            string? answer = ReflectionAccess.Guard<string?>(_log, "row alternate action", QuestionWords.DidNotWork,
                () => context.Source!.AlternateAt?.Invoke(context.Navigator!.CurrentIndex));
            Func<object, LogService, string?>? ofTheScreen = context.Descriptor.ItemAlternateAction;
            return answer == null && ofTheScreen != null && ItemInFocus(context) is object item
                ? ReflectionAccess.Guard<string?>(_log, "alternate item action", QuestionWords.DidNotWork, () => ofTheScreen(item, _log))
                : answer;
        }

        /// <summary>
        /// Backspace: puts the row's default back, where it has one (round 153, the keys of the
        /// mod's Controls tab), and says what came of it. A row without one leaves the key alone,
        /// without a word.
        /// </summary>
        public void PutBackCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context?.Source?.PutBackAt == null || context.Navigator == null
                || context.Navigator.CurrentIndex < 0 || IsGridActive(context))
            {
                return;
            }

            string? answer = ReflectionAccess.Guard<string?>(_log, "row put back", null,
                () => context.Source.PutBackAt(context.Navigator.CurrentIndex));
            if (answer != null)
            {
                _screenReader.Announce(answer, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// The dedicated panel-focus gesture (Slash): moves between a screen and its side
        /// panels, also where Tab is left to the game (settlement menus, where Tab is the
        /// game's leave key), and on to the list that the screen adds behind them.
        /// </summary>
        public void CyclePanelFocus(int direction)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (context.Grid != null && IsListUsable(context))
            {
                // A board with a control list (round 78): Slash toggles between the two
                // surfaces of the same screen before it cycles across stacked contexts.
                // What it says on either side is the grid's own.
                context.GridActive = !context.GridActive;
                if (context.GridActive)
                {
                    _screenReader.Announce(context.Grid.Name, AnnouncementPriority.Interrupt);
                }
                else
                {
                    context.Navigator!.MoveToHeader();
                    _screenReader.Announce(context.Grid.ListName, AnnouncementPriority.Interrupt);
                }

                return;
            }

            CycleContextFocus(context, direction);
        }

        /// <summary>
        /// From what has the keys to the next side panel; behind the last one, to the list of the
        /// mod's own that the screen adds (ScreenDescriptor.FurtherList); or back to the screen
        /// the panels stand beside. Nowhere else to go: it stays put silently.
        /// </summary>
        private void CycleContextFocus(NarrationContext focused, int direction)
        {
            int next = FindBeside(focused, direction);
            bool panelsAreThrough = direction > 0 && (next < 0 || !_contexts[next].Descriptor.IsAuxiliary);
            if ((panelsAreThrough && OpenFurtherList()) || next < 0)
            {
                return;
            }

            NarrationContext context = _contexts[next];
            FocusOn(context);
            // Entering a list always starts at the top (user rule): a panel
            // revisited via Tab must not resume at a stale position.
            context.Navigator?.MoveToHeader();
            var words = new List<string>();
            if (context.Descriptor.IsAuxiliary)
            {
                // Auxiliary panels attach silently, so their hint speaks here instead.
                words.Add(context.Descriptor.ScreenName);
                words.AddRange(Hint(context));
            }
            else
            {
                // A screen without a spoken name answers with its own title (round 94).
                words.Add(RestoredName(context) ?? context.Descriptor.ScreenName);
            }

            _screenReader.Announce(Sentences.Finish(Sentences.Join(words)), AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Where the next one stands that is side by side with what has the keys; -1 for none. One
        /// with nothing to browse (the people panel after everyone leaves) is passed by: focusing
        /// it would strand the player on an empty list.
        /// </summary>
        private int FindBeside(NarrationContext focused, int direction)
        {
            int from = _contexts.IndexOf(focused);
            for (int step = 1; step < _contexts.Count; step++)
            {
                int place = (((from - (direction * step)) % _contexts.Count) + _contexts.Count) % _contexts.Count;
                if (StandsBesideTheScreen(_contexts[place]))
                {
                    return place;
                }
            }

            return -1;
        }

        /// <summary>Whether this is the screen in charge or a panel beside it, with something to browse.</summary>
        private bool StandsBesideTheScreen(NarrationContext context)
        {
            bool hasItems = context.Source != null
                && ReflectionAccess.Guard(_log, "focus item count", 0, () => context.Source.Count()) > 0;
            return IsSideBySide(context) && context.IsAvailable() && hasItems;
        }

        /// <summary>Opens the list that the screen in charge adds behind its panels; false where it adds none, or that has nothing in it.</summary>
        private bool OpenFurtherList()
        {
            FurtherList? further = ScreenInCharge()?.Descriptor.FurtherList;
            if (further == null || ReflectionAccess.Guard<string?>(_log, "list behind the panels", null, () => further.NameNow) == null)
            {
                return false;
            }

            further.Open();
            return true;
        }

        /// <summary>
        /// True for the screen in charge and for its side panels. Everything else on the
        /// stack is covered, and what covers it keeps the keys (round 122): from the window
        /// with a finished weapon, Tab reached the smithy underneath, where the next Enter
        /// forged again.
        /// </summary>
        private bool IsSideBySide(NarrationContext context)
        {
            NarrationContext? screen = ScreenInCharge();
            return screen != null
                && (ReferenceEquals(context, screen) || context.Descriptor.SidePanelOf == screen.Descriptor.ScreenName);
        }

        /// <summary>The screen in charge: the topmost that is no side panel. None where no screen is up.</summary>
        private NarrationContext? ScreenInCharge() =>
            _contexts.FindLast(other => !other.Descriptor.IsAuxiliary && other.IsAvailable());

        private void MoveOrReread(Func<ListNavigator, string> navigatorAction)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            AnnounceMoveResult(context, navigatorAction);
        }

        /// <summary>
        /// The row under the cursor has left the list of a screen that declares it
        /// (ScreenDescriptor.GoesOnWhenItsRowGoes): the cursor goes on to the row that took its
        /// place, and that one is said, behind what was said of the row that went. With no row
        /// left it is the screen's own text.
        /// </summary>
        private void GoOnFromARowThatWent()
        {
            NarrationContext? context = Top;
            if (context?.Navigator == null || !context.Descriptor.GoesOnWhenItsRowGoes || !context.IsAvailable()
                || !ReflectionAccess.Guard(_log, "row under the cursor", false, () => context.Navigator.RowIsGone))
            {
                return;
            }

            if (!IsListUsable(context))
            {
                context.Navigator.MoveToHeader();
            }

            AnnounceMoveResult(context, navigator => navigator.MoveNext(), AnnouncementPriority.High);
        }

        private void AnnounceMoveResult(
            NarrationContext context, Func<ListNavigator, string> navigatorAction, AnnouncementPriority priority = AnnouncementPriority.Interrupt)
        {
            // A list-less screen, or one whose list is currently empty (a conversation line
            // with no choices), re-reads its live content instead of saying "Menu is empty".
            // The hint stays included here: arrows are a deliberate review gesture and the
            // hint says how to proceed. A screen may leave it out (RereadWithoutHint).
            bool listUsable = IsListUsable(context);
            string announcement;
            if (listUsable)
            {
                string moveText = ReadAfterTheGamesChoice(context, navigatorAction(context.Navigator!));
                announcement = ComposeItemAnnouncement(context, context.Navigator!.CurrentIndex, moveText);
            }
            else
            {
                announcement = Sentences.Join(BuildAttachParts(context, includeHint: !context.Descriptor.RereadWithoutHint, includeScreenName: RereadSpeaksName(context)));
            }

            _screenReader.Announce(announcement, priority);
        }

        /// <summary>
        /// The row the cursor reached, as it reads once the game has followed the cursor
        /// (InvokeItemFocusMethod). Round 152, from the owner's log: the kingdom screen's rows
        /// were read before the game chose them, so a policy lacked "selected", and its count
        /// was the one before the choice changed the panel. Where nothing follows the cursor,
        /// the words of the move stand as they are.
        /// </summary>
        private string ReadAfterTheGamesChoice(NarrationContext context, string moveText)
        {
            return InvokeItemFocusMethod(context) ? context.Navigator!.ReadCurrent() : moveText;
        }

        /// <summary>
        /// Descriptors can bind a per-item method to focus (a save's ExecuteSelection), so
        /// the game's own selection follows our browsing and its native keys act on the
        /// focused row. Items without the method are skipped quietly (group headers).
        /// Whether the game was asked to follow: then the row may read otherwise now.
        /// </summary>
        private bool InvokeItemFocusMethod(NarrationContext context)
        {
            bool followed = false;
            if (context.Source?.FocusAt != null && context.Navigator != null && context.Navigator.CurrentIndex >= 0)
            {
                ListSource source = context.Source;
                int index = context.Navigator.CurrentIndex;
                followed = ReflectionAccess.Guard(_log, "row focus", false, () =>
                {
                    source.FocusAt(index);
                    return true;
                });
            }

            string? method = context.Descriptor.ItemFocusMethod;
            if (method == null || context.Source?.ItemAt == null || context.Navigator == null
                || context.Navigator.CurrentIndex < 0)
            {
                return followed;
            }

            object? item = ReflectionAccess.Guard<object?>(
                _log, "focus item read", null, () => context.Source.ItemAt(context.Navigator.CurrentIndex));
            if (item != null)
            {
                followed |= ReflectionAccess.TryInvokeParameterlessMethod(item, method, _log);
            }

            return followed;
        }

        /// <summary>
        /// Appends the item's detail properties when it is the current selection: the spoken
        /// equivalent of detail text that stays visible for a selected option.
        /// </summary>
        private string ComposeItemAnnouncement(NarrationContext context, int index, string baseText)
        {
            if ((context.Descriptor.ItemDetailProperties.Count == 0 && context.Descriptor.ItemDetailList == null)
                || context.Descriptor.ItemSelectedProperty == null
                || context.Source?.ItemAt == null
                || index < 0)
            {
                return baseText;
            }

            object? item = context.Source.ItemAt(index);
            if (item == null
                || !ReflectionAccess.ReadProperty<bool>(item, context.Descriptor.ItemSelectedProperty, _log))
            {
                return baseText;
            }

            var parts = new List<string> { baseText };
            AppendItemProperties(parts, context, index, context.Descriptor.ItemDetailProperties);
            if (context.Descriptor.ItemDetailList is (string list, string text))
            {
                parts.AddRange(ReflectionAccess.ReadList(item, list, _log)
                    .ConvertAll(detail => ReflectionAccess.ReadPropertyAsText(detail, text, _log) ?? string.Empty));
            }

            return Sentences.Join(parts);
        }

        private void AppendItemProperties(
            List<string> parts, NarrationContext context, int index, IReadOnlyList<string> propertyNames)
        {
            if (propertyNames.Count == 0 || context.Source?.ItemAt == null || index < 0)
            {
                return;
            }

            object? item = context.Source.ItemAt(index);
            foreach (string propertyName in propertyNames)
            {
                string? detail = ReflectionAccess.ReadProperty<string>(item, propertyName, _log);
                if (!string.IsNullOrEmpty(detail))
                {
                    parts.Add(detail!);
                }
            }
        }
    }
}
