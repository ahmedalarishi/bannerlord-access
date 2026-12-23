using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A source that shows one list after another in the same place (round 163): the game turns one
    /// menu into the next, and a choice opens where the list was that it belongs to. The cursor's row
    /// is one of the list that it was set down in. Once another is there, the cursor is on no row: a
    /// garrison that sallied out put "Surrender." where "Siege engines" had stood, and Space, meant for
    /// the engines, surrendered.
    /// </summary>
    public class ListNavigatorOtherListTests
    {
        private static readonly Dictionary<string, string[]> Menus = new Dictionary<string, string[]>
        {
            ["siege"] = new[] { "Lead an assault", "Send troops", "Leave", "Siege engines" },
            ["encounter"] = new[] { "Attack!", "Send troops.", "Try to get away.", "Surrender." },
        };

        private readonly List<string> _pressed = new List<string>();
        private readonly ListNavigator _navigator;
        private string _menu = "siege";

        public ListNavigatorOtherListTests()
        {
            string[] Rows() => Menus[_menu];
            _navigator = new ListNavigator(new ListSource(
                count: () => Rows().Length,
                textAt: row => Rows()[row],
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: row => _pressed.Add(Rows()[row]),
                marksAt: row => row == 0 ? RowMarks.Heading : row == 3 ? RowMarks.Scale | RowMarks.SectionStart : RowMarks.None,
                whichList: () => _menu));
            Assert.Equal("Siege engines, 4 of 4", _navigator.MoveToLast());
        }

        [Fact]
        public void OnceAnotherListIsThere_NothingOfItIsPressed()
        {
            _menu = "encounter";

            ActivationResult answer = _navigator.Activate();

            Assert.True(answer.NothingToActivate);
            Assert.Equal("Nothing focused", answer.Announcement);
            Assert.Empty(_pressed);
        }

        /// <summary>Above the first row, as in a list that has just opened. It is not the gap of a row that has gone: a screen that goes on from there would choose a row by itself.</summary>
        [Fact]
        public void OnceAnotherListIsThere_TheCursorStandsAboveIt()
        {
            _menu = "encounter";

            Assert.Equal((-1, -1), (_navigator.CurrentIndex, _navigator.VisiblePosition));
            Assert.True(_navigator.IsAtTop);
            Assert.False(_navigator.RowIsGone);
            Assert.False(_navigator.HasRowBeside(-1));
            Assert.False(_navigator.IsOnAScale);
            Assert.Equal("Nothing focused", _navigator.ReadCurrent());
        }

        [Theory]
        [InlineData(+1)]
        [InlineData(-1)]
        public void AnArrow_BeginsAtItsFirstRow(int direction)
        {
            _menu = "encounter";

            Assert.Equal("Attack!, heading, 1 of 4", direction > 0 ? _navigator.MoveNext() : _navigator.MovePrevious());
        }

        [Fact]
        public void TheHeadingKey_BeginsAtItsTop()
        {
            _menu = "encounter";
            Assert.Equal("Attack!, heading, 1 of 4", _navigator.MoveToHeading(+1));

            _menu = "siege";
            Assert.Null(_navigator.MoveToHeading(-1));
        }

        /// <summary>A menu that was away for a moment, with no key in between, has its cursor back.</summary>
        [Fact]
        public void WhereTheFirstListIsBack_TheCursorIsOnItsRowAgain()
        {
            _menu = "encounter";
            Assert.Equal(-1, _navigator.CurrentIndex);
            _menu = "siege";

            Assert.Equal("Siege engines, 4 of 4", _navigator.ReadCurrent());
        }

        [Fact]
        public void ARowChosenInTheOtherList_BelongsToThatOne()
        {
            _menu = "encounter";
            _navigator.MoveToLast();
            Assert.False(_navigator.Activate().NothingToActivate);
            _menu = "siege";

            Assert.True(_navigator.Activate().NothingToActivate);
            Assert.Equal(new[] { "Surrender." }, _pressed);
        }

        /// <summary>For a key that acts as it comes up: the row it went down on.</summary>
        [Fact]
        public void ARememberedRow_IsGoneWithItsList()
        {
            Func<int> row = _navigator.Remember();
            Func<int> second = _navigator.Remember(1);
            _menu = "encounter";
            Assert.Equal((-1, -1), (row(), second()));

            _menu = "siege";
            Assert.Equal((3, 1), (row(), second()));
        }

        /// <summary>
        /// The same inside one list: a row with a name of its own, in a list where nobody has one any
        /// more, has gone. The mod's own row behind a menu's options is such a one: with it went every
        /// name in the list, and the option in its place was taken for it.
        /// </summary>
        [Fact]
        public void WhereNobodyHasANameAnyMore_TheNamedRowHasGone()
        {
            var rows = new List<string> { "Leave", "Siege engines" };
            var navigator = new ListNavigator(new ListSource(
                count: () => rows.Count,
                textAt: row => rows[row],
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: row => _pressed.Add(rows[row]),
                identities: () => rows.Contains("Siege engines") ? rows.Select(row => row == "Siege engines" ? row : (object?)null).ToList() : null));
            navigator.MoveToLast();
            Func<int> remembered = navigator.Remember();

            rows[1] = "Surrender.";

            Assert.True(navigator.Activate().NothingToActivate);
            Assert.True(navigator.RowIsGone);
            Assert.Equal(-1, remembered());
            Assert.Empty(_pressed);

            navigator.MovePrevious();
            navigator.Activate();
            Assert.Equal(new[] { "Leave" }, _pressed);
        }
    }
}
