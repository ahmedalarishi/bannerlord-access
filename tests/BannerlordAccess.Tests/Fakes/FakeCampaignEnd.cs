using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The namespace of the view models behind the end of a campaign.</summary>
    internal static class CampaignEndTypes
    {
        public const string GameOver = "SandBox.ViewModelCollection.GameOver.";
    }

    /// <summary>
    /// The screen at the end of a campaign as its view model keeps it (read from the game's code,
    /// v1.5.7): what ended it, the title of the statistics, their five categories, and the text of
    /// the one button. One category is always chosen, the first as the screen opens. The labels are
    /// the game's own, each category with the first of its numbers and those in several parts.
    /// </summary>
    [StandsFor(CampaignEndTypes.GameOver + "GameOverVM")]
    internal sealed class FakeCampaignEnd
    {
        private FakeStatCategory? _currentCategory;

        public FakeCampaignEnd()
        {
            Categories = new List<FakeStatCategory>
            {
                new FakeStatCategory(
                    "General", OnCategorySelection,
                    ("Campaign play time (Campaign Time)", "2 years 1 season 5 days"),
                    ("Influence Earned", "1650")),
                new FakeStatCategory(
                    "Battles", OnCategorySelection,
                    ("Battles(W/L/ALL)", "12/3/15"),
                    ("Biggest Battle Won as the Leader", "240")),
                new FakeStatCategory(
                    "Finances", OnCategorySelection,
                    ("Total Denars Earned", "125000"),
                    ("Tribute Collected", "3000")),
                new FakeStatCategory(
                    "Crafting", OnCategorySelection,
                    ("Weapons Crafted", "4"),
                    ("Most Expensive Weapon Crafted (Name / Value)", "Tribesman Sword / 12000")),
                new FakeStatCategory(
                    "Companions", OnCategorySelection,
                    ("Number of Hired Companions", "3"),
                    ("Companion with the Most Kills", "Alympia / 7")),
            };
            OnCategorySelection(Categories[0]);
        }

        public string TitleText { get; set; } = "You have retired.";

        public string StatisticsTitle { get; set; } = "Statistics";

        public string CloseText { get; set; } = "Main Menu";

        public List<FakeStatCategory> Categories { get; }

        /// <summary>How often the button was pressed.</summary>
        [OnlyInTheFake]
        public int Closed { get; private set; }

        public void ExecuteClose() => Closed++;

        private void OnCategorySelection(FakeStatCategory newCategory)
        {
            if (_currentCategory != null)
            {
                _currentCategory.IsSelected = false;
            }

            _currentCategory = newCategory;
            _currentCategory.IsSelected = true;
        }
    }

    /// <summary>A category of the statistics: a picture to click on the screen, and its name over its numbers while it is the chosen one.</summary>
    [StandsFor(CampaignEndTypes.GameOver + "GameOverStatCategoryVM")]
    internal sealed class FakeStatCategory
    {
        private readonly Action<FakeStatCategory> _onSelect;

        public FakeStatCategory(string name, Action<FakeStatCategory> onSelect, params (string Definition, string Value)[] items)
        {
            Name = name;
            _onSelect = onSelect;
            Items = items.Select(item => new FakeStatItem(item.Definition, item.Value)).ToList();
        }

        public string Name { get; }

        public bool IsSelected { get; set; }

        public List<FakeStatItem> Items { get; }

        public void ExecuteSelectCategory() => _onSelect(this);
    }

    /// <summary>One number of the statistics: what is counted, and the count as a text.</summary>
    [StandsFor(CampaignEndTypes.GameOver + "GameOverStatItemVM")]
    internal sealed class FakeStatItem
    {
        public FakeStatItem(string definition, string value)
        {
            DefinitionText = definition;
            ValueText = value;
        }

        public string DefinitionText { get; }

        public string ValueText { get; }
    }
}
