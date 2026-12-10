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
    /// Round 95 (the user's design): the heading key moves between the headings of a
    /// screen that has them (the clan screen's Finances, Parties, Fiefs). At the last
    /// one it says there are no more. On a screen without headings it does nothing at
    /// all, not even speak: the same key types an "h" into a name field.
    /// </summary>
    public class NarrationCoordinatorHeadingTests
    {
        private sealed class FakeClanScreen
        {
        }

        private sealed class FakeTextScreen
        {
            public string TitleText { get; set; } = "Name your clan";
        }

        private sealed class FakeBoardScreen
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly List<int> _focused = new List<int>();

        private static readonly (string Text, RowMarks Marks)[] Rows =
        {
            ("Leader: Polmarc", RowMarks.None),
            ("Finances", RowMarks.Heading),
            ("Current Gold: 4021", RowMarks.None),
            ("Parties", RowMarks.Heading),
            ("Polmarc's Party", RowMarks.Submenu),
        };

        private ListSource Source(bool withMarks) => new ListSource(
            count: () => Rows.Length,
            textAt: i => Rows[i].Text,
            isDisabledAt: _ => false,
            isHiddenAt: _ => false,
            activateAt: _ => { },
            focusAt: i => _focused.Add(i),
            marksAt: withMarks ? i => Rows[i].Marks : (System.Func<int, RowMarks>?)null);

        private NarrationCoordinator Open(bool withMarks = true)
        {
            _registry.Register(typeof(FakeClanScreen).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (vm, log) => Source(withMarks),
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Clan", new FakeClanScreen());
            return coordinator;
        }

        [Fact]
        public void TheHeadingKeyMovesToTheNextHeading_AndReadsItAsARow()
        {
            NarrationCoordinator coordinator = Open();

            coordinator.FocusNextHeading();
            Assert.Equal(("Finances, heading, 2 of 5", AnnouncementPriority.Interrupt), _reader.Announced.Last());

            coordinator.FocusNextHeading();
            Assert.Equal("Parties, heading, 4 of 5", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ArrowsCarryOnFromTheHeading()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.FocusNextHeading();
            coordinator.FocusNextHeading();

            coordinator.MoveNext();

            Assert.Equal("Polmarc's Party, submenu, 5 of 5", _reader.Announced.Last().Text);
        }

        [Fact]
        public void PastTheLastHeading_ItSaysSo_AndStaysWhereItIs()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.FocusNextHeading();
            coordinator.FocusNextHeading();

            coordinator.FocusNextHeading();
            Assert.Equal("No more headings.", _reader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Polmarc's Party, submenu, 5 of 5", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ThePreviousHeadingKeyGoesBack_AndSaysSoAtTheFirst()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.FocusLast();

            coordinator.FocusPreviousHeading();
            Assert.Equal("Parties, heading, 4 of 5", _reader.Announced.Last().Text);
            coordinator.FocusPreviousHeading();
            Assert.Equal("Finances, heading, 2 of 5", _reader.Announced.Last().Text);
            coordinator.FocusPreviousHeading();
            Assert.Equal("No more headings.", _reader.Announced.Last().Text);
        }

        /// <summary>Landing on a heading is landing on a row: what the row means to the game still runs.</summary>
        [Fact]
        public void LandingOnAHeadingRunsTheRowsFocus()
        {
            NarrationCoordinator coordinator = Open();

            coordinator.FocusNextHeading();

            Assert.Equal(new[] { 1 }, _focused);
        }

        [Fact]
        public void OnAScreenWithoutHeadings_TheKeySaysNothing()
        {
            NarrationCoordinator coordinator = Open(withMarks: false);
            int before = _reader.Announced.Count;

            coordinator.FocusNextHeading();
            coordinator.FocusPreviousHeading();

            Assert.Equal(before, _reader.Announced.Count);
        }

        /// <summary>A screen with no list at all (a name field): the key is the letter h and nothing else.</summary>
        [Fact]
        public void OnAScreenWithoutAList_TheKeySaysNothing()
        {
            _registry.Register(typeof(FakeTextScreen).FullName!, new ScreenDescriptor("Dialog")
            {
                AnnounceProperties = new[] { "TitleText" },
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Dialog", new FakeTextScreen());
            int before = _reader.Announced.Count;

            coordinator.FocusNextHeading();

            Assert.Equal(before, _reader.Announced.Count);
        }

        /// <summary>While a board holds the keys, its control list's headings are not in play.</summary>
        [Fact]
        public void WhileAGridHoldsTheKeys_TheKeySaysNothing()
        {
            _registry.Register(typeof(FakeBoardScreen).FullName!, new ScreenDescriptor("Board game")
            {
                CustomGridSource = (vm, log) => new GridSource(() => 2, () => 2, (x, y) => "empty", (x, y) => null),
                CustomListSource = (vm, log) => Source(withMarks: true),
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("BoardGame", new FakeBoardScreen());
            int before = _reader.Announced.Count;

            coordinator.FocusNextHeading();

            Assert.Equal(before, _reader.Announced.Count);
        }
    }
}
