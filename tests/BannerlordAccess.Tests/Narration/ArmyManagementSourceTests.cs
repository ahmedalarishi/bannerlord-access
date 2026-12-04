using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The army management screen against game version 1.5.7, opened from the kingdom screen's
    /// Armies tab: the army's strength and cost, the parties in the army, the parties that could
    /// join, and, while you lead an army, its cohesion boost and its disbanding. Round 116, step 4
    /// of the plan: every row is pinned over fakes that stand for the game's own view models. The
    /// screen has not been in the field yet: X2 of docs/FIELD-TESTS.md waits for a kingdom.
    /// </summary>
    public class ArmyManagementSourceTests : ScreenBuilderTests
    {
        private const string Screen = KingdomTypes.ArmyManagement + "ArmyManagementVM";

        private readonly FakeArmyManagement _army = new FakeArmyManagement();

        /// <summary>
        /// The game's Enter does nothing while the army cannot be confirmed, and the screen shows
        /// why on the greyed-out Done button: the screen's keys then add that reason, as the
        /// election popup's do (ArmyManagementVM.ExecuteDone, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheKeysSayWhyEnterDoesNothing_WhileTheGameGreysOutDone()
        {
            const string keys = "Up and down browse parties. Space adds or removes the focused party. "
                + "Enter confirms the army, Escape cancels.";
            ScreenDescriptor descriptor = Descriptor();

            Assert.Equal(keys, descriptor.DynamicAttachHint!(_army, Log));

            _army.CanConfirm = false;
            _army.DoneHint.HintText = "You don't have enough influence.";
            Assert.Equal(keys + " You don't have enough influence.", descriptor.DynamicAttachHint!(_army, Log));
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!;
        }

        /// <summary>
        /// A party that cannot join says the game's reason: the text its hover shows while the
        /// game finds it not eligible (ArmyManagementItemVM.ExecuteBeginHint, read from the game's
        /// code and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void APartyThatCannotJoinSaysTheGamesReason()
        {
            var busy = new FakeArmyParty("Aldric's Party", 64, 12, "Nearby");
            busy.CannotJoin("Already in another army.");
            _army.PartyList.Add(busy);
            ListSource source = Source();
            int row = Array.FindIndex(Spoken(source), line => line.StartsWith("Aldric's Party", StringComparison.Ordinal));

            Assert.True(source.IsDisabledAt(row));
            Assert.Equal("Already in another army.", source.DisabledReasonAt!(row));
        }

        /// <summary>
        /// Your own party's card in the army takes no click and no hover, so the screen shows
        /// no reason on it, though the game's check of the party still holds one, such as
        /// "Already in army." (ArmyCartItem and ArmyManagementItemVM, read from the game's code
        /// and the screen's prefab, v1.5.7). The row says no reason either.
        /// </summary>
        [Fact]
        public void YourOwnPartyCannotLeaveTheArmy_AndSaysNoReasonTheScreenDoesNotShow()
        {
            _army.PartiesInCart.Add(You());
            ListSource source = Source();

            Assert.Equal("Talia's Party, 120 men, your party", Spoken(source)[2]);
            Assert.True(source.IsDisabledAt(2));
            Assert.Null(source.DisabledReasonAt!(2));
        }

        /// <summary>
        /// Your own party as the game makes it: in the army, its card fixed, no cost, and the
        /// game's check of the party holding a reason the screen never shows on it.
        /// </summary>
        private static FakeArmyParty You()
        {
            var you = new FakeArmyParty("Talia's Party", 120, 0, string.Empty)
            {
                IsMainHero = true,
                IsInCart = true,
                IsTransferDisabled = true,
                IsCostRelevant = false,
            };
            you.CannotJoin("Already in army.");
            return you;
        }

        /// <summary>
        /// A party reads the columns of the screen's row in their order: Name, Strength, Distance
        /// and Cost; the clan's column is a banner (read from the screen's prefabs, v1.5.7).
        /// </summary>
        [Fact]
        public void APartyReadsTheColumnsOfTheScreensRowInTheirOrder()
        {
            _army.PartyList.Add(new FakeArmyParty("Aldric's Party", 64, 12, "Nearby"));

            Assert.Equal("Aldric's Party, 64 men, Nearby, cost 12 influence", Spoken(Source())[3]);
        }

        /// <summary>
        /// The first row reads the army's totals as the screen shows them, in the game's words:
        /// the strength, and the cost over your influence (ArmyManagementVM, read from the game's
        /// code and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheFirstRowReadsTheTotalsInTheGamesWords_WithYourInfluence()
        {
            _army.TotalStrength = 304;
            _army.TotalCost = 36;
            _army.TotalCostNumbersText = "36 / 250";

            Assert.Equal("Strength: 304, Total Cost: 36 / 250", Spoken(Source())[0]);
        }

        /// <summary>
        /// While you lead an army, the screen shows its cohesion as it will be with the boosts
        /// chosen there, then a "+10" button and the boost's cost in influence: the row reads
        /// them in that order, in the game's words (ArmyManagementVM, read from the game's code
        /// and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheBoostReadsTheCohesionAsTheScreenShowsIt_InTheGamesWords()
        {
            _army.PlayerHasArmy = true;
            _army.Cohesion = 60;
            _army.NewCohesion = 70;
            _army.CohesionBoostCost = 30;

            Assert.Equal("Cohesion: 70, +10, costs 30 influence", Spoken(Source())[3]);
        }

        private ListSource Source()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!.CustomListSource!(_army, Log)!;
        }
    }
}
