using System;
using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes.GameOptions
{
    /// <summary>
    /// Mirrors OptionsVM's tab surface: GetActiveCategory + SelectNext/PreviousCategory. Both
    /// set the index, and the index reports a change of it (read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(GameOptionTypes.Namespace + "OptionsVM")]
    public sealed class FakeOptionsHost
    {
        private int _categoryIndex;

        [OnlyInTheFake]
        public List<object> Categories { get; } = new List<object>();

        /// <summary>Where the change of a property is reported, as the mod's patch reports the game's.</summary>
        [OnlyInTheFake]
        public Action<string>? Changed { get; set; }

        public int CategoryIndex
        {
            get => _categoryIndex;
            set
            {
                if (value != _categoryIndex)
                {
                    _categoryIndex = value;
                    Changed?.Invoke("CategoryIndex");
                }
            }
        }

        public object GetActiveCategory() => Categories[CategoryIndex];

        public void SelectNextCategory()
        {
            CategoryIndex = (CategoryIndex + 1) % Categories.Count;
        }

        public void SelectPreviousCategory()
        {
            CategoryIndex = (CategoryIndex - 1 + Categories.Count) % Categories.Count;
        }
    }

    /// <summary>Mirrors GroupedOptionCategoryVM: Name + BaseOptions + Groups[].Options.</summary>
    [StandsFor(GameOptionTypes.Namespace + "GroupedOptionCategoryVM")]
    public sealed class FakeGroupedCategory
    {
        public FakeGroupedCategory(string name)
        {
            Name = name;
        }

        public string Name { get; set; }

        public List<object> BaseOptions { get; } = new List<object>();

        public List<FakeOptionGroup> Groups { get; } = new List<FakeOptionGroup>();
    }

    /// <summary>Mirrors OptionGroupVM: Name + Options.</summary>
    [StandsFor(GameOptionTypes.Namespace + "OptionGroupVM")]
    public sealed class FakeOptionGroup
    {
        public FakeOptionGroup(string name)
        {
            Name = name;
        }

        public string Name { get; set; }

        public List<object> Options { get; } = new List<object>();
    }

    /// <summary>The keys' tab, a category without the grouped shape.</summary>
    [StandsFor(GameOptionTypes.Namespace + "GameKeys.GameKeyOptionCategoryVM")]
    public sealed class FakeOpaqueCategory
    {
        public string Name { get; set; } = "Keybinds";
    }
}
