using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Two lists as one, the second behind the first (round 163): a page's controls over its own
    /// list, and a row of the mod's own behind a menu's options. Each row keeps all that its list
    /// has for it. Where the cursor stands after a key has turned a list into another is left out: a
    /// screen with such a key cannot have a row of the mod's own (ScreenDescriptor.Validate), and no
    /// page of the encyclopedia has one.
    /// </summary>
    internal static class ListsInOne
    {
        internal static ListSource Join(ListSource first, ListSource second, LogService log)
        {
            // A list that cannot be counted is empty, so that the other one stays in reach.
            int CountOf(ListSource list) => ReflectionAccess.Guard(log, "count of one of two lists", 0, () => list.Count());

            T Ask<T>(int index, Func<ListSource, int, T> question)
            {
                int before = CountOf(first);
                return index < before ? question(first, index) : question(second, index - before);
            }

            void Do(int index, Action<ListSource, int> action) => Ask(index, (list, row) =>
            {
                action(list, row);
                return true;
            });

            // What neither list has is not there either: much is asked by its being there.
            bool Has(Func<ListSource, Delegate?> what) => what(first) != null || what(second) != null;

            Func<int, T?>? Of<T>(Func<ListSource, Func<int, T?>?> what)
                where T : class =>
                Has(what) ? index => Ask(index, (list, row) => what(list)?.Invoke(row)) : null;

            RowMarks MarksAt(ListSource list, int row) => list.MarksAt?.Invoke(row) ?? RowMarks.None;

            IEnumerable<RowMarks> AllMarks(ListSource list) =>
                list.AllMarks?.Invoke() ?? Enumerable.Range(0, CountOf(list)).Select(row => MarksAt(list, row));

            return new ListSource(
                count: () => CountOf(first) + CountOf(second),
                textAt: index => Ask(index, (list, row) => list.TextAt(row)),
                isDisabledAt: index => Ask(index, (list, row) => list.IsDisabledAt(row)),
                isHiddenAt: index => Ask(index, (list, row) => list.IsHiddenAt(row)),
                activateAt: index => Do(index, (list, row) => list.ActivateAt(row)),
                itemAt: Of<object>(list => list.ItemAt),
                adjustAt: Has(list => list.AdjustAt)
                    ? (index, step) => index < 0
                        ? first.AdjustAt?.Invoke(index, step) ?? second.AdjustAt?.Invoke(index, step) // over the first row, on no row of either
                        : Ask(index, (list, row) => list.AdjustAt?.Invoke(row, step))
                    : null,
                disabledReasonAt: Of<string>(list => list.DisabledReasonAt),
                alternateAt: Of<string>(list => list.AlternateAt),
                activateForResultAt: Of<string>(list => list.ActivateForResultAt),
                activationRefusalAt: Of<string>(list => list.ActivationRefusalAt),
                focusAt: Has(list => list.FocusAt) ? index => Do(index, (list, row) => list.FocusAt?.Invoke(row)) : null,
                popupOutcomeAt: Of<string>(list => list.PopupOutcomeAt),
                detailsAt: Of<string>(list => list.DetailsAt),
                marksAt: Has(list => list.MarksAt) ? index => Ask(index, MarksAt) : null,
                leave: Has(list => list.Leave)
                    ? () =>
                    {
                        first.Leave?.Invoke();
                        second.Leave?.Invoke();
                    }
                    : null,
                identities: Has(list => list.Identities) ? Identities : null,
                whichList: Has(list => list.WhichList) ? () => (first.WhichList?.Invoke(), second.WhichList?.Invoke()) : null,
                soundAt: Of<string>(list => list.SoundAt),
                whatHappened: Has(list => list.WhatHappened) ? () => first.WhatHappened?.Invoke() ?? second.WhatHappened?.Invoke() : null,
                allMarks: Has(list => list.MarksAt) ? () => AllMarks(first).Concat(AllMarks(second)).ToList() : null,
                putBackAt: Of<string>(list => list.PutBackAt),
                enterAt: Of<Func<string?>>(list => list.EnterAt),
                stockAt: Of<RowStock>(list => list.StockAt));

            // The rows of a list that names nobody are told by their place, and are never taken for one that has a name.
            IReadOnlyList<object?>? Identities()
            {
                IReadOnlyList<object?>? ofTheFirst = first.Identities?.Invoke();
                IReadOnlyList<object?>? ofTheSecond = second.Identities?.Invoke();
                return ofTheFirst == null && ofTheSecond == null
                    ? null
                    : (ofTheFirst ?? new object?[CountOf(first)]).Concat(ofTheSecond ?? new object?[CountOf(second)]).ToList();
            }
        }
    }
}
