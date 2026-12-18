using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What a move of the cursor in the game's text field says (round 150), as the owner chose
    /// it: as NVDA says it. The words are held to the game's own rules: the cursor stands before
    /// the letter at its place, and Ctrl plus Right goes to where the next run of letters, digits
    /// and underscores begins (EditableText.FindNextWordPosition, read from the game's code,
    /// v1.5.7).
    /// </summary>
    public class CaretWordsTests
    {
        private static CaretState At(string text, int cursor) => new CaretState(text, cursor);

        private static CaretState Selecting(string text, int cursor, int begin, int end) => new CaretState(text, cursor, begin, end);

        // ---- where the cursor stands ----

        [Theory]
        [InlineData("ab", 0, "a")]
        [InlineData("ab", 1, "b")]
        [InlineData("ab", 2, "blank")]
        [InlineData("", 0, "blank")]
        [InlineData("a b", 1, "space")]
        [InlineData("a\\b", 1, "\\")]
        [InlineData("a?b", 1, "?")]
        public void TheLetterAtTheCursor_ASignAsItself_AndBlankPastTheLast(string text, int place, string said)
        {
            Assert.Equal(said, CaretWords.LetterAt(text, place));
        }

        [Theory]
        [InlineData("hello world", 0, "hello")]
        [InlineData("hello world", 6, "world")]
        [InlineData("hello world", 11, "blank")]
        [InlineData("hello world", 2, "llo")]
        [InlineData("campaign.add_gold_to_hero", 0, "campaign.")]
        [InlineData("campaign.add_gold_to_hero", 9, "add_gold_to_hero")]
        [InlineData(" x", 0, "space")]
        [InlineData("a.", 1, ".")]
        public void TheWordAtTheCursor_GoesToWhereCtrlPlusRightWouldGo(string text, int place, string said)
        {
            Assert.Equal(said, CaretWords.WordAt(text, place));
        }

        // ---- a move ----

        [Fact]
        public void AMoveByALetter_SaysTheLetterItLandsOn()
        {
            Assert.Equal("b", CaretWords.Change(At("ab", 0), At("ab", 1), CaretMove.Letter));
            Assert.Equal("blank", CaretWords.Change(At("ab", 1), At("ab", 2), CaretMove.Letter));
            Assert.Equal("h", CaretWords.Change(At("hello", 5), At("hello", 0), CaretMove.Letter));
        }

        [Fact]
        public void AMoveByAWord_SaysTheWordItLandsOn()
        {
            Assert.Equal("world", CaretWords.Change(At("hello world", 0), At("hello world", 6), CaretMove.Word));
            Assert.Equal("blank", CaretWords.Change(At("hello world", 6), At("hello world", 11), CaretMove.Word));
        }

        [Fact]
        public void NothingThatChanged_SaysNothing()
        {
            Assert.Null(CaretWords.Change(At("ab", 1), At("ab", 1), CaretMove.Letter));
            Assert.Null(CaretWords.Change(Selecting("ab", 2, 0, 2), Selecting("ab", 2, 0, 2), CaretMove.Select));
        }

        // ---- a selection ----

        [Fact]
        public void WhatComesIntoTheSelection_IsSaidSelected()
        {
            Assert.Equal("h selected", CaretWords.Change(At("hello", 0), Selecting("hello", 1, 0, 1), CaretMove.Select));
            Assert.Equal("e selected", CaretWords.Change(Selecting("hello", 1, 0, 1), Selecting("hello", 2, 0, 2), CaretMove.Select));
            Assert.Equal("l selected", CaretWords.Change(Selecting("hello", 3, 3, 4), Selecting("hello", 2, 2, 4), CaretMove.Select));
        }

        [Fact]
        public void WhatGoesOutOfTheSelection_IsSaidUnselected()
        {
            Assert.Equal("e unselected", CaretWords.Change(Selecting("hello", 2, 0, 2), Selecting("hello", 1, 0, 1), CaretMove.Select));
            Assert.Equal("h unselected", CaretWords.Change(Selecting("hello", 1, 0, 1), At("hello", 0), CaretMove.Select));
        }

        [Fact]
        public void TheWholeText_IsSaidSelected()
        {
            Assert.Equal("hello world selected", CaretWords.Change(At("hello world", 3), Selecting("hello world", 11, 0, 11), CaretMove.Select));
        }

        [Fact]
        public void ASelectionThatCrossesWhereItBegan_IsSaidAsItNowStands()
        {
            Assert.Equal("wo selected", CaretWords.Change(Selecting("hello world", 3, 3, 5), Selecting("hello world", 8, 5, 8), CaretMove.Select));
        }

        [Fact]
        public void WhiteSpaceAlone_IsSaidAsSpace()
        {
            Assert.Equal("space selected", CaretWords.Change(At("a b", 1), Selecting("a b", 2, 1, 2), CaretMove.Select));
            Assert.Equal("space selected", CaretWords.Change(At("a  b", 1), Selecting("a  b", 3, 1, 3), CaretMove.Select));
        }

        /// <summary>The game drops a selection on a move without Shift: the move is what is said.</summary>
        [Fact]
        public void AMoveWithoutShift_ThatDropsTheSelection_SaysWhereItLands()
        {
            Assert.Equal("blank", CaretWords.Change(Selecting("hello", 5, 0, 5), At("hello", 5), CaretMove.Letter));
            Assert.Equal("o", CaretWords.Change(Selecting("hello", 5, 0, 5), At("hello", 4), CaretMove.Letter));
        }

        // ---- a key that moved nothing ----

        [Fact]
        public void AKeyThatMovedNothing_SaysWhereTheCursorStands_OrWhatIsSelected()
        {
            Assert.Equal("blank", CaretWords.Unchanged(At("ab", 2), CaretMove.Letter));
            Assert.Equal("a", CaretWords.Unchanged(At("ab", 0), CaretMove.Letter));
            Assert.Equal("hello", CaretWords.Unchanged(At("hello world", 0), CaretMove.Word));
            Assert.Equal("hello selected", CaretWords.Unchanged(Selecting("hello", 5, 0, 5), CaretMove.Select));
            Assert.Equal("h", CaretWords.Unchanged(At("hello", 0), CaretMove.Select));
        }

        // ---- the field's state ----

        [Fact]
        public void APlaceOutsideTheText_StandsAtItsEdge()
        {
            var state = new CaretState("ab", 5, 2, -1);

            Assert.Equal(2, state.Cursor);
            Assert.Equal(0, state.SelectionBegin);
            Assert.Equal(2, state.SelectionEnd);
            Assert.True(state.HasSelection);
        }
    }
}
