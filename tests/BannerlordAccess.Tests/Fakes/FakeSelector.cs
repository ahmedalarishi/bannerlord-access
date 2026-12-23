using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's selector: a list of choices with one chosen, behind a screen's arrows or its
    /// dropdown. Next and previous go around the end of the list both ways, and an empty list
    /// stays as it is, as the game's do (read from the game's code, v1.5.7). Shared by the
    /// options screen's dropdowns, the appearance screen's colors and the clan screen's
    /// workshop share.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
    public sealed class FakeSelector
    {
        public FakeSelector()
        {
        }

        public FakeSelector(int selectedIndex, params string[] items)
        {
            ItemList.AddRange(items.Select(item => new FakeSelectorItem(item)));
            SelectedIndex = selectedIndex;
        }

        public List<FakeSelectorItem> ItemList { get; } = new List<FakeSelectorItem>();

        public int SelectedIndex { get; set; }

        public FakeSelectorItem? SelectedItem => SelectedIndex >= 0 && SelectedIndex < ItemList.Count ? ItemList[SelectedIndex] : null;

        public void ExecuteSelectNextItem()
        {
            if (ItemList.Count > 0)
            {
                SelectedIndex = (SelectedIndex + 1) % ItemList.Count;
            }
        }

        public void ExecuteSelectPreviousItem()
        {
            if (ItemList.Count > 0)
            {
                SelectedIndex = SelectedIndex <= 0 ? ItemList.Count - 1 : SelectedIndex - 1;
            }
        }
    }

    /// <summary>
    /// One choice of a selector: its text, and whether it can be chosen. A choice starts
    /// open, as the game's does (read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorItemVM")]
    public sealed class FakeSelectorItem
    {
        public FakeSelectorItem(string text)
        {
            StringItem = text;
        }

        public string StringItem { get; set; }

        /// <summary>What the mouse shows over the choice; the game gives it to the choices of some selectors, and none to others.</summary>
        public FakeHint? Hint { get; set; }

        public bool CanBeSelected { get; set; } = true;
    }
}
