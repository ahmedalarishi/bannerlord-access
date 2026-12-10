using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Left and Right through the choices of one of the game's selectors, one choice a
    /// press, a choice that cannot be chosen included (round 129, the owner's ruling for
    /// the campaign start screen). Read from the game's code, v1.5.7: SelectorVM lists
    /// every choice, SelectorItemVM.CanBeSelected says which are open, and its Hint holds
    /// the game's reason for a closed one. The game's two arrow methods step over a closed
    /// choice, and its dropdown shows that choice greyed.
    ///
    /// The walk has a place of its own only while it stands on a closed choice, because
    /// the game cannot stand there. Everything the game says is read anew on every press.
    /// A choice that can be chosen is chosen by the game's own arrow method, and the
    /// caller then reads what the game has.
    /// </summary>
    internal sealed class SelectorWalk
    {
        private readonly LogService _log;

        // The closed choice the walk stands on, and what that place belongs to: the
        // selector, and the choice the game had when the walk left it. No selector: the
        // walk stands on the game's own choice.
        private object? _selector;
        private int _chosenThen;
        private int _place;

        public SelectorWalk(LogService log)
        {
            _log = log;
        }

        /// <summary>
        /// The cursor landed on a row, or a row was read again. A row says the game's
        /// choice, so the walk starts from that choice.
        /// </summary>
        public void StartOver() => _selector = null;

        /// <summary>
        /// One press. The line of the closed choice the walk now stands on, or null when it
        /// stands on the game's own choice, changed or not: the caller reads that one the
        /// way it reads the row's value.
        /// </summary>
        public string? Step(object? selector, int direction)
        {
            List<object> choices = ReflectionAccess.ReadList(selector, "ItemList", _log);
            int count = choices.Count;
            int chosen = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", _log);

            // A place is good for one choice of the game's. Once the game has moved its
            // choice, the walk starts from where the game stands.
            bool onAClosedChoice = _selector != null && ReferenceEquals(_selector, selector)
                && _chosenThen == chosen && _place >= 0 && _place < count;
            int from = onAClosedChoice ? _place : chosen;
            StartOver();
            if (selector == null || count == 0 || direction == 0)
            {
                return null;
            }

            int step = direction > 0 ? 1 : -1;
            int target = from < 0 || from >= count
                ? (step > 0 ? 0 : count - 1)
                : (from + step + count) % count;
            if (target == chosen)
            {
                return null;
            }

            // Closed is what the game calls closed. A choice that does not say, because
            // the read failed, is left to the game's own arrow, which steps as it always did.
            object choice = choices[target];
            bool closed = ReflectionAccess.ReadProperty<object>(choice, "CanBeSelected", _log) is bool open && !open;
            if (!closed)
            {
                // Every choice between the game's and this one is closed, or the walk
                // would have ended there. So this is where the game's own arrow goes,
                // and the game checks once more that it may.
                ReflectionAccess.InvokeParameterlessMethod(
                    selector, step > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", _log);
                return null;
            }

            _selector = selector;
            _chosenThen = chosen;
            _place = target;
            string name = (ReflectionAccess.ReadProperty<string>(choice, "StringItem", _log) ?? string.Empty).Trim();
            string? reason = ReflectionAccess.ReadPropertyAsText(choice, "Hint.HintText", _log);
            return $"{(name.Length > 0 ? name : RowWords.UnnamedChoice())}{ListNavigator.DisabledWords(reason)}, {RowWords.Position(target + 1, count)}";
        }
    }
}
