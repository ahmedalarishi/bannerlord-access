using System;
using System.Collections.Generic;

// These fakes replicate the exact type names and member names of the game's option
// ViewModels (verified from decompiled v1.4.7 binaries) because OptionItemReader
// dispatches on the short type name and reads members by name via reflection.
namespace BannerlordAccess.Tests.Fakes.GameOptions
{
    public class BooleanOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public bool OptionValueAsBoolean { get; set; }
    }

    public class NumericOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public float OptionValue { get; set; }

        public float Min { get; set; }

        public float Max { get; set; }

        public bool IsDiscrete { get; set; }

        public int DiscreteIncrementInterval { get; set; } = 1;

        public string OptionValueAsString =>
            IsDiscrete ? ((int)OptionValue).ToString() : OptionValue.ToString("0.00");
    }

    public class StringOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public FakeSelector Selector { get; set; } = new FakeSelector();
    }

    public class ActionOptionDataVM
    {
        public string Name { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public string ActionName { get; set; } = string.Empty;

        public int Executions { get; private set; }

        private void ExecuteAction()
        {
            Executions++; // Private, like the real VM — reached via reflection only.
        }
    }

    public class FakeSelector
    {
        public List<FakeSelectorItem> ItemList { get; } = new List<FakeSelectorItem>();

        public int SelectedIndex { get; set; }

        public FakeSelectorItem? SelectedItem =>
            SelectedIndex >= 0 && SelectedIndex < ItemList.Count ? ItemList[SelectedIndex] : null;

        public void ExecuteSelectNextItem()
        {
            SelectedIndex = (SelectedIndex + 1) % Math.Max(ItemList.Count, 1);
        }

        public void ExecuteSelectPreviousItem()
        {
            SelectedIndex = (SelectedIndex - 1 + Math.Max(ItemList.Count, 1)) % Math.Max(ItemList.Count, 1);
        }
    }

    public class FakeSelectorItem
    {
        public FakeSelectorItem(string text)
        {
            StringItem = text;
        }

        public string StringItem { get; set; }
    }
}
