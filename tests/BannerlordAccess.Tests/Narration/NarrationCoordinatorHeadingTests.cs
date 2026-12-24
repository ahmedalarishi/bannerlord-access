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
        private readonly FakeLogSink _log = new FakeLogSink();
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
            textAt: i => (_noParties && i == 3 ? "Parties, none" : Rows[i].Text) + (_theGameFollows && _focused.Contains(i) ? ", selected" : string.Empty),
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
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(_log));
            coordinator.OnMovieLoaded("Clan", new FakeClanScreen(), () => _isInFront, () => _isUp);
            return coordinator;
        }

        private bool _isInFront = true;
        private bool _isUp = true;
        private bool _noParties;

        /// <summary>The game selects the row that the cursor stands on, and shows it there (round 152).</summary>
        private bool _theGameFollows;

        /// <summary>
        /// Round 162: a screen that was opened for one of its parts begins at that part's heading. The
        /// heading comes behind the screen's name and keys, and the arrows go on from it. The game
        /// may give the screen its keyboard only in the frame after.
        /// </summary>
        [Theory]
        [InlineData("Finances", "Finances, heading, 2 of 5", 1)]
        [InlineData("Parties", "Parties, none, heading, 4 of 5", 3)]
        public void AScreenOpenedForOneOfItsParts_BeginsAtItsHeading(string heading, string said, int focused)
        {
            _isInFront = false;
            _noParties = true;
            NarrationCoordinator coordinator = Open();

            coordinator.BeginAtTheHeading(heading);

            Assert.Equal((said, AnnouncementPriority.High), _reader.Announced.Last());
            Assert.Equal(2, _reader.Announced.Count);
            Assert.Equal(new[] { focused }, _focused);

            _isInFront = true;
            coordinator.MovePrevious();
            Assert.StartsWith(Rows[focused - 1].Text, _reader.Announced.Last().Text);
        }

        /// <summary>The heading is read as it stands once the game has followed the cursor, as after every other key that moves it.</summary>
        [Fact]
        public void TheHeadingAScreenBeginsAt_IsReadAfterTheGameHasFollowed()
        {
            _theGameFollows = true;
            NarrationCoordinator coordinator = Open();

            coordinator.BeginAtTheHeading("Parties");

            Assert.Equal("Parties, selected, heading, 4 of 5", _reader.Announced.Last().Text);
        }

        /// <summary>No part of that name, only a row or a longer heading that begins like it: the screen stays at its top, nothing more is said, and the log has it.</summary>
        [Theory]
        [InlineData("Current Gold: 4021", true)]
        [InlineData("Fin", true)]
        [InlineData("Finances", false)]
        public void AScreenWithoutThatHeading_BeginsAtItsTop(string heading, bool withMarks)
        {
            NarrationCoordinator coordinator = Open(withMarks);

            coordinator.BeginAtTheHeading(heading);

            Assert.Single(_reader.Announced);
            Assert.Empty(_focused);
            Assert.Contains(_log.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains($"no heading '{heading}'"));
            coordinator.MoveNext();
            Assert.StartsWith("Leader: Polmarc", _reader.Announced.Last().Text);
        }

        [Fact]
        public void WithNoScreenUp_NothingBegins()
        {
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(_log));

            coordinator.BeginAtTheHeading("Finances");

            Assert.Empty(_reader.Announced);
        }

        /// <summary>The screen before it may have closed a moment ago: a click that opened nothing does not begin there.</summary>
        [Fact]
        public void OnAScreenThatHasClosed_NothingBegins()
        {
            NarrationCoordinator coordinator = Open();
            _isUp = false;

            coordinator.BeginAtTheHeading("Finances");

            Assert.Single(_reader.Announced);
            Assert.Empty(_focused);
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
                CustomGridSource = (vm, log) => new GridSource(() => 2, () => 2, (x, y) => "empty", (x, y) => null, "Board.", "Controls. Down browses them."),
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
