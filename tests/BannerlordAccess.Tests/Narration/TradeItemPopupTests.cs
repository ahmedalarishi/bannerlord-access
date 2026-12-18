using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Period on the inventory and trade screen (rounds 86 and 137): the item popup a sighted
    /// player hovers, read through its seam. The screen asks the popup for the row's stats and
    /// its trade rumors, and says them in that order.
    /// </summary>
    public class TradeItemPopupTests : ScreenBuilderTests
    {
        private const string InventoryScreen = "TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM";

        private readonly FakeItemPopup _popup = new FakeItemPopup();
        private readonly object _row = new object();
        private readonly object _otherRow = new object();

        private string? Period(object row)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry, new ModSettings(), _popup, new FakeSmithyGame(), new KnownScreens.NoGame(), new FakeNameDialog());
            return registry.Find(InventoryScreen)!.ItemInspect!(row, Log);
        }

        [Fact]
        public void PeriodSaysTheRowsStats_ThenItsTradeRumors()
        {
            _popup.StatsOf[_row] = "Leather Cap. Head Armor: 9";
            _popup.RumorsOf[_row] = "Trade rumors: Can sell at Sargot for: 120";
            _popup.StatsOf[_otherRow] = "Hunting Bow. Damage: 20";
            _popup.RumorsOf[_otherRow] = "Trade rumors: Can buy at Sargot for: 80";

            Assert.Equal("Leather Cap. Head Armor: 9. Trade rumors: Can sell at Sargot for: 120", Period(_row));
        }

        [Fact]
        public void PeriodSaysNothing_WhereThePopupHasNothing()
        {
            Assert.Null(Period(_row));
        }
    }
}
