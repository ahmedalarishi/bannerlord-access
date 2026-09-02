using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 66: a source's own per-row AlternateAt wins over the descriptor's
    /// ItemAlternateAction (rows built in a source closure can consult the host —
    /// the trade screen's equipment-set mode); a null row result falls through.
    /// </summary>
    public class NarrationCoordinatorRowAlternateTests
    {
        private sealed class FakeScreen
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator Load(bool rowHandles)
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Screen")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Row",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => { },
                    itemAt: _ => vm,
                    alternateAt: _ => rowHandles ? "Handled by the row." : null),
                ItemAlternateAction = (item, log) => "Handled by the descriptor.",
            });
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Movie", new FakeScreen());
            coordinator.MoveNext();
            return coordinator;
        }

        [Fact]
        public void TheRowHandlerWins()
        {
            Load(rowHandles: true).AlternateActivateCurrentItem();

            Assert.Equal("Handled by the row.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ANullRowResultFallsThroughToTheDescriptor()
        {
            Load(rowHandles: false).AlternateActivateCurrentItem();

            Assert.Equal("Handled by the descriptor.", _reader.Announced.Last().Text);
        }
    }
}
