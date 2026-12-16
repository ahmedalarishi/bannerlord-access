using System;
using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes.GameOptions
{
    /// <summary>
    /// Mirrors OptionsVM's tab surface: GetActiveCategory + SelectNext/PreviousCategory. Both
    /// set the index, and the index reports a change of it (read from the game's code, v1.5.7).
    /// </summary>
    public sealed class FakeOptionsHost
    {
        private int _categoryIndex;

        public List<object> Categories { get; } = new List<object>();

        /// <summary>Where the change of a property is reported, as the mod's patch reports the game's.</summary>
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
    public sealed class FakeOptionGroup
    {
        public FakeOptionGroup(string name)
        {
            Name = name;
        }

        public string Name { get; set; }

        public List<object> Options { get; } = new List<object>();
    }

    /// <summary>A category without the grouped shape (like the keybinds tab) — not narratable yet.</summary>
    public sealed class FakeOpaqueCategory
    {
        public string Name { get; set; } = "Keybinds";
    }
}
