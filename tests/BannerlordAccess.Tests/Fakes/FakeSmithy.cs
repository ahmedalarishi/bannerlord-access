using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Where the game keeps the smithy's view models.</summary>
    internal static class SmithyTypes
    {
        public const string Root = "TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting.";
        public const string Smelting = Root + "Smelting.";
        public const string Refinement = Root + "Refinement.";
        public const string Design = Root + "WeaponDesign.";
        public const string Order = Design + "Order.";
    }

    /// <summary>
    /// The smithy, with the rules of the game that can cost a player something (read from the
    /// game's code, v1.5.7): its main action asks nothing on the Smelt and Refine tabs, and
    /// after a smelt the game makes its list anew and chooses a weapon by itself.
    /// </summary>
    [StandsFor(SmithyTypes.Root + "CraftingVM")]
    internal sealed class FakeSmithy
    {
        public FakeSmithy()
        {
            Smelting = new FakeSmelting(this);
            Refinement = new FakeRefinement(this);
            WeaponDesign = new FakeWeaponDesign(this);
            foreach (string name in new[] { "Iron Ore", "Crude Iron", "Wrought Iron", "Iron", "Steel", "Fine Steel", "Thamaskene Steel", "Hardwood", "Charcoal" })
            {
                PlayerCurrentMaterials.Add(new FakeMaterial(name, 0));
            }

            CurrentCraftingHero = new FakeSmith("Ira", "100%", 120);
        }

        public bool IsInCraftingMode { get; set; } = true;

        public bool IsInSmeltingMode { get; set; }

        public bool IsInRefinementMode { get; set; }

        public string CraftingText { get; set; } = "Forge";

        public string SmeltingText { get; set; } = "Smelt";

        public string RefinementText { get; set; } = "Refine";

        public string SelectItemToSmeltText { get; set; } = "Select an item to smelt";

        public string SelectItemToRefineText { get; set; } = "Select an item to refine";

        public string MainActionText { get; set; } = "Forge";

        public bool IsMainActionEnabled => MainReason == null;

        public FakeBasicTooltip MainActionHint => new FakeBasicTooltip(() => MainReason ?? OldReason);

        public List<FakeMaterial> PlayerCurrentMaterials { get; } = new List<FakeMaterial>();

        public FakeSmith CurrentCraftingHero { get; set; }

        public FakeSmithPopup CraftingHeroPopup { get; } = new FakeSmithPopup();

        public FakeSmelting Smelting { get; }

        public FakeRefinement Refinement { get; }

        public FakeWeaponDesign WeaponDesign { get; }

        [OnlyInTheFake]
        public string? ForgeReason { get; set; }

        /// <summary>What the hint still says while the button is on: the Smelt and the Refine tab never clear it.</summary>
        [OnlyInTheFake]
        public string OldReason { get; set; } = string.Empty;

        [OnlyInTheFake]
        public int Forged { get; private set; }

        /// <summary>What the game does while it forges: the weapon, its window, what it says on the way.</summary>
        [OnlyInTheFake]
        public Action WeaponForged { get; set; } = () => { };

        [OnlyInTheFake]
        public string? MainReason =>
            IsInSmeltingMode && Smelting.CurrentSelectedItem == null ? "No item selected."
            : IsInRefinementMode && Refinement.CurrentSelectedAction == null ? "No item selected."
            : ForgeReason;

        /// <summary>How often the game was told that the choice on the Smelt tab is another one.</summary>
        [OnlyInTheFake]
        public int SmeltChoicesTaken { get; private set; }

        [OnlyInTheFake]
        public FakeMaterial Material(string name) => PlayerCurrentMaterials.Single(material => material.ResourceName == name);

        public void ExecuteSwitchToSmelting()
        {
            Switch(smelting: true);
            Smelting.MakeListAnew();
        }

        public void ExecuteSwitchToCrafting() => Switch(forging: true);

        public void ExecuteSwitchToRefinement() => Switch(refining: true);

        public void OnSmeltItemSelection() => SmeltChoicesTaken++;

        public void ExecuteMainAction()
        {
            if (IsInSmeltingMode)
            {
                Smelting.Smelt();
            }
            else if (IsInRefinementMode)
            {
                Refinement.Refine();
            }
            else
            {
                Forged++;
                WeaponForged();
            }
        }

        private void Switch(bool smelting = false, bool forging = false, bool refining = false)
        {
            IsInSmeltingMode = smelting;
            IsInCraftingMode = forging;
            IsInRefinementMode = refining;
            MainActionText = smelting ? SmeltingText : forging ? CraftingText : RefinementText;
        }
    }

    /// <summary>One of the nine materials, in the player's bag, in a recipe or in what a weapon yields.</summary>
    [StandsFor(SmithyTypes.Root + "CraftingResourceItemVM")]
    internal sealed class FakeMaterial
    {
        public FakeMaterial(string name, int amount)
        {
            ResourceName = name;
            ResourceAmount = amount;
        }

        public string ResourceName { get; }

        public int ResourceAmount { get; set; }

        public int ResourceChangeAmount { get; set; }

        public bool IsResourceAvailable { get; set; } = true;
    }

    /// <summary>A hero who can smith. The game's choice does not look at whether the hero is switched off.</summary>
    [StandsFor(SmithyTypes.Root + "CraftingAvailableHeroItemVM")]
    internal sealed class FakeSmith
    {
        public FakeSmith(string name, string stamina, int skill)
        {
            HeroData = new FakeHeroVM(name);
            StaminaPercentage = stamina;
            SmithySkillLevel = skill;
        }

        public FakeHeroVM HeroData { get; }

        public string StaminaPercentage { get; set; }

        public int SmithySkillLevel { get; }

        public bool IsSelected { get; set; }

        public bool IsDisabled { get; set; }

        public string PerksText { get; set; } = "No Smithing Perks";

        public List<FakeCraftingPerk> CraftingPerks { get; } = new List<FakeCraftingPerk>();

        public FakeBasicTooltip Hint { get; set; } = new FakeBasicTooltip(() => string.Empty);

        [OnlyInTheFake]
        public Action Chosen { get; set; } = () => { };

        public void ExecuteSelection() => Chosen();
    }

    [StandsFor(SmithyTypes.Root + "CraftingPerkVM")]
    internal sealed class FakeCraftingPerk
    {
        public FakeCraftingPerk(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    [StandsFor(SmithyTypes.Root + "CraftingHeroPopupVM")]
    internal sealed class FakeSmithPopup
    {
        public bool IsVisible { get; set; }

        public string SelectHeroText { get; set; } = "Select character for smithing";

        public List<FakeSmith> CraftingHeroes { get; } = new List<FakeSmith>();

        public void ExecuteOpenPopup() => IsVisible = true;
    }

    /// <summary>The Smelt tab. A locked weapon brings the game's question, and is smelted in its answer.</summary>
    [StandsFor(SmithyTypes.Smelting + "SmeltingVM")]
    internal sealed class FakeSmelting
    {
        [OnlyInTheFake]
        private readonly FakeSmithy _smithy;

        public FakeSmelting(FakeSmithy smithy)
        {
            _smithy = smithy;
        }

        public List<FakeSmeltingItem> SmeltableItemList { get; private set; } = new List<FakeSmeltingItem>();

        public FakeSmeltingItem? CurrentSelectedItem { get; set; }

        public FakeSmeltingSort SortController { get; } = new FakeSmeltingSort();

        [OnlyInTheFake]
        public bool IsAsking { get; private set; }

        /// <summary>What else a smelt changes: the smith's last stamina, the last charcoal.</summary>
        [OnlyInTheFake]
        public Action Smelted { get; set; } = () => { };

        /// <summary>
        /// The game makes its list anew each time the tab comes up. It looks for the chosen
        /// weapon by the item alone there, so every quality of it takes the choice in turn.
        /// </summary>
        [OnlyInTheFake]
        public void MakeListAnew()
        {
            SmeltableItemList = SmeltableItemList.ToList();
            SmeltableItemList.FindAll(item => item.Name == CurrentSelectedItem?.Name).ForEach(Choose);
        }

        [OnlyInTheFake]
        public FakeSmeltingItem Add(string name, int count = 1, string? quality = null)
        {
            var item = new FakeSmeltingItem(name, count, quality, Choose);
            SmeltableItemList.Add(item);
            return item;
        }

        [OnlyInTheFake]
        public void Smelt()
        {
            if (CurrentSelectedItem!.IsLocked)
            {
                IsAsking = true;
            }
            else
            {
                AnswerYes();
            }
        }

        [OnlyInTheFake]
        public void AnswerYes()
        {
            IsAsking = false;
            FakeSmeltingItem smelted = CurrentSelectedItem!;
            smelted.NumOfItems--;
            _smithy.Material("Charcoal").ResourceAmount--;
            SmeltableItemList = SmeltableItemList.Where(item => item.NumOfItems > 0).ToList();
            FakeSmeltingItem? next = SmeltableItemList.Find(item => item.Name == smelted.Name) ?? SmeltableItemList.FirstOrDefault();
            smelted.IsSelected = false;
            CurrentSelectedItem = null;
            if (next != null)
            {
                Choose(next);
            }

            Smelted();
        }

        private void Choose(FakeSmeltingItem item)
        {
            if (CurrentSelectedItem != null)
            {
                CurrentSelectedItem.IsSelected = false;
            }

            CurrentSelectedItem = item;
            item.IsSelected = true;
        }
    }

    [StandsFor(SmithyTypes.Smelting + "SmeltingItemVM")]
    internal sealed class FakeSmeltingItem
    {
        [OnlyInTheFake]
        private readonly Action<FakeSmeltingItem> _choose;

        public FakeSmeltingItem(string name, int count, string? quality, Action<FakeSmeltingItem> choose)
        {
            Name = name;
            NumOfItems = count;
            EquipmentElement = new FakeEquipmentElement(name, quality);
            _choose = choose;
        }

        public string Name { get; }

        public int NumOfItems { get; set; }

        public bool IsSelected { get; set; }

        public bool IsLocked { get; set; }

        public FakeEquipmentElement EquipmentElement { get; }

        public List<FakeMaterial> Yield { get; } = new List<FakeMaterial> { new FakeMaterial("Crude Iron", 1), new FakeMaterial("Wrought Iron", 5) };

        public List<FakeMaterial> InputMaterials { get; } = new List<FakeMaterial> { new FakeMaterial("Charcoal", 1) };

        public void ExecuteSelection() => _choose(this);
    }

    /// <summary>An item with its quality: the game's own name for it carries the quality word.</summary>
    [StandsFor("TaleWorlds.Core.EquipmentElement")]
    internal sealed class FakeEquipmentElement
    {
        public FakeEquipmentElement(string item, string? quality)
        {
            Item = new FakeSmithyItem(item);
            ItemModifier = quality == null ? null : new FakeItemModifier(quality);
        }

        public FakeSmithyItem Item { get; }

        public FakeItemModifier? ItemModifier { get; }

        public FakeTextObject GetModifiedItemName() =>
            new FakeTextObject(ItemModifier == null ? Item.StringId + " " : $"{ItemModifier.StringId} {Item.StringId} ");
    }

    [StandsFor("TaleWorlds.Core.ItemObject")]
    internal sealed class FakeSmithyItem
    {
        public FakeSmithyItem(string id)
        {
            StringId = id;
        }

        public string StringId { get; }
    }

    [StandsFor("TaleWorlds.Core.ItemModifier")]
    internal sealed class FakeItemModifier
    {
        public FakeItemModifier(string id)
        {
            StringId = id;
        }

        public string StringId { get; }
    }

    /// <summary>The three sort headers: a press sorts upward, the next one downward, and there is no way back to unsorted.</summary>
    [StandsFor(SmithyTypes.Smelting + "SmeltingSortControllerVM")]
    internal sealed class FakeSmeltingSort
    {
        public string SortTypeText { get; } = "Type";

        public string SortNameText { get; } = "Name";

        public string SortYieldText { get; } = "Yield";

        public int TypeState { get; set; }

        public int NameState { get; set; }

        public int YieldState { get; set; }

        [OnlyInTheFake]
        public int Resorted { get; private set; }

        public void SortByCurrentState() => Resorted++;

        public void ExecuteSortByType() => (TypeState, NameState, YieldState) = (TypeState == 1 ? 2 : 1, 0, 0);

        public void ExecuteSortByName() => (TypeState, NameState, YieldState) = (0, NameState == 1 ? 2 : 1, 0);

        public void ExecuteSortByYield() => (TypeState, NameState, YieldState) = (0, 0, YieldState == 1 ? 2 : 1);
    }

    /// <summary>The Refine tab: once a recipe is no longer possible, the game chooses nothing.</summary>
    [StandsFor(SmithyTypes.Refinement + "RefinementVM")]
    internal sealed class FakeRefinement
    {
        [OnlyInTheFake]
        private readonly FakeSmithy _smithy;

        public FakeRefinement(FakeSmithy smithy)
        {
            _smithy = smithy;
        }

        public List<FakeRecipe> AvailableRefinementActions { get; } = new List<FakeRecipe>();

        public FakeRecipe? CurrentSelectedAction { get; set; }

        /// <summary>What else a refining changes: the smith's last stamina.</summary>
        [OnlyInTheFake]
        public Action Refined { get; set; } = () => { };

        [OnlyInTheFake]
        public FakeRecipe Add(string output, FakeMaterial[] outputs, FakeMaterial[] inputs)
        {
            var recipe = new FakeRecipe(output, outputs, inputs, chosen =>
            {
                if (CurrentSelectedAction != null)
                {
                    CurrentSelectedAction.IsSelected = false;
                }

                CurrentSelectedAction = chosen;
                chosen.IsSelected = true;
            });
            AvailableRefinementActions.Add(recipe);
            return recipe;
        }

        [OnlyInTheFake]
        public void Refine()
        {
            FakeRecipe recipe = CurrentSelectedAction!;
            recipe.OutputMaterials.ForEach(material => _smithy.Material(material.ResourceName).ResourceAmount += material.ResourceAmount);
            recipe.InputMaterials.ForEach(material => _smithy.Material(material.ResourceName).ResourceAmount -= material.ResourceAmount);
            recipe.InputMaterials.ForEach(material =>
                material.IsResourceAvailable = _smithy.Material(material.ResourceName).ResourceAmount >= material.ResourceAmount);
            recipe.IsEnabled = recipe.InputMaterials.TrueForAll(material => material.IsResourceAvailable);
            if (!recipe.IsEnabled)
            {
                recipe.IsSelected = false;
                CurrentSelectedAction = null;
            }

            Refined();
        }
    }

    [StandsFor(SmithyTypes.Refinement + "RefinementActionItemVM")]
    internal sealed class FakeRecipe
    {
        [OnlyInTheFake]
        private readonly Action<FakeRecipe> _choose;

        public FakeRecipe(string output, FakeMaterial[] outputs, FakeMaterial[] inputs, Action<FakeRecipe> choose)
        {
            RefineFormula = new FakeFormula(output);
            OutputMaterials.AddRange(outputs);
            InputMaterials.AddRange(inputs);
            _choose = choose;
        }

        public FakeFormula RefineFormula { get; }

        public List<FakeMaterial> InputMaterials { get; } = new List<FakeMaterial>();

        public List<FakeMaterial> OutputMaterials { get; } = new List<FakeMaterial>();

        public bool IsSelected { get; set; }

        public bool IsEnabled { get; set; } = true;

        public void ExecuteSelectAction() => _choose(this);
    }

    [StandsFor("TaleWorlds.Core.Crafting+RefiningFormula")]
    internal sealed class FakeFormula
    {
        public FakeFormula(string output)
        {
            Output = output;
        }

        public string Output { get; }
    }
}
