using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the smithy shows on every tab (round 122): the tab row, the smith, the nine
    /// materials and the big button, which stands last.
    /// </summary>
    public class SmithyShellTests : SmithyTests
    {
        [Fact]
        public void TheListOpensWithTheTab_AndClosesWithTheSmithTheMaterialsAndTheButton()
        {
            Smithy.Material("Crude Iron").ResourceAmount = 12;
            Smithy.Material("Crude Iron").ResourceChangeAmount = -2;
            Smithy.Material("Charcoal").ResourceAmount = 3;

            string[] rows = Spoken(Source());

            Assert.Equal("Forge tab, 2 of 3", rows[0]);
            Assert.Equal(
                new[]
                {
                    "Smith: Ira, stamina 100%, skill 120",
                    "Iron Ore: 0",
                    "Crude Iron: 12 (-2)",
                    "Wrought Iron: 0",
                    "Iron: 0",
                    "Steel: 0",
                    "Fine Steel: 0",
                    "Thamaskene Steel: 0",
                    "Hardwood: 0",
                    "Charcoal: 3",
                    "Forge",
                },
                rows.Skip(rows.Length - 11));
        }

        /// <summary>Q, E and the mod's Tab go round in a circle, and so do Left and Right on the tab row.</summary>
        [Fact]
        public void TheTabsGoRoundInACircle()
        {
            Assert.True(Screen.TabSwitch!(Smithy, Log, 1));
            Assert.Equal("Refine tab, 3 of 3", Spoken(Source())[0]);

            Screen.TabSwitch!(Smithy, Log, 1);
            Assert.Equal("Smelt tab, 1 of 3", Spoken(Source())[0]);

            // Shift makes a step of a hundred on this screen; on the tab row it is one tab.
            Assert.Null(Adjust(Source(), "Smelt tab", -100));
            Assert.Equal("Refine tab, 3 of 3", Spoken(Source())[0]);
        }

        [Fact]
        public void EachTabHasItsOwnSoundOfTheGames()
        {
            string?[] sounds = Enumerable.Range(0, 3).Select(_ =>
            {
                Screen.TabSwitch!(Smithy, Log, 1);
                return Screen.TabSound!(Smithy, Log);
            }).ToArray();

            Assert.Equal(
                new[] { "event:/ui/crafting/refine_tab", "event:/ui/crafting/smelt_tab", "event:/ui/crafting/craft_tab" },
                sounds);
        }

        [Fact]
        public void TheForgeTab_OpensWithTheWorkInHand()
        {
            Assert.Equal("Forge tab, 2 of 3. One Handed Sword", TabLine());
        }

        /// <summary>The smith's card: Space opens the chooser, and Period reads what the mouse would show.</summary>
        [Fact]
        public void TheSmithRow_OpensTheChooser_AndPeriodReadsTheCardsHint()
        {
            Smithy.CurrentCraftingHero.Hint = new FakeBasicTooltip(() => "Smithy Stamina: 131 / 131");

            Assert.Equal("Smithy Stamina: 131 / 131", Inspect(Source(), "Smith:"));
            Assert.Null(Press(Source(), "Smith:"));
            Assert.True(Smithy.CraftingHeroPopup.IsVisible);
        }

        [Fact]
        public void AMaterial_HasNoAction()
        {
            Assert.Equal(NoAction, Press(Source(), "Charcoal"));
        }

        /// <summary>The window with the finished weapon speaks for the press, so the row says nothing.</summary>
        [Fact]
        public void TheForgeRow_IsTheMainRow_AndForgesWithTheGamesHammer()
        {
            ListSource source = Source();
            int last = source.Count() - 1;

            Assert.Equal(RowMarks.MainAction, source.MarksAt!(last));
            Assert.Equal("event:/ui/crafting/craft_success", source.SoundAt!(last));
            Assert.Null(PressMain(source));
            Assert.Equal(1, Smithy.Forged);
        }

        [Fact]
        public void TheForgeRow_SaysTheGamesReason_AndDoesNotForgeWhileItIsOff()
        {
            Smithy.ForgeReason = "You don't have all required materials!";

            Assert.Equal("Forge, disabled: You don't have all required materials!", PressMain(Source()));
            Assert.Equal(0, Smithy.Forged);
        }

        /// <summary>The cursor follows its row (round 122), so no two rows may be taken for each other.</summary>
        [Fact]
        public void EveryRowOnEveryTab_HasAnIdentityOfItsOwn()
        {
            Smithy.WeaponDesign.AddPieces("Blade", "Simple Warsword Blade");
            Smithy.Smelting.Add("Falchion", quality: "Rusty");
            Smithy.Smelting.Add("Falchion");
            Smithy.Refinement.Add("Charcoal", new[] { new FakeMaterial("Charcoal", 1) }, new[] { new FakeMaterial("Hardwood", 2) });

            for (int tab = 0; tab < 3; tab++)
            {
                object?[] identities = Identities(Source()).ToArray();
                Assert.DoesNotContain(null, identities);
                Assert.Equal(identities.Length, identities.Distinct().Count());
                Screen.TabSwitch!(Smithy, Log, 1);
            }
        }
    }
}
