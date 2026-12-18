using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game menu's hint from its declaration, over fakes of the game's menu (round 150).
    /// Slash reaches the panel the game shows beside the menu, and Tab runs the option the
    /// game marks as leaving, which carries the key's sign (MapScreen.OnFrameTick and
    /// GameMenuVM.Refresh, read from the game's code, v1.5.7).
    /// </summary>
    public class GameMenuHintTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";

        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM();

        [Fact]
        public void BanditsWhoBlockTheWay_LeaveNoPanelOfASettlementAndNoWayOut()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.Encounter;
            foreach (string option in new[] { "Attack!", "Send troops.", "Try to get away.", "Surrender." })
            {
                _menu.ItemList.Add(new FakeGameMenuItemVM(option));
            }

            Assert.Equal(
                "Up and down browse options, Space selects. Slash opens the encounter panel.",
                Hint());
        }

        [Fact]
        public void ATown_HasItsPanel_AndTabChoosesTheOptionWithTheKey()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.SettlementWithBoth;
            _menu.ItemList.Add(new FakeGameMenuItemVM("Take a walk around the town center"));
            _menu.ItemList.Add(new FakeGameMenuItemVM("Leave", leaves: true));

            Assert.Equal(
                "Up and down browse options, Space selects. Slash opens the settlement panel. Tab chooses Leave.",
                Hint());
        }

        [Fact]
        public void AMenuWithoutAPanel_SaysNothingOfSlash()
        {
            _menu.MenuContext.GameMenu.OverlayType = FakeMenuOverlayType.None;
            _menu.ItemList.Add(new FakeGameMenuItemVM("Wait"));

            Assert.Equal("Up and down browse options, Space selects.", Hint());
        }

        private string? Hint()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!.DynamicAttachHint!(_menu, Log);
        }
    }
}
