using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Cursor over a live item list: skips hidden items, announces "text, position of total",
    /// clamps at edges without wrapping (wrapping disorients when you cannot see the list).
    /// Re-queries the source on every call; only the cursor position itself is state, and
    /// where the rows have identities (ListSource.Identities), which row it stands on, and where
    /// the source shows one list after another (ListSource.WhichList), in which of them.
    /// </summary>
    public sealed class ListNavigator
    {
        /// <summary>What Space says on a row with nothing behind it: a heading, and a row of a screen that says so (round 89).</summary>
        internal const string NoActionHere = "No action here.";

        /// <summary>What Space says on a row whose value Left and Right change, where it does nothing itself.</summary>
        internal const string ArrowsChangeIt = "Left and Right change it.";

        /// <summary>What Period says on a row of which there is no more to say.</summary>
        internal const string NoDetails = "No details.";

        /// <summary>What Ctrl plus Space says on a row without a second action.</summary>
        internal const string NoSecondAction = "No second action here.";

        /// <summary>The marks the heading key stops at: a heading row, or the first row of a section.</summary>
        private const RowMarks HeadingStops = RowMarks.Heading | RowMarks.SectionStart;

        private readonly ListSource _source;

        /// <summary>
        /// Where the cursor's row stood when it was seen last, an absolute index into the
        /// underlying list; -1 at the header. Of the list that is there now it is only
        /// <see cref="Place"/>.
        /// </summary>
        private int _place = -1;

        /// <summary>The list the cursor was set down in (ListSource.WhichList); null where the source has only the one.</summary>
        private object? _list;

        /// <summary>The identity of the row the cursor was set down on (ListSource.Identities); null where the list names none.</summary>
        private object? _identity;

        /// <summary>
        /// Who stood at each place then (ListSource.Identities); null where the list names
        /// none. Once the cursor's row is gone, its neighbours tell where the gap is.
        /// </summary>
        private IReadOnlyList<object?>? _rowsThen;

        public ListNavigator(ListSource source)
        {
            _source = source;
        }

        /// <summary>
        /// The cursor's place in the list that is there now; -1 at the header, and where the source
        /// shows another list than the one the cursor was set down in (round 163). Asked and not
        /// kept: where that list comes back before a key, the cursor is on its row again.
        /// </summary>
        private int Place => _place >= 0 && Equals(_list, WhichList()) ? _place : -1;

        private object? WhichList() => _source.WhichList?.Invoke();

        /// <summary>
        /// Absolute index of the focused item; -1 when nothing is focused: at the header,
        /// where the row the cursor stood on is gone (round 122), and in another list (round 163).
        /// </summary>
        public int CurrentIndex => FindCurrent();

        /// <summary>
        /// Whether the row the cursor stood on has left the list (round 158): the cursor is in the
        /// gap it left, until an arrow takes it on, or its screen does (ScreenDescriptor.GoesOnWhenItsRowGoes).
        /// </summary>
        public bool RowIsGone => Place >= 0 && !GetVisibleIndices().Contains(FindCurrent());

        /// <summary>
        /// True when no row stands above the cursor: at the header, on the first visible
        /// item, or in the gap that the first one left (computed live).
        /// </summary>
        public bool IsAtTop => CountVisibleBefore(GetVisibleIndices(), PlaceNow(FindCurrent())) == 0;

        /// <summary>How many rows the list shows now, counted live (for the unattended tour, round 131).</summary>
        public int VisibleCount => GetVisibleIndices().Count;

        /// <summary>
        /// The cursor's place among the rows the list shows now, from 0; -1 at the header, and
        /// where the row under the cursor is gone or hidden (for the unattended tour, round 131).
        /// </summary>
        public int VisiblePosition
        {
            get
            {
                int current = FindCurrent();
                return current < 0 ? -1 : GetVisibleIndices().IndexOf(current);
            }
        }

        /// <summary>
        /// Whether the list has a row that way of the cursor's, down (+1) or up (-1): for an
        /// arrow that is held (round 149). None at the header, and where the cursor's row is gone.
        /// </summary>
        public bool HasRowBeside(int direction)
        {
            List<int> visible = GetVisibleIndices();
            int position = visible.IndexOf(FindCurrent());
            return position >= 0 && position + direction >= 0 && position + direction < visible.Count;
        }

        /// <summary>Whether Left and Right move along a scale on the cursor's row (RowMarks.Scale).</summary>
        public bool IsOnAScale => IsMarked(FindCurrent(), RowMarks.Scale);

        public string MoveNext() => Move(+1);

        public string MovePrevious() => Move(-1);

        /// <summary>
        /// Moves to the header position above the first item — the seat of the screen's
        /// own text (the caller announces it; this list knows only items). Down from
        /// here enters the list at item one.
        /// </summary>
        public void MoveToHeader()
        {
            _place = -1;
            _list = null;
            _identity = null;
            _rowsThen = null;
        }

        /// <summary>Focus the last visible item and compose its announcement (the End key).</summary>
        public string MoveToLast()
        {
            List<int> visible = GetVisibleIndices();
            if (visible.Count == 0)
            {
                return RowWords.EmptyList();
            }

            StandOn(visible[visible.Count - 1]);
            return ComposeAnnouncement(visible, visible.Count - 1);
        }

        /// <summary>True when any visible row is a heading or opens a section: the heading key has somewhere to go.</summary>
        public bool HasHeadings => _source.MarksAt != null && GetVisibleIndices().Exists(FindHeadingStops());

        /// <summary>
        /// The heading key (round 95, the user's design): focus the next heading after
        /// the cursor (direction +1) or the previous one before it (-1) and compose its
        /// announcement. Null when there is none in that direction; the cursor stays.
        /// From the header position, forward starts at the top.
        /// </summary>
        public string? MoveToHeading(int direction)
        {
            if (_source.MarksAt == null)
            {
                return null;
            }

            List<int> visible = GetVisibleIndices();
            Predicate<int> isHeadingStop = FindHeadingStops();
            int current = FindCurrent();
            int position = visible.IndexOf(current);
            if (position < 0)
            {
                // The header position, or a row that vanished: the rows before the cursor's
                // place are behind it, the rest ahead.
                position = CountVisibleBefore(visible, PlaceNow(current)) - 1;
                if (direction < 0)
                {
                    position++;
                }
            }

            for (int i = position + direction; i >= 0 && i < visible.Count; i += direction)
            {
                if (isHeadingStop(visible[i]))
                {
                    StandOn(visible[i]);
                    return ComposeAnnouncement(visible, i);
                }
            }

            return null;
        }

        /// <summary>
        /// Focus the heading of that name, wherever the cursor stands, and compose its announcement
        /// (round 162). Null when no heading has it; the cursor stays. A heading over a part that is
        /// empty goes on after its name, as in "Traits, none", and is found by the name alone.
        /// </summary>
        public string? MoveToHeading(string name)
        {
            if (_source.MarksAt == null)
            {
                return null;
            }

            List<int> visible = GetVisibleIndices();
            Predicate<int> isHeadingStop = FindHeadingStops();
            int position = visible.FindIndex(index => isHeadingStop(index) && IsNamed(_source.TextAt(index), name));
            if (position < 0)
            {
                return null;
            }

            StandOn(visible[position]);
            return ComposeAnnouncement(visible, position);
        }

        /// <summary>
        /// Focus the row with this identity, wherever the cursor stands, and compose its
        /// announcement (round 164). Null when no row that shows has it; the cursor stays.
        /// </summary>
        public string? MoveToRow(object identity)
        {
            List<int> visible = GetVisibleIndices();
            int position = visible.IndexOf(Find(_source.Identities?.Invoke() ?? Array.Empty<object?>(), identity));
            if (position < 0)
            {
                return null;
            }

            StandOn(visible[position]);
            return ComposeAnnouncement(visible, position);
        }

        private static bool IsNamed(string heading, string name) =>
            heading == name || heading.StartsWith(name + ", ", StringComparison.Ordinal);

        /// <summary>
        /// Tells the rows the heading key stops at, for one walk over the list. A hand-built
        /// list is made anew at every read, so its marks are read in one go.
        /// </summary>
        private Predicate<int> FindHeadingStops()
        {
            IReadOnlyList<RowMarks>? all = _source.AllMarks?.Invoke();
            return index =>
            {
                RowMarks marks = all == null ? _source.MarksAt!(index) : index < all.Count ? all[index] : RowMarks.None;
                return (marks & HeadingStops) != 0;
            };
        }

        /// <summary>Focus the item at a zero-based visible position without announcing.</summary>
        public bool TryFocusVisiblePosition(int visiblePosition)
        {
            List<int> visible = GetVisibleIndices();
            if (visiblePosition < 0 || visiblePosition >= visible.Count)
            {
                return false;
            }

            StandOn(visible[visiblePosition]);
            return true;
        }

        /// <summary>Focus the item at an absolute index without announcing; false when it is not visible.</summary>
        public bool TryFocusIndex(int absoluteIndex)
        {
            if (!GetVisibleIndices().Contains(absoluteIndex))
            {
                return false;
            }

            StandOn(absoluteIndex);
            return true;
        }

        public string ReadCurrent() => Read(FindCurrent());

        /// <summary>The announcement of a row wherever the cursor stands; the cursor stays.</summary>
        public string Read(int index)
        {
            List<int> visible = GetVisibleIndices();
            if (visible.Count == 0)
            {
                return RowWords.EmptyList();
            }

            int position = visible.IndexOf(index);
            if (position < 0)
            {
                return RowWords.NothingFocused();
            }

            return ComposeAnnouncement(visible, position);
        }

        /// <summary>
        /// Where the screen's main row stands (RowMarks.MainAction); null when the list has
        /// none. It is a screen's last row as a rule, so the search starts at the end.
        /// </summary>
        public int? FindMainRow()
        {
            List<int> visible = GetVisibleIndices();
            int place = visible.FindLastIndex(IsMainRow);
            return place < 0 ? null : visible[place];
        }

        public bool IsMainRow(int index) => IsMarked(index, RowMarks.MainAction);

        private bool IsMarked(int index, RowMarks mark) =>
            index >= 0 && _source.MarksAt != null && (_source.MarksAt(index) & mark) != 0;

        /// <summary>The game's own sound for this row's button (ListSource.SoundAt); null when the click will do.</summary>
        public string? SoundAt(int index) => index < 0 ? null : _source.SoundAt?.Invoke(index);

        /// <summary>What Enter does on the row itself (ListSource.EnterAt), not run; null where Enter is the screen's.</summary>
        public Func<string?>? EnterAt(int index) => index < 0 ? null : _source.EnterAt?.Invoke(index);

        /// <summary>
        /// From the screen's main row, and from no other, the cursor goes to the row with this
        /// identity, without a word (ScreenDescriptor.PopupClosedRow).
        /// </summary>
        public void LeaveMainRow(object identity)
        {
            int row = IsMainRow(FindCurrent()) ? Find(0, identity) : -1;
            if (row >= 0)
            {
                StandOn(row);
            }
        }

        public ActivationResult Activate() => Activate(FindCurrent());

        /// <summary>Activates a row wherever the cursor stands; the cursor stays.</summary>
        /// <param name="beforeThePress">Run right before the row is pressed, and not at all where none is.</param>
        public ActivationResult Activate(int index, Action? beforeThePress = null)
        {
            if (!GetVisibleIndices().Contains(index))
            {
                return new ActivationResult(false, RowWords.NothingFocused(), nothingToActivate: true);
            }

            string text = _source.TextAt(index);
            if (_source.IsDisabledAt(index))
            {
                return new ActivationResult(false, DisabledRow(text, _source.DisabledReasonAt?.Invoke(index)));
            }

            string? refusal = _source.ActivationRefusalAt?.Invoke(index);
            if (string.IsNullOrWhiteSpace(refusal) && IsMarked(index, RowMarks.Heading))
            {
                // Nothing is behind a heading, whether its list says so or not (round 146).
                refusal = NoActionHere;
            }

            if (!string.IsNullOrWhiteSpace(refusal))
            {
                return new ActivationResult(false, refusal!);
            }

            beforeThePress?.Invoke();
            if (_source.ActivateForResultAt != null)
            {
                string? outcome = _source.ActivateForResultAt(index);
                if (outcome != null)
                {
                    return new ActivationResult(true, outcome, speak: true);
                }
            }

            _source.ActivateAt(index);
            return new ActivationResult(true, text);
        }

        /// <summary>
        /// The row under the cursor, or the one given, for a key that acts on it later (round
        /// 122): where that row stands by then, wherever the cursor went; -1 once it is gone, or
        /// its list is.
        /// </summary>
        public Func<int> Remember(int? index = null)
        {
            int place = index ?? FindCurrent();
            object? list = WhichList();
            object? identity = place < 0 ? null : IdentityAt(place);
            return () => Equals(list, WhichList()) ? Find(place, identity) : -1;
        }

        /// <summary>The cursor is set down on a row: its list and its place, who stands there, and who stands around it.</summary>
        private void StandOn(int index)
        {
            _place = index;
            _list = WhichList();
            _rowsThen = _source.Identities?.Invoke();
            _identity = IdentityIn(_rowsThen, index);
        }

        private object? IdentityAt(int index) => IdentityIn(_source.Identities?.Invoke(), index);

        private static object? IdentityIn(IReadOnlyList<object?>? identities, int index) =>
            identities != null && index < identities.Count ? identities[index] : null;

        /// <summary>
        /// Where the row under the cursor stands now; -1 at the header, or when that row is
        /// gone. Looked up at each key and not when the list changes: the game empties a list
        /// and fills it again while it rebuilds, and a row missing for a moment is not gone.
        /// </summary>
        private int FindCurrent()
        {
            int place = Place;
            IReadOnlyList<object?>? rows = place < 0 ? null : _source.Identities?.Invoke();
            int found = Find(rows, place, _identity);
            if (found >= 0)
            {
                _place = found;
                _rowsThen = rows;
            }

            return found;
        }

        /// <summary>
        /// The cursor's place in the list as it is now, from what FindCurrent has just found:
        /// its row's, or where that row is gone that of the gap it left; -1 at the header.
        /// </summary>
        private int PlaceNow(int current) => current >= 0 || Place < 0 ? current : FindGap();

        /// <summary>
        /// Where the gap is that the cursor's row left (round 147): below the nearest of the
        /// rows that stood above it and are still there. The number of its old place does not
        /// tell: what Space gives to the other side of a trade opens a row there, that side
        /// stands above, and the gap slid up by one. A row that has come in right above the
        /// next one that was there before ends the list above, so the gap is below it too; a
        /// row that was further down and has filled the hole, as the smithy's bag does it,
        /// comes after the gap. The old place, where nobody is left who stood there.
        /// </summary>
        private int FindGap()
        {
            IReadOnlyList<object?>? now = _source.Identities?.Invoke();
            if (now == null || _rowsThen == null)
            {
                return _place;
            }

            int above = -1;
            for (int then = _place - 1; then >= 0 && above < 0; then--)
            {
                above = Find(now, then, _rowsThen[then]);
            }

            for (int row = above + 1; row < now.Count; row++)
            {
                bool hasComeSince = now[row] != null && Find(_rowsThen, now[row]) < 0;
                if (!hasComeSince)
                {
                    return row;
                }
            }

            return above < 0 ? _place : above + 1;
        }

        private int Find(int place, object? identity) =>
            Find(place < 0 ? null : _source.Identities?.Invoke(), place, identity);

        /// <summary>
        /// Where the row stands that was at this place; -1 when it is gone, and for the
        /// header. A list that names identities is searched for the row, so a row that moved
        /// is followed and another one in its old place is never taken for it. Where the list names
        /// nobody, the place is the row, unless that row had an identity: then it went with every
        /// other that had one (round 163, the mod's own row behind a menu's options).
        /// </summary>
        private static int Find(IReadOnlyList<object?>? identities, int place, object? identity)
        {
            if (identities == null)
            {
                return identity == null ? place : -1;
            }

            return place < identities.Count && Equals(identities[place], identity) ? place : Find(identities, identity);
        }

        /// <summary>The place of the row with this identity; -1 when none has it, and for a row that has none of its own.</summary>
        private static int Find(IReadOnlyList<object?> identities, object? identity)
        {
            for (int i = 0; identity != null && i < identities.Count; i++)
            {
                if (Equals(identities[i], identity))
                {
                    return i;
                }
            }

            return -1;
        }

        private string Move(int direction)
        {
            List<int> visible = GetVisibleIndices();
            if (visible.Count == 0)
            {
                return RowWords.EmptyList();
            }

            int target;
            int current = FindCurrent();
            if (Place < 0)
            {
                target = 0; // First interaction lands on the first visible item, in both directions.
            }
            else
            {
                int currentPosition = visible.IndexOf(current);
                if (currentPosition >= 0)
                {
                    target = Clamp(currentPosition + direction, 0, visible.Count - 1);
                }
                else
                {
                    // The focused item vanished (list shrank or item hid). Land on the item now
                    // occupying the neighborhood rather than jumping to an edge.
                    int itemsBeforeCurrent = CountVisibleBefore(visible, PlaceNow(current));
                    int approximatePosition = direction > 0 ? itemsBeforeCurrent : itemsBeforeCurrent - 1;
                    target = Clamp(approximatePosition, 0, visible.Count - 1);
                }
            }

            StandOn(visible[target]);
            return ComposeAnnouncement(visible, target);
        }

        private string ComposeAnnouncement(List<int> visible, int position)
        {
            int absoluteIndex = visible[position];
            string text = _source.TextAt(absoluteIndex);
            string disabled = _source.IsDisabledAt(absoluteIndex)
                ? DescribeDisabled(absoluteIndex)
                : string.Empty;
            string? details = _source.DetailsAt?.Invoke(absoluteIndex);
            string rest = string.IsNullOrWhiteSpace(details) ? string.Empty : $", {details!.Trim()}";
            // The game's texts come as they are, sometimes with a space at the end.
            string row = Sentences.GoOn(text, $"{DescribeMarks(absoluteIndex)}{disabled}{rest}").TrimEnd();

            // A row that is a sentence keeps its own ending, and its position stands by
            // itself after it: a comma there gave "maintained., 1 of 2" (round 129).
            string beforeThePosition = EndsASentence(row) ? " " : ", ";
            return $"{row}{beforeThePosition}{RowWords.Position(position + 1, visible.Count)}";
        }

        /// <summary>
        /// The game's own marks as well (round 132): its Japanese and Chinese end a sentence in
        /// a full stop of their own, or in a wide exclamation or question mark.
        /// </summary>
        private static bool EndsASentence(string row) =>
            row.Length > 0 && SentenceMarks.EndsASentence(row[row.Length - 1]);

        /// <summary>The row's kind in words, right after its text: ", heading", ", submenu" (round 95).</summary>
        private string DescribeMarks(int absoluteIndex)
        {
            RowMarks marks = _source.MarksAt?.Invoke(absoluteIndex) ?? RowMarks.None;
            string words = string.Empty;
            if ((marks & RowMarks.Heading) != 0)
            {
                words += ", " + RowWords.Heading();
            }

            if ((marks & RowMarks.Submenu) != 0)
            {
                words += ", " + RowWords.Submenu();
            }

            return words;
        }

        /// <summary>
        /// ", disabled" — with the reason when the source knows it (a blind player cannot
        /// hover for the tooltip). Trailing period trimmed so the position readout flows.
        /// </summary>
        private string DescribeDisabled(int absoluteIndex) =>
            DisabledWords(_source.DisabledReasonAt?.Invoke(absoluteIndex));

        /// <summary>
        /// What follows the name of a thing that cannot be used: a comma, then the word for
        /// it and the game's reason where it gives one. One wording for a row and for a
        /// choice inside a row (round 129), from RowWords.
        /// </summary>
        internal static string DisabledWords(string? reason) => ", " + RowWords.Disabled(reason);

        /// <summary>
        /// A row that cannot be used, as Space answers on it: its text, then the word for it and
        /// the game's reason. A row that is a sentence loses its period, as it does while browsing
        /// (round 154: "That sounds like a great deal., disabled" was heard).
        /// </summary>
        internal static string DisabledRow(string text, string? reason) => Sentences.GoOn(text, DisabledWords(reason));

        private List<int> GetVisibleIndices()
        {
            int count = _source.Count();
            var visible = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                if (!_source.IsHiddenAt(i))
                {
                    visible.Add(i);
                }
            }

            return visible;
        }

        private static int CountVisibleBefore(List<int> visible, int absoluteIndex)
        {
            int count = 0;
            for (int i = 0; i < visible.Count && visible[i] < absoluteIndex; i++)
            {
                count++;
            }

            return count;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }
    }
}
