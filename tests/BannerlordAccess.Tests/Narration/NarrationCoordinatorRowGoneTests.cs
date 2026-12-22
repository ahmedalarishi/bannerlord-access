using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The row under the cursor goes while its list is up (round 158): a notice of the campaign
    /// map that is put away, or that ends by itself. On a screen that declares it the cursor
    /// goes on to the row that took its place, and the player hears it.
    /// </summary>
    public class NarrationCoordinatorRowGoneTests
    {
        private sealed class AList
        {
            public List<string> Rows { get; } = new List<string> { "One", "Two", "Three" };
        }

        private sealed class AScreenOver
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _coordinator;
        private readonly AList _list = new AList();

        public NarrationCoordinatorRowGoneTests()
        {
            _coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            _registry.Register(typeof(AScreenOver).FullName!, new ScreenDescriptor("Over it"));
        }

        /// <summary>The list comes up, and the cursor stands on the row of that number.</summary>
        private void Load(int row, bool goesOn = true)
        {
            _registry.Register(typeof(AList).FullName!, new ScreenDescriptor("List")
            {
                GoesOnWhenItsRowGoes = goesOn,
                AnnounceBody = (list, _) => $"{((AList)list).Rows.Count} rows.",
                AttachHint = "Escape closes.",
                CustomListSource = (list, _) => PanelRow.ToSource(
                    () => ((AList)list).Rows.Select(name => new PanelRow(() => name, identity: name)).ToList()),
            });
            _coordinator.OnMovieLoaded("List", _list);
            for (int step = 0; step < row; step++)
            {
                _coordinator.MoveNext();
            }

            _coordinator.Tick();
            _reader.Announced.Clear();
        }

        /// <summary>Some frames of upkeep: what was said in them.</summary>
        private List<string> SaidInTheNextFrames()
        {
            for (int frame = 0; frame < 3; frame++)
            {
                _coordinator.Tick();
            }

            return _reader.Announced.Select(line => line.Text).ToList();
        }

        [Theory]
        [InlineData(1, "One", "Two, 1 of 2")]
        [InlineData(2, "Two", "Three, 2 of 2")]
        [InlineData(3, "Three", "Two, 2 of 2")] // nothing follows the last one: the new last row
        public void TheRowThatTookItsPlace_IsSaidOnce_InItsTurn(int row, string goes, string said)
        {
            Load(row);

            _list.Rows.Remove(goes);

            Assert.Equal(new[] { said }, SaidInTheNextFrames());
            Assert.Equal(AnnouncementPriority.High, _reader.Announced.Single().Priority);
        }

        /// <summary>The cursor is there, so the keys act on that row at once.</summary>
        [Fact]
        public void TheCursorStandsOnIt()
        {
            Load(1);
            _list.Rows.Remove("One");
            _coordinator.Tick();

            _coordinator.MoveNext();

            Assert.Equal("Three, 2 of 2", _reader.Announced.Last().Text);
        }

        [Fact]
        public void WithNoRowLeft_TheScreensOwnTextIsSaidOnce()
        {
            Load(2);

            _list.Rows.Clear();

            Assert.Equal(new[] { "List. 0 rows. Escape closes." }, SaidInTheNextFrames());
        }

        [Fact]
        public void ARowThatIsOnlySomewhereElse_IsNotGone()
        {
            Load(1);

            _list.Rows.Insert(0, "New");

            Assert.Empty(SaidInTheNextFrames());
        }

        /// <summary>Above the first row the player is on no row: the list may change as it likes.</summary>
        [Fact]
        public void AboveTheRows_NothingIsGone()
        {
            Load(0);

            _list.Rows.Remove("One");

            Assert.Empty(SaidInTheNextFrames());
        }

        [Fact]
        public void UnderAnotherScreen_ItWaitsUntilTheListIsInFront()
        {
            Load(1);
            var over = new AScreenOver();
            _coordinator.OnMovieLoaded("Over", over);
            _reader.Announced.Clear();
            _list.Rows.Remove("One");
            Assert.Empty(SaidInTheNextFrames());

            _coordinator.OnMovieReleased(over);

            Assert.Equal(new[] { "List", "Two, 1 of 2" }, SaidInTheNextFrames());
        }

        /// <summary>
        /// Every other list leaves the cursor in the gap, as the smithy's must: Space is not to
        /// melt down the weapon that took the place of the last one.
        /// </summary>
        [Fact]
        public void AScreenThatDoesNotDeclareIt_SaysNothing()
        {
            Load(1, goesOn: false);

            _list.Rows.Remove("One");

            Assert.Empty(SaidInTheNextFrames());
        }
    }
}
