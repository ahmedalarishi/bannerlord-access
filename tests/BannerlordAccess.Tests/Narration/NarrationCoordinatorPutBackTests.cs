using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Backspace on a row puts its default back, where the row has one (round 153: the keys of
    /// the Controls tab), and says what came of it. A row without one leaves the key alone and
    /// says nothing. The controls a page puts on top of its list have none, and the page's own
    /// rows keep theirs under them.
    /// </summary>
    public class NarrationCoordinatorPutBackTests
    {
        private sealed class FakeScreen
        {
        }

        private sealed class FakeBar
        {
            public bool IsForwardEnabled { get; set; } = true;

            public void ExecuteForward()
            {
            }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _coordinator;

        public NarrationCoordinatorPutBackTests()
        {
            _coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        /// <summary>Two rows: the first has a default to put back, the second none.</summary>
        private static ScreenDescriptor TwoRows() => new ScreenDescriptor("Screen")
        {
            CustomListSource = (vm, log) => new ListSource(
                count: () => 2,
                textAt: index => index == 0 ? "First" : "Second",
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                putBackAt: index => index == 0 ? "First is back." : null),
        };

        [Fact]
        public void ARowWithADefault_PutsItBack_AndSaysWhatCameOfIt()
        {
            _registry.Register(typeof(FakeScreen).FullName!, TwoRows());
            _coordinator.OnMovieLoaded("Movie", new FakeScreen());
            _coordinator.MoveNext();

            _coordinator.PutBackCurrentItem();

            Assert.Equal("First is back.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ARowWithout_SaysNothing()
        {
            _registry.Register(typeof(FakeScreen).FullName!, TwoRows());
            _coordinator.OnMovieLoaded("Movie", new FakeScreen());
            _coordinator.MoveNext();
            _coordinator.MoveNext();
            int spoken = _reader.Announced.Count;

            _coordinator.PutBackCurrentItem();

            Assert.Equal(spoken, _reader.Announced.Count);
        }

        [Fact]
        public void UnderAPagesControls_TheControlHasNone_AndThePagesRowsKeepTheirs()
        {
            _registry.Register(typeof(FakeBar).FullName!, new ScreenDescriptor("Bar") { CompanionName = "Bar" });
            ScreenDescriptor page = TwoRows();
            page.CompanionListEntries = new[] { ("Forward", "Bar", "ExecuteForward", (string?)"IsForwardEnabled") };
            _registry.Register(typeof(FakeScreen).FullName!, page);
            _coordinator.OnMovieLoaded("BarMovie", new FakeBar());
            _coordinator.OnMovieLoaded("Movie", new FakeScreen());
            _coordinator.MoveNext();
            Assert.StartsWith("Forward", _reader.Announced.Last().Text);
            int spoken = _reader.Announced.Count;

            _coordinator.PutBackCurrentItem();
            Assert.Equal(spoken, _reader.Announced.Count);
            _coordinator.MoveNext();
            _coordinator.PutBackCurrentItem();

            Assert.Equal("First is back.", _reader.Announced.Last().Text);
        }
    }
}
