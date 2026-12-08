using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The smithy's four windows in which something is chosen (round 122): the smith, an
    /// order, the weapon type, an earlier design. Space or Enter chooses and closes at once,
    /// and says what came of it. None of it spends anything.
    /// </summary>
    public class SmithyPopupTests : SmithyTests
    {
        private const string Smiths = "CraftingHeroPopup";
        private const string Orders = "WeaponDesign.CraftingOrderPopup";
        private const string Types = "WeaponDesign.WeaponClassSelectionPopup";
        private const string History = "WeaponDesign.CraftingHistory";
        private const string NoStamina = "You must rest and spend time before you can craft an item.";

        private readonly FakeSmith _gudra = new FakeSmith("Gudra the Shieldmaiden", "85%", 62);
        private readonly FakeWeaponClass _dagger = new FakeWeaponClass("Dagger", "Dagger", unlocked: 6);
        private readonly FakeWeaponClass _sword = new FakeWeaponClass("One Handed Sword", "OneHandedSword", unlocked: 5) { IsSelected = true };
        private readonly FakePieceList _blades;

        public SmithyPopupTests()
        {
            Smithy.CurrentCraftingHero.IsSelected = true;
            Smithy.CraftingHeroPopup.CraftingHeroes.AddRange(new[] { Smithy.CurrentCraftingHero, _gudra });
            _gudra.Chosen = () => Smithy.CurrentCraftingHero = _gudra;
            Design.WeaponClassSelectionPopup.WeaponClasses.AddRange(new[] { _dagger, _sword });
            _blades = Design.AddPieces("Blade", "Simple Warsword Blade", "Tournament Flat Blade");
            Design.SetNumber("Weight: ", "1.25");
        }

        private FakeWeaponDesign Design => Smithy.WeaponDesign;

        private FakeOrder AddOrder(string type, string owner, int price, params string[] wanted)
        {
            var order = new FakeOrder(type, owner, price);
            order.WeaponAttributes.AddRange(wanted.Select(text => new FakeWeaponAttribute(text)));
            order.Taken = () => Design.ActiveCraftingOrder = order;
            Design.CraftingOrderPopup.CraftingOrders.Add(order);
            return order;
        }

        [Fact]
        public void TheSmiths_ReadTheirCards()
        {
            _gudra.PerksText = "Smithing Perks";
            _gudra.CraftingPerks.AddRange(new[] { new FakeCraftingPerk("Efficient Charcoal Maker"), new FakeCraftingPerk("Curious Smelter") });
            ListSource source = Popup(Smiths);

            Assert.Equal("Ira, selected, stamina 100%, skill 120, No Smithing Perks", Read(source, "Ira"));
            Assert.Equal(
                "Gudra the Shieldmaiden, stamina 85%, skill 62, Smithing Perks: Efficient Charcoal Maker, Curious Smelter",
                Read(source, "Gudra"));
        }

        /// <summary>The game's own choice does not look at the card: an order too hard for the hero would stay in hand.</summary>
        [Fact]
        public void ASmithWhoCannotDoTheOrder_SaysWhy_AndIsNotChosen()
        {
            _gudra.IsDisabled = true;
            _gudra.Hint = new FakeBasicTooltip(() => "This hero can not craft this item.");

            Assert.Equal(
                "Gudra the Shieldmaiden, disabled: This hero can not craft this item, stamina 85%, skill 62, No Smithing Perks",
                Read(Popup(Smiths), "Gudra"));
            Press(Popup(Smiths), "Gudra");
            Assert.Equal("Ira", Smithy.CurrentCraftingHero.HeroData.NameText);
        }

        [Fact]
        public void ASmith_IsChosen_AndSaysWhatThatDoesToTheBigButton()
        {
            Assert.Equal("Smith: Gudra the Shieldmaiden, stamina 85%, skill 62", Press(Popup(Smiths), "Gudra"));

            _gudra.Chosen = () => Smithy.ForgeReason = NoStamina;
            Assert.Equal(
                "Smith: Gudra the Shieldmaiden, stamina 85%, skill 62. Forge, disabled: " + NoStamina, Press(Popup(Smiths), "Gudra"));
            _gudra.Chosen = () => Smithy.ForgeReason = null;
            Assert.Equal("Smith: Gudra the Shieldmaiden, stamina 85%, skill 62. Forge, enabled", Press(Popup(Smiths), "Gudra"));
        }

        /// <summary>Each smith has recipes of their own, and the game chooses one by itself.</summary>
        [Fact]
        public void ASmith_OnTheRefineTab_SaysTheRecipeTheGameChose()
        {
            Smithy.ExecuteSwitchToRefinement();
            FakeRecipe steel = Smithy.Refinement.Add(
                "Steel", new[] { new FakeMaterial("Steel", 1) }, new[] { new FakeMaterial("Iron", 2), new FakeMaterial("Charcoal", 1) });
            _gudra.Chosen = () =>
            {
                Smithy.CurrentCraftingHero = _gudra;
                steel.ExecuteSelectAction();
            };

            Assert.Equal(
                "Smith: Gudra the Shieldmaiden, stamina 85%, skill 62. Selected: 1 Steel from 2 Iron, 1 Charcoal. Refine, enabled",
                Press(Popup(Smiths), "Gudra"));
        }

        [Fact]
        public void TheOrders_ReadTheirCards()
        {
            AddOrder(
                "Dagger", "Ector", 310,
                "Weapon Reach: <span style=\"Value\">42.0</span>", "Swing Speed: <span style=\"Value\">121</span>").IsQuestOrder = true;
            FakeOrder axe = AddOrder("One Handed Axe", "Ector", 1150, "Weapon Reach: <span style=\"Value\">62,0</span>");
            axe.OrderDifficultyValueText = "100";
            axe.IsDifficultySuitableForHero = false;
            Design.ActiveCraftingOrder = new FakeOrder("One Handed Axe", "Ector", 1150) { CraftingOrder = axe.CraftingOrder };
            FakeOrder sword = AddOrder("Two Handed Sword", "Derthert", 14200);
            sword.IsEnabled = false;
            ListSource source = Popup(Orders);

            Assert.Equal(
                "Dagger, for Ector, part of your quest, Weapon Reach: 42, Swing Speed: 121, Difficulty: 50, price 310",
                Read(source, "Dagger"));
            Assert.Equal(
                "One Handed Axe, for Ector, selected, Weapon Reach: 62, Difficulty: 100, hard for this smith, price 1150",
                Read(source, "One Handed Axe"));
            Assert.Equal(
                "Two Handed Sword, for Derthert, disabled: Can not be crafted, Difficulty: 50, price 14200",
                Read(source, "Two Handed Sword"));
            Press(source, "Two Handed Sword");
            Assert.Same(axe.CraftingOrder, Design.ActiveCraftingOrder.CraftingOrder);
        }

        [Fact]
        public void AnOrder_IsTaken_AndSaysTheWholeWeapon()
        {
            AddOrder("Dagger", "Ector", 310);

            Assert.Equal(
                "Dagger, for Ector, price 310. Blade: Simple Warsword Blade, tier 1. Weight 1.25. "
                    + "Difficulty 50, Order Difficulty 80, Smithing 35.",
                Press(Popup(Orders), "Dagger"));
        }

        /// <summary>The game would put the pieces back to where the order began; the player's weapon stays as it is.</summary>
        [Fact]
        public void TheOrderInHand_OnlyClosesTheWindow()
        {
            FakeOrder order = AddOrder("Dagger", "Ector", 310);
            Design.ActiveCraftingOrder = order;
            Design.CraftingOrderPopup.IsVisible = true;
            order.Taken = () => _blades.Pieces[1].ExecuteSelect();

            Assert.Equal("Dagger, for Ector, selected", Press(Popup(Orders), "Dagger"));
            Assert.Same(_blades.Pieces[0], _blades.SelectedPiece);
            Assert.False(Design.CraftingOrderPopup.IsVisible);
        }

        [Fact]
        public void TheWeaponTypes_ReadTheirCards_AndOneIsTaken()
        {
            _dagger.HasNewlyUnlockedPieces = true;
            _dagger.Taken = () => Design.CurrentCraftedWeaponTypeText = "Dagger";
            ListSource source = Popup(Types);

            Assert.Equal(
                new[] { "Dagger, new pieces, Unlocked Parts: 6", "One Handed Sword, selected, Unlocked Parts: 5" }, Spoken(source));
            Assert.Equal("One Handed Sword, selected", Press(source, "One Handed Sword"));
            Assert.Equal(
                "Dagger. Blade: Simple Warsword Blade, tier 1. Weight 1.25. Difficulty 50, Smithing 35.", Press(source, "Dagger"));
        }

        /// <summary>The type in hand is pressed all the same: the game then closes the window, and keeps the weapon.</summary>
        [Fact]
        public void TheWeaponTypeInHand_ClosesTheWindow()
        {
            int pressed = 0;
            _sword.Taken = () => pressed++;

            Press(Popup(Types), "One Handed Sword");

            Assert.Equal(1, pressed);
        }

        /// <summary>
        /// The game keeps the newest design last and stacks the list from the bottom up, so
        /// it stands on top. The picture of the type is the only word a design's name may lack.
        /// </summary>
        [Fact]
        public void TheHistory_ReadsItsDesigns_WithTheTypeWhereTheNameLacksIt()
        {
            Design.CraftingHistory.Add("Crafted One Handed Sword", "OneHandedSword", () => { });
            Design.CraftingHistory.Add("Oath", "Dagger", () => { });
            ListSource source = Popup(History);

            Assert.Equal(new[] { "Oath, Dagger", "Crafted One Handed Sword" }, Spoken(source));
            Assert.Equal("Swing Speed: 94", PopupScreen(History).ItemInspect!(source.ItemAt!(0)!, Log));
        }

        /// <summary>
        /// On the screen a click and the Done button. The game then leaves the last piece's
        /// size out of the numbers until the next change, so it is asked for them once more.
        /// </summary>
        [Fact]
        public void ADesignFromTheHistory_IsTakenAtOnce_WithItsNumbersRight()
        {
            Design.CraftingHistory.Add("Crafted One Handed Sword", "OneHandedSword", () => _blades.Pieces[1].ExecuteSelect());
            Design.CraftingHistory.IsVisible = true;

            Assert.Equal("Blade: Tournament Flat Blade, tier 1.", Press(Popup(History), "Crafted"));
            Assert.Equal(1, Design.Refreshed);
            Assert.False(Design.CraftingHistory.IsVisible);
        }
    }
}
