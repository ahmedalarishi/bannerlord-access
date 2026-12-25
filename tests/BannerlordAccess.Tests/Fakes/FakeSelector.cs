using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's selector: a list of choices with one chosen, behind a screen's arrows or its
    /// dropdown. The one stand-in for it, whatever its choices are. It does what the game's does
    /// (SelectorVM, read from the game's code, v1.5.7). A new index takes the mark off the choice
    /// that the selector had, marks the new one and tells the screen; outside the list there is no
    /// new one. The index it has already changes nothing. At first nothing is chosen, at minus one.
    ///
    /// The two arrows go round at both ends and step over a closed choice. The game's walk ends at
    /// the first open choice, or where it is back at the index it began from. From inside the list
    /// it always ends, and nothing changes where no other choice is open. Over an empty list there
    /// is no walk. From outside the list, as at minus one, it never comes back. Where no choice is
    /// open then, it never ends, and the game hangs. The stand-in throws there. The mod logs it as
    /// an error, and ScreenBuilderTests fails the test of a screen on that. From further out, the
    /// first step can miss the list, and the list throws, as the game's does.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
    public class FakeSelector<T>
        where T : FakeSelectorItem
    {
        private Action<FakeSelector<T>>? _onChange;

        private int _selectedIndex = -1;

        public List<T> ItemList { get; } = new List<T>();

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (value == _selectedIndex)
                {
                    return;
                }

                _selectedIndex = value;
                Mark(false);
                SelectedItem = ItemList.ElementAtOrDefault(value);
                Mark(true);
                _onChange?.Invoke(this);
            }
        }

        public T? SelectedItem { get; private set; }

        [OnlyInTheFake]
        public int NextCalls { get; private set; }

        [OnlyInTheFake]
        public int PreviousCalls { get; private set; }

        /// <summary>What the screen does at a new choice.</summary>
        public void SetOnChangeAction(Action<FakeSelector<T>> onChange) => _onChange = onChange;

        public void ExecuteSelectNextItem()
        {
            NextCalls++;
            ChooseTheFirstOpenOne(place => (place + 1) % ItemList.Count);
        }

        public void ExecuteSelectPreviousItem()
        {
            PreviousCalls++;
            ChooseTheFirstOpenOne(place => place > 0 ? place - 1 : ItemList.Count - 1);
        }

        // Once round the list has seen every choice. A walk that has not ended by then goes on for ever in the game.
        private void ChooseTheFirstOpenOne(Func<int, int> after)
        {
            if (ItemList.Count == 0)
            {
                return;
            }

            int place = SelectedIndex;
            for (int seen = 0; seen < ItemList.Count; seen++)
            {
                place = after(place);
                if (place == SelectedIndex)
                {
                    return;
                }

                if (ItemList[place].CanBeSelected)
                {
                    SelectedIndex = place;
                    return;
                }
            }

            throw new InvalidOperationException(
                $"The game would hang here: no choice is open, and from index {SelectedIndex}, outside the list of "
                + $"{ItemList.Count}, the arrow's walk never comes back to where it began.");
        }

        private void Mark(bool chosen)
        {
            if (SelectedItem != null)
            {
                SelectedItem.IsSelected = chosen;
            }
        }
    }

    /// <summary>The game's selector over plain choices, a text each.</summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
    public sealed class FakeSelector : FakeSelector<FakeSelectorItem>
    {
        public FakeSelector()
        {
        }

        public FakeSelector(int selectedIndex, params string[] items)
        {
            ItemList.AddRange(items.Select(item => new FakeSelectorItem(item)));
            SelectedIndex = selectedIndex;
        }
    }

    /// <summary>
    /// One choice of a selector: its text, whether it can be chosen, and whether it is marked as
    /// the chosen one. A choice starts open, as the game's does (SelectorItemVM, read from the
    /// game's code, v1.5.7).
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorItemVM")]
    public class FakeSelectorItem
    {
        public FakeSelectorItem(string text, bool canBeSelected = true)
        {
            StringItem = text;
            CanBeSelected = canBeSelected;
        }

        public string StringItem { get; }

        /// <summary>What the mouse shows over the choice; the game gives it to the choices of some selectors, and none to others.</summary>
        public FakeHint? Hint { get; set; }

        public bool CanBeSelected { get; set; }

        public bool IsSelected { get; set; }
    }
}
