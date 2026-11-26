using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Cursor over a live item list: skips hidden items, announces "text, position of total",
    /// clamps at edges without wrapping (wrapping disorients when you cannot see the list).
    /// Re-queries the source on every call; only the cursor position itself is state.
    /// </summary>
    public sealed class ListNavigator
    {
        private const string EmptyMenuAnnouncement = "Menu is empty";
        private const string NothingFocusedAnnouncement = "Nothing focused";
        private const string DisabledSuffix = ", disabled";
        private const string HeadingSuffix = ", heading";
        private const string SubmenuSuffix = ", submenu";

        /// <summary>The marks the heading key stops at: a heading row, or the first row of a section.</summary>
        private const RowMarks HeadingStops = RowMarks.Heading | RowMarks.SectionStart;

        private readonly ListSource _source;

        /// <summary>Absolute index into the underlying list; -1 before the first move.</summary>
        private int _currentAbsoluteIndex = -1;

        public ListNavigator(ListSource source)
        {
            _source = source;
        }

        /// <summary>Absolute index of the focused item; -1 when nothing is focused yet.</summary>
        public int CurrentIndex => _currentAbsoluteIndex;

        /// <summary>True when the focused item is the first visible item (computed live).</summary>
        public bool IsAtStart
        {
            get
            {
                List<int> visible = GetVisibleIndices();
                return visible.Count > 0 && visible.IndexOf(_currentAbsoluteIndex) == 0;
            }
        }

        public string MoveNext() => Move(+1);

        public string MovePrevious() => Move(-1);

        /// <summary>
        /// Moves to the header position above the first item — the seat of the screen's
        /// own text (the caller announces it; this list knows only items). Down from
        /// here enters the list at item one.
        /// </summary>
        public void MoveToHeader() => _currentAbsoluteIndex = -1;

        /// <summary>Focus the last visible item and compose its announcement (the End key).</summary>
        public string MoveToLast()
        {
            List<int> visible = GetVisibleIndices();
            if (visible.Count == 0)
            {
                return EmptyMenuAnnouncement;
            }

            _currentAbsoluteIndex = visible[visible.Count - 1];
            return ComposeAnnouncement(visible, visible.Count - 1);
        }

        /// <summary>True when any visible row is a heading or opens a section: the heading key has somewhere to go.</summary>
        public bool HasHeadings
        {
            get
            {
                if (_source.MarksAt == null)
                {
                    return false;
                }

                foreach (int index in GetVisibleIndices())
                {
                    if ((_source.MarksAt(index) & HeadingStops) != 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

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
            int position = visible.IndexOf(_currentAbsoluteIndex);
            if (position < 0)
            {
                // The header position, or a row that vanished: the rows before the cursor's
                // old place are behind it, the rest ahead.
                position = _currentAbsoluteIndex < 0 ? -1 : CountVisibleBefore(visible, _currentAbsoluteIndex) - 1;
                if (direction < 0)
                {
                    position++;
                }
            }

            for (int i = position + direction; i >= 0 && i < visible.Count; i += direction)
            {
                if ((_source.MarksAt(visible[i]) & HeadingStops) != 0)
                {
                    _currentAbsoluteIndex = visible[i];
                    return ComposeAnnouncement(visible, i);
                }
            }

            return null;
        }

        /// <summary>Focus the item at a zero-based visible position without announcing.</summary>
        public bool TryFocusVisiblePosition(int visiblePosition)
        {
            List<int> visible = GetVisibleIndices();
            if (visiblePosition < 0 || visiblePosition >= visible.Count)
            {
                return false;
            }

            _currentAbsoluteIndex = visible[visiblePosition];
            return true;
        }

        /// <summary>Focus the item at an absolute index without announcing; false when it is not visible.</summary>
        public bool TryFocusIndex(int absoluteIndex)
        {
            if (!GetVisibleIndices().Contains(absoluteIndex))
            {
                return false;
            }

            _currentAbsoluteIndex = absoluteIndex;
            return true;
        }

        public string ReadCurrent()
        {
            List<int> visible = GetVisibleIndices();
            if (visible.Count == 0)
            {
                return EmptyMenuAnnouncement;
            }

            int position = visible.IndexOf(_currentAbsoluteIndex);
            if (position < 0)
            {
                return NothingFocusedAnnouncement;
            }

            return ComposeAnnouncement(visible, position);
        }

        public ActivationResult Activate()
        {
            List<int> visible = GetVisibleIndices();
            int position = visible.IndexOf(_currentAbsoluteIndex);
            if (position < 0)
            {
                return new ActivationResult(false, NothingFocusedAnnouncement, nothingToActivate: true);
            }

            string text = _source.TextAt(_currentAbsoluteIndex);
            if (_source.IsDisabledAt(_currentAbsoluteIndex))
            {
                return new ActivationResult(false, text + DescribeDisabled(_currentAbsoluteIndex));
            }

            string? refusal = _source.ActivationRefusalAt?.Invoke(_currentAbsoluteIndex);
            if (!string.IsNullOrWhiteSpace(refusal))
            {
                return new ActivationResult(false, refusal!);
            }

            if (_source.ActivateForResultAt != null)
            {
                string? outcome = _source.ActivateForResultAt(_currentAbsoluteIndex);
                if (outcome != null)
                {
                    return new ActivationResult(true, outcome, speak: true);
                }
            }

            _source.ActivateAt(_currentAbsoluteIndex);
            return new ActivationResult(true, text);
        }

        private string Move(int direction)
        {
            List<int> visible = GetVisibleIndices();
            if (visible.Count == 0)
            {
                return EmptyMenuAnnouncement;
            }

            int target;
            if (_currentAbsoluteIndex < 0)
            {
                target = 0; // First interaction lands on the first visible item, in both directions.
            }
            else
            {
                int currentPosition = visible.IndexOf(_currentAbsoluteIndex);
                if (currentPosition >= 0)
                {
                    target = Clamp(currentPosition + direction, 0, visible.Count - 1);
                }
                else
                {
                    // The focused item vanished (list shrank or item hid). Land on the item now
                    // occupying the neighborhood rather than jumping to an edge.
                    int itemsBeforeCurrent = CountVisibleBefore(visible, _currentAbsoluteIndex);
                    int approximatePosition = direction > 0 ? itemsBeforeCurrent : itemsBeforeCurrent - 1;
                    target = Clamp(approximatePosition, 0, visible.Count - 1);
                }
            }

            _currentAbsoluteIndex = visible[target];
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
            return $"{text}{DescribeMarks(absoluteIndex)}{disabled}{rest}, {position + 1} of {visible.Count}";
        }

        /// <summary>The row's kind in words, right after its text: ", heading", ", submenu" (round 95).</summary>
        private string DescribeMarks(int absoluteIndex)
        {
            RowMarks marks = _source.MarksAt?.Invoke(absoluteIndex) ?? RowMarks.None;
            string words = string.Empty;
            if ((marks & RowMarks.Heading) != 0)
            {
                words += HeadingSuffix;
            }

            if ((marks & RowMarks.Submenu) != 0)
            {
                words += SubmenuSuffix;
            }

            return words;
        }

        /// <summary>
        /// ", disabled" — with the reason when the source knows it (a blind player cannot
        /// hover for the tooltip). Trailing period trimmed so the position readout flows.
        /// </summary>
        private string DescribeDisabled(int absoluteIndex)
        {
            string? reason = _source.DisabledReasonAt?.Invoke(absoluteIndex);
            return string.IsNullOrEmpty(reason)
                ? DisabledSuffix
                : $"{DisabledSuffix}: {reason!.TrimEnd('.', ' ')}";
        }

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
