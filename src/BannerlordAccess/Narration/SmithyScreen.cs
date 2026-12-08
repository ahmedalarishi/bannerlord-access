using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy (round 122): the tab row, the rows of the tab that is shown, the smith, the
    /// nine materials, and last the tab's big button. Forging, smelting and refining cannot be
    /// taken back, so that button's row alone does them (Shift plus Enter presses it from any
    /// row), and what it would act on is always said before. Read from the game's code and
    /// the screen's prefabs, v1.5.7.
    /// </summary>
    internal sealed partial class SmithyScreen : ScreenRows
    {
        private const int SmeltTab = 0;
        private const int ForgeTab = 1;
        private const int RefineTab = 2;

        /// <summary>The tabs in the screen's order: the flag that says which is shown, its word, the game's switch to it, and the name in its sounds.</summary>
        private static readonly (string Flag, string Word, string Switch, string Sound)[] Tabs =
        {
            ("IsInSmeltingMode", "SmeltingText", "ExecuteSwitchToSmelting", "smelt"),
            ("IsInCraftingMode", "CraftingText", "ExecuteSwitchToCrafting", "craft"),
            ("IsInRefinementMode", "RefinementText", "ExecuteSwitchToRefinement", "refine"),
        };

        private readonly object _smithy;

        public SmithyScreen(object smithy, LogService log)
            : base(log)
        {
            _smithy = smithy;
        }

        public ListSource CreateList() => PanelRow.ToSource(BuildRows, whatHappened: WhatHappened);

        public string TabSound => $"event:/ui/crafting/{Tabs[ShownTab].Sound}_tab";

        /// <summary>While the game switches, for a moment no flag is set: that is on the way to the Forge tab.</summary>
        private int ShownTab
        {
            get
            {
                int shown = Array.FindIndex(Tabs, tab => Is(_smithy, tab.Flag));
                return shown < 0 ? ForgeTab : shown;
            }
        }

        /// <summary>The next tab, round in a circle, as the game's Q and E go.</summary>
        public bool SwitchTab(int direction)
        {
            int next = (ShownTab + Math.Sign(direction) + Tabs.Length) % Tabs.Length;
            return ReflectionAccess.InvokeParameterlessMethod(_smithy, Tabs[next].Switch, Log);
        }

        /// <summary>
        /// The tab as it comes up, with what its big button would act on. The game leaves the
        /// Smelt tab's list in the bag's order then, while the header still shows the sort
        /// that was chosen (SmeltingVM.RefreshList); so the list is sorted again first.
        /// </summary>
        public string TabLine()
        {
            int tab = ShownTab;
            if (tab == SmeltTab)
            {
                Run(Read(_smithy, "Smelting.SortController"), "SortByCurrentState");
            }

            return Said(TabText(), tab == SmeltTab ? ChosenWeapon() : tab == RefineTab ? ChosenRecipe() : WorkText());
        }

        private string TabText()
        {
            int tab = ShownTab;
            return $"{Text(_smithy, Tabs[tab].Word)} tab, {tab + 1} of {Tabs.Length}";
        }

        private List<PanelRow> BuildRows()
        {
            int tab = ShownTab;
            var rows = new List<PanelRow>
            {
                // What the new tab says comes once the game has switched (TabChangeProperty).
                new PanelRow(
                    TabText,
                    adjust: direction =>
                    {
                        SwitchTab(direction);
                        return null;
                    },
                    refusal: () => NoActionHere,
                    identity: "tab"),
            };
            switch (tab)
            {
                case SmeltTab:
                    AddSmeltRows(rows);
                    break;
                case RefineTab:
                    AddRefineRows(rows);
                    break;
                default:
                    AddForgeRows(rows);
                    break;
            }

            AddSmithAndMaterials(rows);
            rows.Add(new PanelRow(
                () => LabelValue.Join(
                    Text(_smithy, "MainActionText"),
                    tab == SmeltTab ? WeaponWithCount(ChosenWeaponRow) : tab == RefineTab ? RecipeText(ChosenRecipeRow) : null),
                activateForResult: () => tab == SmeltTab ? Smelt() : tab == RefineTab ? Refine() : Forge(),
                disabled: () => !Is(_smithy, "IsMainActionEnabled"),
                disabledReason: MainReason,
                marks: RowMarks.MainAction,
                identity: "main",
                sound: $"event:/ui/crafting/{Tabs[tab].Sound}_success"));
            return rows;
        }

        private void AddSmithAndMaterials(List<PanelRow> rows)
        {
            rows.Add(new PanelRow(
                SmithText,
                activate: () => Run(Read(_smithy, "CraftingHeroPopup"), "ExecuteOpenPopup"),
                item: Details(() => Tooltip(_smithy, "CurrentCraftingHero.Hint")),
                marks: RowMarks.SectionStart,
                identity: "smith"));
            int first = rows.Count;
            foreach (object material in List(_smithy, "PlayerCurrentMaterials"))
            {
                string name = Text(material, "ResourceName");
                rows.Add(Line(
                    "material:" + name,
                    () => $"{name}: {Text(material, "ResourceAmount")}"
                        + KnownScreens.ChangeAmountText(Number(material, "ResourceChangeAmount"))));
            }

            StartSection(rows, first);
        }

        /// <summary>The smith's card. The card's bar, percentage and icon have no words on the screen.</summary>
        private string SmithText()
        {
            object? smith = Read(_smithy, "CurrentCraftingHero");
            return $"Smith: {Text(smith, "HeroData.NameText")}, {SmithState(smith)}";
        }

        private string SmithState(object? smith) =>
            $"stamina {Text(smith, "StaminaPercentage")}, skill {Text(smith, "SmithySkillLevel")}";

        private string Stamina => $"stamina {Text(_smithy, "CurrentCraftingHero.StaminaPercentage")}";

        /// <summary>Why the big button is off; null while it is on, when its hint can still hold an old reason.</summary>
        private string? MainReason() => Is(_smithy, "IsMainActionEnabled") ? null : Tooltip(_smithy, "MainActionHint");

        /// <summary>The big button as its row reads: "Forge", or "Forge, disabled: " and the game's reason.</summary>
        private string MainText()
        {
            string? reason = MainReason();
            return Listed(Text(_smithy, "MainActionText"), reason == null ? null : $"disabled: {reason}");
        }

        /// <summary>A line to hear, with nothing to press.</summary>
        private static PanelRow Line(string identity, Func<string> text, Func<object?>? item = null) =>
            new PanelRow(text, refusal: () => NoActionHere, item: item, identity: identity);

        /// <summary>What Period reads on a row (ScreenDescriptor.ItemInspect): the function that reads it.</summary>
        private static Func<object?> Details(Func<string?> read) => () => read;
    }
}
