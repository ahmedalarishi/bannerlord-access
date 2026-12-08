using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The Refine tab (round 122): a recipe reads what it makes first, then what it takes.
    /// Space chooses it and the Refine row refines, as on the Smelt tab.
    /// </summary>
    public class SmithyRefineTests : SmithyTests
    {
        private readonly FakeRecipe _charcoal;
        private readonly FakeRecipe _iron;

        public SmithyRefineTests()
        {
            Smithy.ExecuteSwitchToRefinement();
            Smithy.CurrentCraftingHero.StaminaPercentage = "94%";
            Smithy.Material("Hardwood").ResourceAmount = 5;
            Smithy.Material("Wrought Iron").ResourceAmount = 1;
            _charcoal = Smithy.Refinement.Add("Charcoal", Of(("Charcoal", 1)), Of(("Hardwood", 2)));
            _iron = Smithy.Refinement.Add("Iron3", Of(("Iron", 1), ("Crude Iron", 1)), Of(("Wrought Iron", 2), ("Charcoal", 1)));
            _iron.IsEnabled = false;
            _iron.InputMaterials.ForEach(material => material.IsResourceAvailable = false);
        }

        private static FakeMaterial[] Of(params (string Name, int Amount)[] materials) =>
            materials.Select(material => new FakeMaterial(material.Name, material.Amount)).ToArray();

        /// <summary>The screen writes a short material in red; the row says which one, and how many there are.</summary>
        [Fact]
        public void ARecipeReadsWhatItMakesAndWhatItTakes_AndWhatIsShort()
        {
            ListSource source = Source();

            Assert.Equal("Refine tab, 3 of 3", Spoken(source)[0]);
            Assert.Equal("1 Charcoal from 2 Hardwood", Read(source, "1 Charcoal"));
            Assert.Equal(
                "1 Iron, 1 Crude Iron from 2 Wrought Iron, 1 Charcoal, "
                    + "disabled: not enough Wrought Iron, you have 1, not enough Charcoal, you have 0",
                Read(source, "1 Iron"));
        }

        [Fact]
        public void Space_OnlyChoosesTheRecipe_AndTheRefineRowNamesIt()
        {
            Assert.Equal("1 Charcoal from 2 Hardwood, selected", Press(Source(), "1 Charcoal"));

            Assert.Equal(5, Smithy.Material("Hardwood").ResourceAmount);
            Assert.Equal("1 Charcoal from 2 Hardwood, selected", Read(Source(), "1 Charcoal"));
            Assert.Equal("Refine: 1 Charcoal from 2 Hardwood", Spoken(Source()).Last());
        }

        /// <summary>The game would take a click of the mod's on a grey recipe, which a mouse cannot give.</summary>
        [Fact]
        public void ARecipeThatIsOff_IsNotChosen()
        {
            Press(Source(), "1 Iron");

            Assert.Null(Smithy.Refinement.CurrentSelectedAction);
        }

        [Fact]
        public void TheRefineRow_Refines_AndSaysTheMaterialsItChanged()
        {
            _charcoal.ExecuteSelectAction();
            ListSource source = Source();

            Assert.Equal("event:/ui/crafting/refine_success", source.SoundAt!(source.Count() - 1));
            Assert.Equal("Refined. Charcoal 1, Hardwood 3, stamina 94%", PressMain(source));
            Assert.Equal("Refined. Charcoal 2, Hardwood 1, stamina 94%. Not enough Hardwood", PressMain(source));
            Assert.Equal("Refine, disabled: No item selected", PressMain(source));
        }

        [Fact]
        public void WhenTheSmithIsTired_TheLineSaysTheGamesReason()
        {
            _charcoal.ExecuteSelectAction();
            ListSource source = Source();
            Smithy.ForgeReason = null;
            Smithy.Refinement.Refined = () => Smithy.ForgeReason = "You must rest and spend time before you can do this action.";

            Assert.Equal(
                "Refined. Charcoal 1, Hardwood 3, stamina 94%. You must rest and spend time before you can do this action.",
                PressMain(source));
        }

        [Fact]
        public void TheTabLine_NamesTheRecipeTheGameHasChosen()
        {
            Assert.Equal("Refine tab, 3 of 3. Select an item to refine", TabLine());

            _charcoal.ExecuteSelectAction();

            Assert.Equal("Refine tab, 3 of 3. Selected: 1 Charcoal from 2 Hardwood", TabLine());

            Smithy.ForgeReason = "You must rest and spend time before you can do this action.";
            Assert.Equal(
                "Refine tab, 3 of 3. Selected: 1 Charcoal from 2 Hardwood. You must rest and spend time before you can do this action.",
                TabLine());
        }
    }
}
