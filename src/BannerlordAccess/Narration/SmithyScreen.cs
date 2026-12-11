using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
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
        /// <summary>The row with the work on the anvil: the type of weapon, or the order.</summary>
        public const string WorkRow = "work";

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

        /// <summary>What the screen asks of the game beyond its view models: Period's hints.</summary>
        private readonly ISmithyGame _game;

        public SmithyScreen(object smithy, LogService log, ISmithyGame game)
            : base(log)
        {
            _smithy = smithy;
            _game = game;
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

        public void TabShown()
        {
            if (ShownTab == SmeltTab)
            {
                PutSmeltListInOrder();
            }
        }

        /// <summary>The tab with what its big button would act on, and why the button is off all the same.</summary>
        public string TabLine()
        {
            switch (ShownTab)
            {
                case SmeltTab:
                    return Said(TabText(), ChosenWeapon(), ChosenWeaponRow == null ? null : MainReason());
                case RefineTab:
                    return Said(TabText(), ChosenRecipe(), ChosenRecipeRow == null ? null : MainReason());
                default:
                    return Said(TabText(), WorkText(), MainOff());
            }
        }

        private string TabText()
        {
            int tab = ShownTab;
            return TabWords.Tab(Text(_smithy, Tabs[tab].Word), tab + 1, Tabs.Length);
        }

        private List<PanelRow> BuildRows()
        {
            int tab = ShownTab;
            var rows = new List<PanelRow> { TabRow() };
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
            rows.Add(MainRow(tab));
            return rows;
        }

        /// <summary>The tab row. What the new tab says comes once the game has switched (TabChangeProperty).</summary>
        private PanelRow TabRow() => new PanelRow(
            TabText,
            adjust: direction =>
            {
                SwitchTab(direction);
                return null;
            },
            refusal: () => NoActionHere,
            identity: "tab");

        /// <summary>The tab's main button, with what it acts on: the one row that forges, smelts or refines.</summary>
        private PanelRow MainRow(int tab) => new PanelRow(
            () => LabelValue.Join(
                MainLabel,
                tab == SmeltTab ? WeaponWithCount(ChosenWeaponRow) : tab == RefineTab ? RecipeText(ChosenRecipeRow) : null),
            activateForResult: () => tab == SmeltTab ? Smelt() : tab == RefineTab ? Refine() : Forge(),
            disabled: () => !Is(_smithy, "IsMainActionEnabled"),
            disabledReason: MainReason,
            marks: RowMarks.MainAction,
            identity: "main:" + Tabs[tab].Sound,
            sound: $"event:/ui/crafting/{Tabs[tab].Sound}_success");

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
                rows.Add(Line("material:" + name, () => $"{name}: {AmountAndChange(material)}"));
            }

            StartSection(rows, first);
        }

        /// <summary>What the player has of a material, and what the big button would do to it: "12 (-2)".</summary>
        private string AmountAndChange(object material) =>
            Text(material, "ResourceAmount") + KnownScreens.ChangeAmountText(Number(material, "ResourceChangeAmount"));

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

        private string MainLabel => Text(_smithy, "MainActionText");

        /// <summary>What is said of the big button while it is off: "Forge, disabled: " and the game's reason. Null while it is on.</summary>
        private string? MainOff() => Is(_smithy, "IsMainActionEnabled")
            ? null
            : Listed(MainLabel, LabelValue.Join("disabled", MainReason()));

        /// <summary>What Period reads on a row (ScreenDescriptor.ItemInspect): the function that reads it.</summary>
        private static Func<object?> Details(Func<string?> read) => () => read;
    }
}
