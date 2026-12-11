using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy's Smelt and Refine tabs. A press on a weapon or a recipe chooses it, as a
    /// click does. The big button destroys a weapon, or turns materials into others.
    /// </summary>
    internal sealed partial class SmithyScreen
    {
        /// <summary>Where a row of the Smelt list says which item it is, whatever its quality.</summary>
        private const string WeaponItem = "EquipmentElement.Item.StringId";

        /// <summary>The three headers over the weapons, in the screen's order.</summary>
        private static readonly (string State, string Word, string Sort)[] Sorts =
        {
            ("TypeState", "SortTypeText", "ExecuteSortByType"),
            ("NameState", "SortNameText", "ExecuteSortByName"),
            ("YieldState", "SortYieldText", "ExecuteSortByYield"),
        };

        /// <summary>The smelt that was started and not told yet.</summary>
        private StartedSmelt? _started;

        private object? ChosenWeaponRow => Read(_smithy, "Smelting.CurrentSelectedItem");

        private object? ChosenRecipeRow => Read(_smithy, "Refinement.CurrentSelectedAction");

        private string ChosenWeapon() =>
            ChosenWeaponRow == null ? Text(_smithy, "SelectItemToSmeltText") : Services.LabelWords.Selected(WeaponName(ChosenWeaponRow));

        private string ChosenRecipe() =>
            ChosenRecipeRow == null ? Text(_smithy, "SelectItemToRefineText") : Services.LabelWords.Selected(RecipeText(ChosenRecipeRow)!);

        /// <summary>The outcome of a choice, with the game's reason when the big button is off all the same.</summary>
        private string Chosen(string what) => Said($"{what}, {Services.RowWords.Selected()}", MainReason());

        private void AddSmeltRows(List<PanelRow> rows)
        {
            rows.Add(new PanelRow(SortText, adjust: ChangeSort, activateForResult: TurnSort, identity: "sort"));
            int first = rows.Count;
            rows.AddRange(List(_smithy, "Smelting.SmeltableItemList").Select(WeaponRow));
            if (rows.Count == first)
            {
                rows.Add(Line("no weapons", () => "No weapons to smelt."));
            }

            StartSection(rows, first);
        }

        /// <summary>
        /// The game makes the list anew when the tab comes up (SmeltingVM.RefreshList). It
        /// leaves it in the bag's order then, while the header still shows the sort that was
        /// chosen: so it is sorted again. And it looks for the chosen weapon by the item
        /// alone: of two qualities of it, the last one in the bag takes the choice. The next
        /// press would destroy that one, so there is no choice then.
        /// </summary>
        private void PutSmeltListInOrder()
        {
            Run(Read(_smithy, "Smelting.SortController"), "SortByCurrentState");
            string chosen = Text(ChosenWeaponRow, WeaponItem);
            if (List(_smithy, "Smelting.SmeltableItemList").Count(weapon => Text(weapon, WeaponItem) == chosen) > 1)
            {
                ChooseNoWeapon();
            }
        }

        private PanelRow WeaponRow(object weapon) => new PanelRow(
            () => Listed(
                WeaponName(weapon),
                When(Is(weapon, "IsSelected"), Services.RowWords.Selected()),
                When(Is(weapon, "IsLocked"), Services.ShortWords.Locked()),
                CountText(weapon),
                $"{Text(_smithy, "Smelting.SortController.SortYieldText")}: {Materials(weapon, "Yield")}"),
            activateForResult: () =>
            {
                Run(weapon, "ExecuteSelection");
                return Chosen(WeaponName(weapon));
            },
            alternate: () =>
            {
                Write(weapon, "IsLocked", !Is(weapon, "IsLocked"));
                return $"{WeaponName(weapon)}, {Services.ShortWords.LockedOrUnlocked(Is(weapon, "IsLocked"))}";
            },
            item: Details(() => _game.WeaponStats(weapon)),
            identity: WeaponId(weapon));

        /// <summary>The weapon with its quality word, the owner's choice: the list on the screen leaves it out.</summary>
        private string WeaponName(object? weapon) => (ReflectionAccess.InvokeParameterlessFunction(
            Read(weapon, "EquipmentElement"), "GetModifiedItemName", Log)?.ToString() ?? string.Empty).Trim();

        /// <summary>Which weapon this is: the item and its quality. The game makes new rows after every smelt.</summary>
        private string WeaponId(object? weapon) =>
            $"weapon:{Text(weapon, WeaponItem)}|{Text(weapon, "EquipmentElement.ItemModifier.StringId")}";

        private string? CountText(object? weapon) =>
            When(Number(weapon, "NumOfItems") > 1, Services.LabelWords.YouHave(Number(weapon, "NumOfItems")));

        private string? WeaponWithCount(object? weapon) => weapon == null ? null : Listed(WeaponName(weapon), CountText(weapon));

        private int SortedBy => Array.FindIndex(Sorts, sort => Number(_smithy, "Smelting.SortController." + sort.State) != 0);

        private string SortText()
        {
            int sorted = SortedBy;
            if (sorted < 0)
            {
                return "Sort: none";
            }

            object? headers = Read(_smithy, "Smelting.SortController");
            string order = Number(headers, Sorts[sorted].State) == 1 ? "ascending" : "descending";
            return $"Sort: {Text(headers, Sorts[sorted].Word)}, {order}";
        }

        private string ChangeSort(int direction)
        {
            int next = SortedBy + Math.Sign(direction);
            if (next >= 0 && next < Sorts.Length)
            {
                Run(Read(_smithy, "Smelting.SortController"), Sorts[next].Sort);
            }

            return SortText();
        }

        /// <summary>A second press on a header turns its order round, as on the screen.</summary>
        private string TurnSort()
        {
            int sorted = SortedBy;
            if (sorted < 0)
            {
                return "Left and Right choose the order.";
            }

            Run(Read(_smithy, "Smelting.SortController"), Sorts[sorted].Sort);
            return SortText();
        }

        /// <summary>
        /// Smelts one copy of the chosen weapon. A weapon that is locked in the inventory
        /// brings a question of the game's first, and is smelted inside its Yes.
        /// </summary>
        private string? Smelt()
        {
            object? weapon = ChosenWeaponRow;
            _started = new StartedSmelt(
                Read(_smithy, "Smelting.SmeltableItemList"), WeaponId(weapon), WeaponName(weapon),
                Number(weapon, "NumOfItems"), Names(weapon, "InputMaterials"));
            Run(_smithy, "ExecuteMainAction");
            return WhatHappened();
        }

        /// <summary>
        /// The smelt that was started, once the game has done it: it makes a new list then.
        /// It makes one too when the tab comes up again after a No, and then no copy is gone.
        /// The game chooses by itself after a smelt: another quality, or the first weapon of
        /// the list. The next press would destroy that one unheard, so the choice goes back
        /// to the weapon that was smelted, or to none.
        /// </summary>
        private string? WhatHappened()
        {
            StartedSmelt? smelt = _started;
            if (smelt == null || ReferenceEquals(Read(_smithy, "Smelting.SmeltableItemList"), smelt.List))
            {
                return null;
            }

            _started = null;
            object? rest = List(_smithy, "Smelting.SmeltableItemList").Find(weapon => WeaponId(weapon) == smelt.Weapon);
            int left = Number(rest, "NumOfItems");
            if (left >= smelt.Count)
            {
                return null;
            }

            if (rest != null)
            {
                Run(rest, "ExecuteSelection");
            }
            else
            {
                ChooseNoWeapon();
            }

            // Shift plus Enter smelts from any row, so the weapon that is gone is named.
            return Said(
                $"{smelt.Name} smelted, {(left == 0 ? "none" : left.ToString())} left",
                Amounts(smelt.Materials),
                rest == null ? null : MainReason());
        }

        /// <summary>The game has no button for this; it tells itself of another choice the same way.</summary>
        private void ChooseNoWeapon()
        {
            object? chosen = ChosenWeaponRow;
            if (chosen != null)
            {
                Write(chosen, "IsSelected", false);
                Write(Read(_smithy, "Smelting"), "CurrentSelectedItem", null);
                Run(_smithy, "OnSmeltItemSelection");
            }
        }

        private void AddRefineRows(List<PanelRow> rows)
        {
            int first = rows.Count;
            rows.AddRange(List(_smithy, "Refinement.AvailableRefinementActions").Select(RecipeRow));
            StartSection(rows, first);
        }

        private PanelRow RecipeRow(object recipe) => new PanelRow(
            () => Listed(RecipeText(recipe), When(Is(recipe, "IsSelected"), Services.RowWords.Selected())),
            activateForResult: () =>
            {
                Run(recipe, "ExecuteSelectAction");
                return Chosen(RecipeText(recipe)!);
            },
            disabled: () => !Is(recipe, "IsEnabled"),
            disabledReason: () => Listed(
                Missing(recipe).Select(name => $"not enough {name}, {Services.LabelWords.YouHave(Amount(name))}").ToArray()),
            identity: "recipe:" + Text(recipe, "RefineFormula.Output"));

        private string? RecipeText(object? recipe) =>
            recipe == null ? null : $"{Materials(recipe, "OutputMaterials")} from {Materials(recipe, "InputMaterials")}";

        private string Refine()
        {
            object? recipe = ChosenRecipeRow;
            List<string> materials = Names(recipe, "OutputMaterials").Union(Names(recipe, "InputMaterials")).ToList();
            Run(_smithy, "ExecuteMainAction");
            List<string> missing = Missing(recipe);
            return Said("Refined", Amounts(materials), missing.Count > 0 ? $"Not enough {string.Join(" and ", missing)}" : MainReason());
        }

        /// <summary>The materials of a recipe that the screen writes in red.</summary>
        private List<string> Missing(object? recipe) => List(recipe, "InputMaterials")
            .Where(material => !Is(material, "IsResourceAvailable"))
            .Select(material => Text(material, "ResourceName"))
            .ToList();

        private List<string> Names(object? row, string materials) =>
            List(row, materials).ConvertAll(material => Text(material, "ResourceName"));

        private string Materials(object? row, string materials) => Listed(
            List(row, materials).Select(material => $"{Text(material, "ResourceAmount")} {Text(material, "ResourceName")}").ToArray());

        /// <summary>How many of a material the player has. The game lists all nine materials, 0 where the player has none (CraftingVM, v1.5.7).</summary>
        private int Amount(string material) => Number(
            List(_smithy, "PlayerCurrentMaterials").Find(candidate => Text(candidate, "ResourceName") == material), "ResourceAmount");

        /// <summary>What the player has now of these materials, and the smith's stamina.</summary>
        private string Amounts(IEnumerable<string> materials) =>
            Listed(materials.Select(name => $"{name} {Amount(name)}").Append(Stamina).ToArray());

        private sealed class StartedSmelt
        {
            public StartedSmelt(object? list, string weapon, string name, int count, List<string> materials)
            {
                List = list;
                Weapon = weapon;
                Name = name;
                Count = count;
                Materials = materials;
            }

            public object? List { get; }

            public string Weapon { get; }

            public string Name { get; }

            public int Count { get; }

            /// <summary>What the smelt takes from the bag besides the weapon.</summary>
            public List<string> Materials { get; }
        }
    }
}
