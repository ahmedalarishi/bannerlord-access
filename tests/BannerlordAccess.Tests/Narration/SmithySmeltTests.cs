using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The Smelt tab (round 122). Space only chooses a weapon, the owner's word, and the
    /// Smelt row destroys one. The game chooses a weapon by itself after the last copy of
    /// another one, and a second press would then destroy something nobody heard of. So the
    /// choice stays with the very weapon that was smelted, or there is none.
    /// </summary>
    public class SmithySmeltTests : SmithyTests
    {
        private const string Rest = "You must rest and spend time before you can do this action.";

        public SmithySmeltTests()
        {
            Smithy.ExecuteSwitchToSmelting();
            Smithy.Material("Charcoal").ResourceAmount = 9;
            Smithy.CurrentCraftingHero.StaminaPercentage = "60%";
        }

        [Fact]
        public void AWeaponReadsItsQualityItsCountAndItsYield()
        {
            Smithy.Smelting.Add("Falchion", count: 2, quality: "Rusty");
            Smithy.Smelting.Add("Hatchet").IsLocked = true;

            Assert.Equal(
                new[]
                {
                    "Smelt tab, 1 of 3",
                    "Sort: none",
                    "Rusty Falchion, you have 2, Yield: 1 Crude Iron, 5 Wrought Iron",
                    "Hatchet, locked, Yield: 1 Crude Iron, 5 Wrought Iron",
                    "Smith: Ira, stamina 60%, skill 120",
                },
                Spoken(Source()).Take(5));
            Assert.Equal("Smelt, disabled: No item selected", PressMain(Source()));
        }

        /// <summary>The stats a sighted player hovers on a weapon: the game's own tooltip, through the smithy's seam (round 139).</summary>
        [Fact]
        public void Period_OnAWeapon_ReadsItsStats()
        {
            FakeSmeltingItem falchion = Smithy.Smelting.Add("Falchion", count: 2, quality: "Rusty");
            FakeSmeltingItem hatchet = Smithy.Smelting.Add("Hatchet");
            var game = new FakeSmithyGame();
            game.WeaponStatsOf[falchion] = "Rusty Falchion. Swing Damage: 71";
            game.WeaponStatsOf[hatchet] = "Hatchet. Swing Damage: 40";

            Assert.Equal("Hatchet. Swing Damage: 40", Inspect(game, "Hatchet"));
            Assert.Equal("Rusty Falchion. Swing Damage: 71", Inspect(game, "Rusty Falchion"));
        }

        [Fact]
        public void AnEmptyBagSaysSo()
        {
            Assert.Equal("No weapons to smelt.", Spoken(Source())[2]);
            Assert.Equal(NoAction, Press(Source(), "No weapons"));
        }

        [Fact]
        public void Space_OnlyChoosesTheWeapon_AndTheSmeltRowNamesIt()
        {
            FakeSmeltingItem falchion = Smithy.Smelting.Add("Falchion", count: 2, quality: "Rusty");

            Assert.Equal("Rusty Falchion, selected", Press(Source(), "Rusty Falchion"));

            Assert.Equal(2, falchion.NumOfItems);
            Assert.Equal("Rusty Falchion, selected, you have 2, Yield: 1 Crude Iron, 5 Wrought Iron", Spoken(Source())[2]);
            Assert.Equal("Smelt: Rusty Falchion, you have 2", Spoken(Source()).Last());
        }

        [Fact]
        public void AChoiceThatCannotBeSmelted_SaysTheGamesReason()
        {
            Smithy.Smelting.Add("Falchion");
            Smithy.ForgeReason = Rest;

            Assert.Equal($"Falchion, selected. {Rest}", Press(Source(), "Falchion"));
        }

        [Fact]
        public void AnOldReason_IsNotSaidWhileTheWeaponCanBeSmelted()
        {
            Smithy.Smelting.Add("Falchion");
            Smithy.OldReason = Rest;

            Assert.Equal("Falchion, selected", Press(Source(), "Falchion"));
        }

        [Fact]
        public void TheSmeltRow_SmeltsOne_AndSaysWhatIsLeft()
        {
            Smithy.Smelting.Add("Falchion", count: 2).ExecuteSelection();
            ListSource source = Source();

            Assert.Equal("event:/ui/crafting/smelt_success", source.SoundAt!(source.Count() - 1));
            Assert.Equal("Falchion smelted, 1 left. Charcoal 8, stamina 60%", PressMain(source));
            Assert.Equal("Smelt: Falchion", Spoken(source).Last());
        }

        [Fact]
        public void AfterTheLastCopy_NothingIsChosen_SoASecondPressDestroysNothing()
        {
            FakeSmeltingItem blade = Smithy.Smelting.Add("Highland Broad Blade");
            Smithy.Smelting.Add("Falchion").ExecuteSelection();
            ListSource source = Source();

            Assert.Equal("Falchion smelted, none left. Charcoal 8, stamina 60%", PressMain(source));

            Assert.Null(Smithy.Smelting.CurrentSelectedItem);
            Assert.False(blade.IsSelected);
            Assert.Equal(1, Smithy.SmeltChoicesTaken);
            Assert.Equal("Smelt, disabled: No item selected", PressMain(source));
            Assert.Equal(1, blade.NumOfItems);
        }

        /// <summary>The game looks for the same weapon and not for the same quality.</summary>
        [Fact]
        public void AfterTheLastRustyOne_TheGoodOneIsNotChosen()
        {
            FakeSmeltingItem good = Smithy.Smelting.Add("Falchion", quality: "Masterwork");
            Smithy.Smelting.Add("Falchion", quality: "Rusty").ExecuteSelection();

            Assert.Equal("Rusty Falchion smelted, none left. Charcoal 8, stamina 60%", PressMain(Source()));

            Assert.Null(Smithy.Smelting.CurrentSelectedItem);
            Assert.False(good.IsSelected);
        }

        /// <summary>The game's first match is another quality, and more of the smelted one are left.</summary>
        [Fact]
        public void TheChoiceStaysWithTheQualityThatWasSmelted()
        {
            Smithy.Smelting.Add("Falchion", quality: "Masterwork");
            FakeSmeltingItem rusty = Smithy.Smelting.Add("Falchion", count: 3, quality: "Rusty");
            rusty.ExecuteSelection();

            Assert.Equal("Rusty Falchion smelted, 2 left. Charcoal 8, stamina 60%", PressMain(Source()));

            Assert.Same(rusty, Smithy.Smelting.CurrentSelectedItem);
        }

        [Fact]
        public void WhenTheNextSmeltIsNotPossible_TheLineSaysWhy()
        {
            Smithy.Smelting.Add("Falchion", count: 2).ExecuteSelection();
            ListSource source = Source();
            Smithy.Smelting.Smelted = () => Smithy.ForgeReason = Rest;

            Assert.Equal($"Falchion smelted, 1 left. Charcoal 8, stamina 60%. {Rest}", PressMain(source));
        }

        /// <summary>The game asks before it smelts a weapon that is locked in the inventory, and smelts inside the answer.</summary>
        [Fact]
        public void ALockedWeapon_IsToldAfterTheGamesQuestion()
        {
            Smithy.Smelting.Add("Falchion").IsLocked = true;
            Smithy.Smelting.SmeltableItemList[0].ExecuteSelection();
            ListSource source = Source();

            Assert.Null(PressMain(source));
            Assert.True(Smithy.Smelting.IsAsking);
            Assert.Null(source.WhatHappened!());

            Smithy.Smelting.AnswerYes();

            Assert.Equal("Falchion smelted, none left. Charcoal 8, stamina 60%", source.WhatHappened!());
            Assert.Null(source.WhatHappened!());
        }

        [Fact]
        public void ANoToTheQuestion_IsNeverToldAsASmelt()
        {
            FakeSmeltingItem falchion = Smithy.Smelting.Add("Falchion");
            falchion.IsLocked = true;
            falchion.ExecuteSelection();
            ListSource source = Source();
            PressMain(source);

            // Back on the tab the game has made its list anew.
            Smithy.Smelting.MakeListAnew();

            Assert.Null(source.WhatHappened!());
            Assert.Same(falchion, Smithy.Smelting.CurrentSelectedItem);
        }

        [Fact]
        public void TheAlternateKey_LocksAndUnlocksTheWeapon()
        {
            FakeSmeltingItem falchion = Smithy.Smelting.Add("Falchion", quality: "Rusty");
            ListSource source = Source();
            int row = Find(source, "Rusty Falchion");

            Assert.Equal("Rusty Falchion, locked", source.AlternateAt!(row));
            Assert.True(falchion.IsLocked);
            Assert.Equal("Rusty Falchion, unlocked", source.AlternateAt!(row));
            Assert.False(falchion.IsLocked);
        }

        /// <summary>Type, Name, Yield: the three headers, in the screen's order. The game has no way back to unsorted.</summary>
        [Fact]
        public void TheSortRow_ChoosesTheHeaderWithLeftAndRight_AndSpaceTurnsTheOrder()
        {
            ListSource source = Source();

            Assert.Equal("Left and Right choose the order.", Press(source, "Sort"));
            Assert.Equal("Sort: none", Adjust(source, "Sort", -1));
            Assert.Equal("Sort: Type, ascending", Adjust(source, "Sort", 1));
            Assert.Equal("Sort: Name, ascending", Adjust(source, "Sort", 1));
            Assert.Equal("Sort: Name, descending", Press(source, "Sort"));
            Assert.Equal("Sort: Yield, ascending", Adjust(source, "Sort", 100));
            Assert.Equal("Sort: Yield, ascending", Adjust(source, "Sort", 1));
            Assert.Equal("Sort: Name, ascending", Adjust(source, "Sort", -1));
        }

        /// <summary>Shift plus Enter smelts from any row, so the tab names the weapon the game holds as chosen.</summary>
        [Fact]
        public void TheTabLine_NamesTheChosenWeapon()
        {
            Assert.Equal("Smelt tab, 1 of 3. Select an item to smelt", TabLine());

            Smithy.Smelting.Add("Falchion", quality: "Rusty").ExecuteSelection();

            Assert.Equal("Smelt tab, 1 of 3. Selected: Rusty Falchion", TabLine());

            Smithy.ForgeReason = "You don't have all required materials!";
            Assert.Equal("Smelt tab, 1 of 3. Selected: Rusty Falchion. You don't have all required materials!", TabLine());
        }

        /// <summary>The game leaves the list in the bag's order when the tab comes up, while the header shows the sort.</summary>
        [Theory]
        [InlineData("Smelt", 1)]
        [InlineData("Refine", 0)]
        public void TheListIsSortedAsItsHeaderSays_WhenTheTabComesUp(string tab, int resorted)
        {
            if (tab == "Refine")
            {
                Smithy.ExecuteSwitchToRefinement();
            }

            TabShown();
            TabLine();

            Assert.Equal(resorted, Smithy.Smelting.SortController.Resorted);
        }

        /// <summary>
        /// The game lets the last quality in the bag take the choice when the tab comes up
        /// again (found by the review of round 122). Shift plus Enter would destroy that one.
        /// </summary>
        [Fact]
        public void WithTwoQualitiesOfAWeapon_NoneIsChosenWhenTheTabComesUpAgain()
        {
            Smithy.Smelting.Add("Falchion", quality: "Rusty").ExecuteSelection();
            FakeSmeltingItem good = Smithy.Smelting.Add("Falchion", quality: "Masterwork");
            Smithy.ExecuteSwitchToRefinement();
            Smithy.ExecuteSwitchToSmelting();
            Assert.Same(good, Smithy.Smelting.CurrentSelectedItem);

            TabShown();

            Assert.Equal("Smelt tab, 1 of 3. Select an item to smelt", TabLine());
            Assert.False(good.IsSelected);
            Assert.Equal(1, Smithy.SmeltChoicesTaken);
        }

        [Fact]
        public void TheOnlyWeaponOfItsName_StaysChosenWhenTheTabComesUpAgain()
        {
            FakeSmeltingItem falchion = Smithy.Smelting.Add("Falchion", quality: "Rusty");
            falchion.ExecuteSelection();
            Smithy.Smelting.Add("Hatchet");
            Smithy.ExecuteSwitchToRefinement();
            Smithy.ExecuteSwitchToSmelting();

            TabShown();

            Assert.Same(falchion, Smithy.Smelting.CurrentSelectedItem);
        }

        [Fact]
        public void TheHeadingKey_StopsAtTheWeaponsTheSmithAndTheMaterials()
        {
            Smithy.Smelting.Add("Falchion");
            Smithy.Smelting.Add("Hatchet");

            Assert.Equal(
                new[] { "Falchion, Yield: 1 Crude Iron, 5 Wrought Iron", "Smith: Ira, stamina 60%, skill 120", "Iron Ore: 0" },
                HeadingStops(Source()));
        }
    }
}
