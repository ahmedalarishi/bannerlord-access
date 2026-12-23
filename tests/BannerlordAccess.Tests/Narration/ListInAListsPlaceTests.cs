using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A list that opens in the place of the one it was opened from (round 118, on its own since
    /// round 163). The popup of a party and the choice for a siege's engine are both one: their
    /// screens' tests have the keys and the words, and this one what the class promises by itself.
    /// </summary>
    public class ListInAListsPlaceTests
    {
        private readonly List<string> _own = new List<string> { "first", "second", "third" };
        private readonly ListInAListsPlace _list;
        private readonly ListSource _source;
        private int _closedInTheGame;
        private int _closesTheScreen;
        private string? _happened;

        public ListInAListsPlaceTests()
        {
            _list = new ListInAListsPlace(() => _closedInTheGame++);
            _source = _list.ToSource(
                () => _own.Select(name => new PanelRow(() => name, identity: name)).ToList(),
                opener => new List<PanelRow>
                {
                    PanelRow.Heading(() => "for " + opener, identity: "heading"),
                    new PanelRow(() => "choice", identity: "choice"),
                },
                _ => 1,
                row => row.Identity,
                headerAdjust: direction =>
                {
                    _closesTheScreen += direction < 0 ? 1 : 0;
                    return null;
                },
                whatHappened: () => _happened);
        }

        /// <summary>Where the cursor stands once the list was built again, as the coordinator asks it after a press.</summary>
        private int CursorAfter(int row) => _source.FocusIndexAfterRebuild!(row);

        private IEnumerable<string> Rows() => Enumerable.Range(0, _source.Count()).Select(_source.TextAt);

        [Fact]
        public void ItTakesTheListsPlace_AndGivesItBack()
        {
            Assert.Null(_list.Opener);

            _list.Open("second");
            Assert.Equal("second", _list.Opener);
            Assert.Equal(new[] { "for second", "choice" }, Rows());
            Assert.Equal(1, CursorAfter(1));

            Assert.Equal(string.Empty, _list.Close());
            Assert.Null(_list.Opener);
            Assert.Equal(1, _closedInTheGame);
            Assert.Equal(new[] { "first", "second", "third" }, Rows());
            Assert.Equal(1, CursorAfter(1));
        }

        /// <summary>
        /// A screen whose rows have identities cannot say where the row stood once the other list is
        /// there: its cursor finds the row no more. So the class looks for itself.
        /// </summary>
        [Fact]
        public void WhereTheOpenersRowHasGone_TheCursorComesToTheOneInItsPlace()
        {
            _list.Open("second");
            Assert.Equal(1, CursorAfter(-1));

            _own.Remove("second");
            _list.Close();
            Assert.Equal(1, CursorAfter(1));
            Assert.Equal("third", _source.TextAt(1));

            _list.Open("third");
            CursorAfter(-1);
            _own.Remove("third");
            _list.Close();
            Assert.Equal(0, CursorAfter(1));
        }

        /// <summary>
        /// A row of the other list is another row, also where it has the same place. So the list says
        /// at both turns that it is another, until the cursor has found its row there.
        /// </summary>
        [Fact]
        public void AtBothTurns_TheListSaysThatItIsAnother()
        {
            Assert.False(_source.HasTurnedIntoAnother!());

            foreach (Action turn in new Action[] { () => _list.Open("second"), () => _list.Close() })
            {
                turn();
                Assert.True(_source.HasTurnedIntoAnother!());
                Assert.Equal(1, CursorAfter(1));
                Assert.False(_source.HasTurnedIntoAnother!());
            }
        }

        /// <summary>At the header Left is the screen's own while its list is there, and closes this one while it is open.</summary>
        [Fact]
        public void LeftAtTheHeader_IsTheScreensOwn_UntilTheListIsOpen()
        {
            Assert.Null(_source.AdjustAt!(-1, -1));
            Assert.Equal(1, _closesTheScreen);

            _list.Open("first");
            Assert.Null(_source.AdjustAt!(-1, 1));
            Assert.NotNull(_list.Opener);
            Assert.Equal(string.Empty, _source.AdjustAt!(-1, -1));
            Assert.Null(_list.Opener);
            Assert.Equal(1, _closesTheScreen);
        }

        [Fact]
        public void WhatHappenedInTheMeantime_IsAskedOfTheScreen()
        {
            Assert.Null(_source.WhatHappened!());

            _happened = "Kept.";

            Assert.Equal("Kept.", _source.WhatHappened!());
        }
    }
}
