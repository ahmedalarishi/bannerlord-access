using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The translation's sixth family (round 142, docs/TRANSLATION-FAMILIES.md): with the
    /// game's texts in German, "Selected:" and "you have" are German, from the mod's own file,
    /// where a player hears them. The smithy's Smelt and Refine tabs and the smith's choice,
    /// a weapon's count and a material a recipe is short of, and the battle's order panel. The
    /// trade's count is heard in its own tests. The game's words stay as the game gives them,
    /// here its German names of the tabs; the mod's other words around them, such as "from"
    /// in a recipe, "not enough" and the order panel's "and", stay English until a family
    /// takes them on.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class LabelWordsInGermanTests : SmithyTests
    {
        public LabelWordsInGermanTests()
        {
            // The game's own German names of the tabs (str_crafting_category_smelting and
            // _refinement, read from its files, v1.5.7). A tab's switch makes its name the big button's.
            Smithy.SmeltingText = "Einschmelzen";
            Smithy.RefinementText = "Verarbeiten";
        }

        private FakeRecipe Charcoal() =>
            Smithy.Refinement.Add("Charcoal", new[] { new FakeMaterial("Charcoal", 1) }, new[] { new FakeMaterial("Hardwood", 2) });

        /// <summary>Three cards of the battle's order panel, the first and the third selected.</summary>
        private static FormationCard[] FirstAndThirdSelected() => new[] { Card("1", true), Card("2", false), Card("3", true) };

        private static FormationCard Card(string key, bool selected) =>
            new FormationCard(key, new[] { ("Infantry", 10) }, 10, null, null, null, selected);

        /// <summary>Shift plus Enter smelts from any row, so the tab names the weapon the game holds as chosen.</summary>
        [Fact]
        public void TheSmeltTab_NamesTheChosenWeapon_InGerman()
        {
            Smithy.ExecuteSwitchToSmelting();
            Smithy.Smelting.Add("Falchion", quality: "Rostiger").ExecuteSelection();

            using (SpokenLanguage.German())
            {
                Assert.Equal("Einschmelzen Tab, 1 von 3. Ausgewählt: Rostiger Falchion", TabLine());
            }
        }

        [Fact]
        public void TheRefineTab_NamesTheChosenRecipe_InGerman()
        {
            Smithy.ExecuteSwitchToRefinement();
            Charcoal().ExecuteSelectAction();

            using (SpokenLanguage.German())
            {
                Assert.Equal("Verarbeiten Tab, 3 von 3. Ausgewählt: 1 Charcoal from 2 Hardwood", TabLine());
            }
        }

        /// <summary>The game chooses a recipe by itself when the smith changes, and the smith's line names it.</summary>
        [Fact]
        public void ASmith_OnTheRefineTab_NamesTheRecipeTheGameChose_InGerman()
        {
            Smithy.ExecuteSwitchToRefinement();
            FakeRecipe charcoal = Charcoal();
            charcoal.ExecuteSelectAction();
            var gudra = new FakeSmith("Gudra", "85%", 62);
            gudra.Chosen = () =>
            {
                Smithy.CurrentCraftingHero = gudra;
                charcoal.ExecuteSelectAction();
            };
            Smithy.CraftingHeroPopup.CraftingHeroes.AddRange(new[] { Smithy.CurrentCraftingHero, gudra });

            using (SpokenLanguage.German())
            {
                Assert.Equal(
                    "Smith: Gudra, stamina 85%, skill 62. Ausgewählt: 1 Charcoal from 2 Hardwood",
                    Press(Popup("CraftingHeroPopup"), "Gudra"));
            }
        }

        /// <summary>A weapon the player has more than one of says how many, on its row and on the big button's.</summary>
        [Fact]
        public void AWeaponToSmelt_SaysHowManyYouHave_InGerman()
        {
            Smithy.ExecuteSwitchToSmelting();
            Smithy.Smelting.Add("Falchion", count: 2, quality: "Rostiger").ExecuteSelection();
            ListSource source = Source();

            using (SpokenLanguage.German())
            {
                Assert.Equal(
                    "Rostiger Falchion, ausgewählt, Ihr habt 2, Yield: 1 Crude Iron, 5 Wrought Iron",
                    Spoken(source)[Find(source, "Rostiger Falchion")]);
                Assert.Equal("Einschmelzen: Rostiger Falchion, Ihr habt 2", Spoken(source).Last());
            }
        }

        /// <summary>A recipe the player lacks a material for says, as the screen's red does, how much they have of it.</summary>
        [Fact]
        public void ARecipeShortOfAMaterial_SaysHowMuchYouHave_InGerman()
        {
            Smithy.ExecuteSwitchToRefinement();
            Smithy.Material("Wrought Iron").ResourceAmount = 1;
            FakeRecipe iron = Smithy.Refinement.Add(
                "Iron3", new[] { new FakeMaterial("Iron", 1) }, new[] { new FakeMaterial("Wrought Iron", 2), new FakeMaterial("Charcoal", 1) });
            iron.IsEnabled = false;
            iron.InputMaterials.ForEach(material => material.IsResourceAvailable = false);
            ListSource source = Source();

            using (SpokenLanguage.German())
            {
                Assert.Equal(
                    "1 Iron from 2 Wrought Iron, 1 Charcoal, deaktiviert: not enough Wrought Iron, Ihr habt 1, not enough Charcoal, Ihr habt 0",
                    Read(source, "1 Iron"));
            }
        }

        /// <summary>The battle's order panel says, after its cards, which formations the orders go to.</summary>
        [Fact]
        public void TheOrderPanel_NamesTheSelectedFormations_InGerman()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal(
                    "1: Infantry 10. 2: Infantry 10. 3: Infantry 10. Ausgewählt: 1 and 3.",
                    OrderPanelWords.Cards(FirstAndThirdSelected()));
            }
        }

        /// <summary>
        /// The language is asked at every line: back in English, the mod's words are as they
        /// always were. The game's words are the fake's, which stay German.
        /// </summary>
        [Fact]
        public void BackInEnglish_TheWordsAreAsTheyWere()
        {
            Smithy.ExecuteSwitchToSmelting();
            Smithy.Smelting.Add("Falchion", count: 2, quality: "Rostiger").ExecuteSelection();
            ListSource source = Source();

            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                Assert.Equal("Einschmelzen Tab, 1 von 3. Ausgewählt: Rostiger Falchion", TabLine());

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("Einschmelzen tab, 1 of 3. Selected: Rostiger Falchion", TabLine());
                Assert.Equal("Einschmelzen: Rostiger Falchion, you have 2", Spoken(source).Last());
                Assert.Equal(
                    "1: Infantry 10. 2: Infantry 10. 3: Infantry 10. Selected: 1 and 3.",
                    OrderPanelWords.Cards(FirstAndThirdSelected()));
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level >= LogLevel.Warning);
            }
        }
    }
}
