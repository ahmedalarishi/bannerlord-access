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
