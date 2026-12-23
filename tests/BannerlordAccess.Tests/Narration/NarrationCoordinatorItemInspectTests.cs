using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Two per-item gestures beyond Space (user design, first user: the trade screen):
    /// Period INSPECTS the focused item — the sighted hover tooltip, stats and all —
    /// and U runs the screen's ALTERNATE action (equip from your items, unequip from
    /// the equipped slots). Both are descriptor-driven delegates over the live item;
    /// screens without them stay silent.
    /// </summary>
    public class NarrationCoordinatorItemInspectTests
    {
        private sealed class FakeItem
        {
            public FakeItem(string name)
            {
                Name = name;
            }

            public string Name { get; }

            public bool Equipped { get; private set; }

            public void Equip() => Equipped = true;
        }

        private sealed class FakeShop
        {
            public List<FakeItem> Items { get; } = new List<FakeItem> { new FakeItem("Hunting Bow") };
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator(bool withDelegates)
        {
            var descriptor = new ScreenDescriptor("Trade")
            {
                ListPropertyName = "Items",
                ItemTextProperty = "Name",
            };
            if (withDelegates)
            {
                descriptor.ItemInspect = (item, log) =>
                    $"{((FakeItem)item).Name}. Swing damage 24. Speed 91.";
                descriptor.ItemAlternateAction = (item, log) =>
                {
                    ((FakeItem)item).Equip();
                    return $"Equipped {((FakeItem)item).Name}.";
                };
            }

            _registry.Register(typeof(FakeShop).FullName!, descriptor);
            return new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        [Fact]
        public void Period_ReadsTheFocusedItemsInspection()
        {
            var coordinator = CreateCoordinator(withDelegates: true);
            coordinator.OnMovieLoaded("Inventory", new FakeShop());
            coordinator.MoveNext();

            coordinator.InspectCurrentItem();

            Assert.Equal("Hunting Bow. Swing damage 24. Speed 91.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void Inspection_WithNothingToSay_IsHonest()
        {
            var coordinator = CreateCoordinator(withDelegates: true);
            var shop = new FakeShop();
            coordinator.OnMovieLoaded("Inventory", shop);
            coordinator.MoveNext();
            _registry.Resolve(typeof(FakeShop))!.ItemInspect = (item, log) => null;

            coordinator.InspectCurrentItem();

            Assert.Equal("No details.", _reader.Announced.Last().Text);
        }

        /// <summary>A heading and a button of the mod's own: the row hands over nothing.</summary>
        private static ListSource RowsWithNothingBehindThem() => PanelRow.ToSource(
            () => new List<PanelRow> { PanelRow.Heading(() => "Parties"), new PanelRow(() => "Close", activate: () => { }) });

        /// <summary>A list that hands over nothing for any of its rows.</summary>
        private static ListSource AListOfWordsAlone() => new ListSource(
            count: () => 1, textAt: _ => "A line", isDisabledAt: _ => false, isHiddenAt: _ => false, activateAt: _ => { });

        private NarrationCoordinator OnTheScreen(ListSource rows, bool withAnInspector)
        {
            var descriptor = new ScreenDescriptor("Panel") { CustomListSource = (_, _) => rows };
            if (withAnInspector)
            {
                descriptor.ItemInspect = (item, log) => "Never asked.";
            }

            _registry.Register(typeof(FakeShop).FullName!, descriptor);
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("SettlementOverlay", new FakeShop());
            return coordinator;
        }

        private IEnumerable<string> SaidAtPeriod(NarrationCoordinator coordinator)
        {
            _reader.Announced.Clear();
            coordinator.InspectCurrentItem();
            return _reader.Announced.Select(said => said.Text);
        }

        /// <summary>
        /// Round 164: such a row was silent among rows that answer the key, as "Siege engines" in a
        /// siege's menu and the name at the top of a settlement's panel were.
        /// </summary>
        [Fact]
        public void ARowWithNothingBehindIt_SaysThatThereIsNoMore()
        {
            NarrationCoordinator coordinator = OnTheScreen(RowsWithNothingBehindThem(), withAnInspector: true);

            coordinator.MoveNext();
            Assert.Equal(new[] { "No details." }, SaidAtPeriod(coordinator));
            coordinator.MoveNext();
            Assert.Equal(new[] { "No details." }, SaidAtPeriod(coordinator));
        }

        [Fact]
        public void AListOfWordsAlone_SaysThatThereIsNoMore()
        {
            NarrationCoordinator coordinator = OnTheScreen(AListOfWordsAlone(), withAnInspector: true);

            coordinator.MoveNext();
            Assert.Equal(new[] { "No details." }, SaidAtPeriod(coordinator));
        }

        /// <summary>The place above the first row is the screen's text and no row. The key says nothing there, before the first row is entered and after the way back up.</summary>
        [Fact]
        public void ThePlaceAboveTheFirstRow_StaysSilent()
        {
            NarrationCoordinator coordinator = OnTheScreen(RowsWithNothingBehindThem(), withAnInspector: true);

            Assert.Empty(SaidAtPeriod(coordinator));
            coordinator.MoveNext();
            coordinator.FocusHeader();
            Assert.Empty(SaidAtPeriod(coordinator));
        }

        /// <summary>A screen that has more to tell of none of its rows leaves the key alone.</summary>
        [Fact]
        public void OnAScreenWithoutAnInspector_ARowWithNothingBehindIt_StaysSilent()
        {
            NarrationCoordinator coordinator = OnTheScreen(RowsWithNothingBehindThem(), withAnInspector: false);

            coordinator.MoveNext();
            Assert.Empty(SaidAtPeriod(coordinator));
        }

        [Fact]
        public void TheAlternateAction_RunsAndAnnounces()
        {
            var coordinator = CreateCoordinator(withDelegates: true);
            var shop = new FakeShop();
            coordinator.OnMovieLoaded("Inventory", shop);
            coordinator.MoveNext();

            coordinator.AlternateActivateCurrentItem();

            Assert.True(shop.Items[0].Equipped);
            Assert.Equal("Equipped Hunting Bow.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ScreensWithoutTheDelegates_StaySilent()
        {
            var coordinator = CreateCoordinator(withDelegates: false);
            coordinator.OnMovieLoaded("Inventory", new FakeShop());
            coordinator.MoveNext();
            int announced = _reader.Announced.Count;

            coordinator.InspectCurrentItem();
            coordinator.AlternateActivateCurrentItem();

            Assert.Equal(announced, _reader.Announced.Count);
        }
    }
}
