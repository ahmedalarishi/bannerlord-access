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

        private ListSource Source()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!.CustomListSource!(_army, Log)!;
        }
    }
}
