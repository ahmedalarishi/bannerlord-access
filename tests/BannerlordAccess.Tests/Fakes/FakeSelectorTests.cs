using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The one stand-in for the game's selector does what the game's own does (SelectorVM, read
    /// from the game's code, v1.5.7). The tests of many screens press its arrows, and a walk that
    /// is wrong here would be wrong in all of them.
    /// </summary>
    public class FakeSelectorTests
    {
        private readonly FakeSelector _selector = new FakeSelector(1, "Low", "Medium", "High");

        /// <summary>What the selector stood on at each time it told the screen of a new choice.</summary>
        private readonly List<string?> _told = new List<string?>();

        public FakeSelectorTests()
        {
            _selector.SetOnChangeAction(selector => _told.Add(selector.SelectedItem?.StringItem));
        }

        private string[] Marked() => _selector.ItemList.Where(item => item.IsSelected).Select(item => item.StringItem).ToArray();

        private void Press(string arrow)
        {
            if (arrow == "next")
            {
                _selector.ExecuteSelectNextItem();
            }
            else
            {
                _selector.ExecuteSelectPreviousItem();
            }
        }

        /// <summary>ExecuteSelectNextItem, v1.5.7: after the last choice comes the first.</summary>
        [Fact]
        public void Next_GoesOnToTheLastChoice_AndFromThereToTheFirst()
        {
            _selector.ExecuteSelectNextItem();
            Assert.Equal(2, _selector.SelectedIndex);

            _selector.ExecuteSelectNextItem();
            Assert.Equal(0, _selector.SelectedIndex);
            Assert.Equal(new[] { "High", "Low" }, _told);
        }

        /// <summary>ExecuteSelectPreviousItem, v1.5.7: before the first choice comes the last.</summary>
        [Fact]
        public void Previous_GoesBackToTheFirstChoice_AndFromThereToTheLast()
        {
            _selector.ExecuteSelectPreviousItem();
            Assert.Equal(0, _selector.SelectedIndex);

            _selector.ExecuteSelectPreviousItem();
            Assert.Equal(2, _selector.SelectedIndex);
            Assert.Equal(new[] { "Low", "High" }, _told);
        }

        /// <summary>Both arrows, v1.5.7: where nothing is chosen, at minus one, next is the first choice, and previous the last.</summary>
        [Fact]
        public void BothArrows_WhereNothingIsChosen_TakeTheFirstAndTheLast()
        {
            _selector.SelectedIndex = -1;
            _selector.ExecuteSelectNextItem();
            Assert.Equal(0, _selector.SelectedIndex);

            _selector.SelectedIndex = -1;
            _selector.ExecuteSelectPreviousItem();
            Assert.Equal(2, _selector.SelectedIndex);
        }

        /// <summary>
        /// Both arrows, v1.5.7, from an index outside the list: the way that each goes. A choice is
        /// closed once it was taken, so the next press from there takes the one after it on that way.
        /// Every choice comes up, the last one too where it alone is open. From right past the end,
        /// next begins at the second choice.
        /// </summary>
        [Theory]
        [InlineData("next", -1, "Low, Medium, High")]
        [InlineData("previous", -1, "High, Medium, Low")]
        [InlineData("next", 3, "Medium, High, Low")]
        [InlineData("previous", 3, "High, Medium, Low")]
        public void AnArrow_FromOutsideTheList_LooksAtEveryChoice(string arrow, int outside, string way)
        {
            var taken = new List<string>();
            for (int press = 0; press < _selector.ItemList.Count; press++)
            {
                _selector.SelectedIndex = outside;
                Press(arrow);

                FakeSelectorItem choice = _selector.ItemList[_selector.SelectedIndex];
                choice.CanBeSelected = false;
                taken.Add(choice.StringItem);
            }

            Assert.Equal(way, string.Join(", ", taken));
        }

        /// <summary>Both arrows, v1.5.7: from further out, the first step can miss the list, which throws, whatever is open.</summary>
        [Theory]
        [InlineData("next", -2)]
        [InlineData("previous", 4)]
        public void AnArrow_WhoseFirstStepMissesTheList_Throws(string arrow, int outside)
        {
            _selector.SelectedIndex = outside;

            Assert.Throws<ArgumentOutOfRangeException>(() => Press(arrow));
        }

        /// <summary>Both arrows, v1.5.7: a choice whose CanBeSelected is false is stepped over, in the middle and at either end.</summary>
        [Theory]
        [InlineData(1, 0, 2)]
        [InlineData(0, 2, 1)]
        [InlineData(2, 1, 0)]
        public void BothArrows_StepOverAClosedChoice(int closed, int from, int to)
        {
            _selector.ItemList[closed].CanBeSelected = false;
            _selector.SelectedIndex = from;

            _selector.ExecuteSelectNextItem();
            Assert.Equal(to, _selector.SelectedIndex);

            _selector.ExecuteSelectPreviousItem();
            Assert.Equal(from, _selector.SelectedIndex);
        }

        /// <summary>Both arrows, v1.5.7: with every other choice closed they come round to the chosen one, and the screen is told nothing.</summary>
        [Fact]
        public void BothArrows_WhereNoOtherChoiceIsOpen_ChangeNothing()
        {
            _selector.ItemList[0].CanBeSelected = false;
            _selector.ItemList[2].CanBeSelected = false;

            _selector.ExecuteSelectNextItem();
            _selector.ExecuteSelectPreviousItem();

            Assert.Equal(1, _selector.SelectedIndex);
            Assert.Empty(_told);
        }

        /// <summary>Both arrows, v1.5.7: the walk ends where it is back at the chosen choice, also where that one is closed like all the others.</summary>
        [Fact]
        public void BothArrows_WhereEveryChoiceIsClosed_EndAtTheChosenOne()
        {
            _selector.ItemList.ForEach(item => item.CanBeSelected = false);

            _selector.ExecuteSelectNextItem();
            _selector.ExecuteSelectPreviousItem();

            Assert.Equal(1, _selector.SelectedIndex);
            Assert.Empty(_told);
        }

        /// <summary>
        /// Both arrows, v1.5.7: from outside the list there is no chosen choice to come back to. With
        /// none open the game's walk goes round for ever, and the game hangs. The stand-in says so.
        /// </summary>
        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        public void BothArrows_WhereTheGamesWalkNeverEnds_SayThatTheGameWouldHang(int outside)
        {
            _selector.SelectedIndex = outside;
            _selector.ItemList.ForEach(item => item.CanBeSelected = false);
            _told.Clear();

            foreach (string arrow in new[] { "next", "previous" })
            {
                InvalidOperationException hang = Assert.Throws<InvalidOperationException>(() => Press(arrow));
                Assert.StartsWith("The game would hang here", hang.Message, StringComparison.Ordinal);
            }

            Assert.Equal(outside, _selector.SelectedIndex);
            Assert.Empty(_told);
        }

        /// <summary>SelectorVM, v1.5.7: a new selector has nothing chosen, at minus one, and over an empty list its arrows do nothing.</summary>
        [Fact]
        public void ANewSelector_HasNothingChosen_AndItsArrowsLeaveAnEmptyListAlone()
        {
            var empty = new FakeSelector();
            Assert.Equal(-1, empty.SelectedIndex);

            empty.ExecuteSelectNextItem();
            empty.ExecuteSelectPreviousItem();

            Assert.Equal(-1, empty.SelectedIndex);
        }

        /// <summary>
        /// The setter of SelectedIndex, v1.5.7. It takes the mark off the choice that it had itself
        /// and off no other: one that the screen marked past the selector stays marked beside the
        /// new one. The smithy's screen does so.
        /// </summary>
        [Fact]
        public void ANewChoice_MovesTheMark_AndLeavesOneThatTheScreenSet()
        {
            _selector.SelectedIndex = 1;
            Assert.Empty(_told);

            _selector.SelectedIndex = 2;
            Assert.Equal(new[] { "High" }, Marked());

            _selector.ItemList[0].IsSelected = true;
            _selector.SelectedIndex = 1;
            Assert.Equal(new[] { "Low", "Medium" }, Marked());
            Assert.Equal(new[] { "High", "Medium" }, _told);
        }

        /// <summary>
        /// The setter of SelectedIndex, v1.5.7: outside the list there is no choice. The one that the
        /// selector had loses its mark, none gets a new one, and the screen is told.
        /// </summary>
        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        public void AnIndexOutsideTheList_LeavesNoChoice_AndNoMark(int outside)
        {
            _selector.SelectedIndex = outside;

            Assert.Equal(outside, _selector.SelectedIndex);
            Assert.Null(_selector.SelectedItem);
            Assert.Empty(Marked());
            Assert.Equal(new string?[] { null }, _told);
        }
    }
}
