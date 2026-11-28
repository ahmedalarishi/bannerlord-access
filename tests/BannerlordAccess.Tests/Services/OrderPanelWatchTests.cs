using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// When "Orders open" and "Orders closed" are said (round 111). The game's order
    /// panel opens in three ways: on its own key (Backspace), on a digit that selects a
    /// formation, and on an order key that opens a set. Only the first is silent today:
    /// a digit says whom it selected and an order key reads its set. So only the panel's
    /// own key says "Orders open". And the panel closes by itself after every order,
    /// which the order's own line has just said: "Orders closed" is for a panel that
    /// was closed without an order.
    /// </summary>
    public class OrderPanelWatchTests
    {
        private static OrderPanelChange Frame(OrderPanelWatch watch, bool shown, bool panelKey = false, bool ordered = false)
        {
            return watch.Observe(shown, panelKey, ordered);
        }

        [Fact]
        public void OpenedWithItsOwnKey_ItSaysSo()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: false);

            Assert.Equal(OrderPanelChange.Opened, Frame(watch, shown: true, panelKey: true));
        }

        [Fact]
        public void TheGameMayAnswerTheKeyAFrameLater()
        {
            // The mod reads the key raw; the game's own handler may run before or after the mod in a frame.
            var watch = new OrderPanelWatch();
            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: false, panelKey: true));

            Assert.Equal(OrderPanelChange.Opened, Frame(watch, shown: true));
        }

        [Fact]
        public void OpenedByADigitOrAnOrderKey_NothingIsAdded()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: false);

            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: true));
        }

        [Fact]
        public void AKeyPressLongAgoDoesNotCount()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: false, panelKey: true); // refused by the game: no troops to command
            for (int frame = 0; frame < 10; frame++)
            {
                Frame(watch, shown: false);
            }

            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: true)); // opened later by a digit
        }

        [Fact]
        public void ClosedWithoutAnOrder_ItSaysSo()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: true, panelKey: true);

            Assert.Equal(OrderPanelChange.Closed, Frame(watch, shown: false, panelKey: true));
        }

        [Fact]
        public void ClosedByEscapeOrAnythingElseWithoutAnOrder_ItSaysSoToo()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: true);

            Assert.Equal(OrderPanelChange.Closed, Frame(watch, shown: false));
        }

        [Fact]
        public void ClosedBecauseAnOrderWasGiven_TheOrdersOwnLineIsEnough()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: true);
            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: true, ordered: true));

            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: false));
        }

        [Fact]
        public void TheOrderAndTheClosingMayComeInOneFrame()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: true);

            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: false, ordered: true));
        }

        [Fact]
        public void AnOrderLongBeforeTheClosingDoesNotSilenceIt()
        {
            // A battle's deployment keeps the panel open after an order.
            var watch = new OrderPanelWatch();
            Frame(watch, shown: true, ordered: true);
            for (int frame = 0; frame < 10; frame++)
            {
                Frame(watch, shown: true);
            }

            Assert.Equal(OrderPanelChange.Closed, Frame(watch, shown: false));
        }

        [Fact]
        public void StayingAsItIs_NothingIsSaid()
        {
            var watch = new OrderPanelWatch();

            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: false));
            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: false));
            Frame(watch, shown: true);
            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: true));
        }

        [Fact]
        public void ForgettingStartsAfresh_ForANewBattle()
        {
            var watch = new OrderPanelWatch();
            Frame(watch, shown: true);

            watch.Forget();

            Assert.Equal(OrderPanelChange.None, Frame(watch, shown: false)); // not "closed": nothing was open in this battle
        }
    }
}
