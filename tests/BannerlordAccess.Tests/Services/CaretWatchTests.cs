using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The watch over the cursor of the game's text field (round 150), frame by frame. The game
    /// moves the cursor itself, in the frame the key went down, before the mod's turn or after
    /// it; while a key is held it moves on by itself (EditableTextWidget.HandleInput, read from
    /// the game's code, v1.5.7). Here the test moves the field as the game would.
    /// </summary>
    public class CaretWatchTests
    {
        private readonly FakeTextCaret _field = new FakeTextCaret();
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly CaretWatch _watch;

        public CaretWatchTests()
        {
            _watch = new CaretWatch(_field, _reader);
        }

        private string[] Said => _reader.Announced.Select(line => line.Text).ToArray();

        /// <summary>A field with "hello" in it and the cursor at the start, seen for a frame.</summary>
        private void AFieldWithHello(int cursor = 0)
        {
            _field.Field = new CaretState("hello", cursor);
            _watch.Tick();
        }

        [Fact]
        public void AMoveTheGameMakesAfterTheModsTurn_IsSaidOnce_InTheNextFrame()
        {
            AFieldWithHello();

            _watch.Pressed(CaretMove.Letter);
            _watch.Tick();
            Assert.Empty(Said);

            _field.Field = new CaretState("hello", 1);
            _watch.Tick();
            _watch.Tick();
            _watch.Tick();

            Assert.Equal(new[] { "e" }, Said);
            Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Single().Priority);
        }

        [Fact]
        public void AMoveTheGameMadeBeforeTheModsTurn_IsSaidOnce_InThatFrame()
        {
            AFieldWithHello();

            _field.Field = new CaretState("hello", 1);
            _watch.Pressed(CaretMove.Letter);
            _watch.Tick();
            Assert.Equal(new[] { "e" }, Said);

            _watch.Tick();
            _watch.Tick();
            Assert.Equal(new[] { "e" }, Said);
        }

        /// <summary>As NVDA says the same again at the edge of a field: no key of the field goes unanswered.</summary>
        [Fact]
        public void AKeyThatMovesNothing_SaysWhereTheCursorStands_OnceTheGameHadItsFrames()
        {
            AFieldWithHello(cursor: 5);

            _watch.Pressed(CaretMove.Letter);
            for (int frame = 1; frame < CaretWatch.FramesForTheGame; frame++)
            {
                _watch.Tick();
                Assert.Empty(Said);
            }

            _watch.Tick();
            _watch.Tick();
            _watch.Tick();

            Assert.Equal(new[] { "blank" }, Said);
        }

        [Fact]
        public void WhileAKeyIsHeld_EveryMoveOfTheGamesIsSaid_OfTheKindThatWasPressed()
        {
            _field.Field = new CaretState("one two three", 0);
            _watch.Tick();

            _watch.Pressed(CaretMove.Word);
            _field.Field = new CaretState("one two three", 4);
            _watch.Tick();
            _watch.Tick();
            _field.Field = new CaretState("one two three", 8);
            _watch.Tick();

            Assert.Equal(new[] { "two", "three" }, Said);
        }

        /// <summary>What is typed or deleted is the echo's to say.</summary>
        [Fact]
        public void AChangeOfTheText_IsNotSaid_AndAKeyWaitingForTheGameIsForgotten()
        {
            AFieldWithHello(cursor: 5);

            _watch.Pressed(CaretMove.Letter);
            _field.Field = new CaretState("hello!", 6);
            _watch.Tick();
            _watch.Tick();
            _watch.Tick();

            Assert.Empty(Said);
        }

        [Fact]
        public void AfterTheTextChanged_AMoveWithoutAKeyIsSaidByTheLetter()
        {
            _field.Field = new CaretState("one two", 0);
            _watch.Tick();
            _watch.Pressed(CaretMove.Word);
            _field.Field = new CaretState("one two!", 0);
            _watch.Tick();

            _field.Field = new CaretState("one two!", 4);
            _watch.Tick();

            Assert.Equal(new[] { "t" }, Said);
        }

        [Fact]
        public void AFieldThatComesUp_IsNotSaid_ItsScreenSaysIt()
        {
            _watch.Tick();
            _field.Field = new CaretState("hello", 5);
            _watch.Tick();
            _watch.Tick();

            Assert.Empty(Said);
        }

        [Fact]
        public void WithNoFieldThatHasTheKeyboard_NothingIsSaid_AndNoneIsInFront()
        {
            Assert.False(_watch.IsInATextBox);

            _watch.Pressed(CaretMove.Letter);
            _watch.Tick();
            _watch.Tick();
            _watch.Tick();

            Assert.Empty(Said);
            _field.Field = new CaretState(string.Empty, 0);
            Assert.True(_watch.IsInATextBox);
        }

        [Fact]
        public void ASelectionTheGameMakes_IsSaid()
        {
            AFieldWithHello();

            _watch.Pressed(CaretMove.Select);
            _field.Field = new CaretState("hello", 5, 0, 5);
            _watch.Tick();

            Assert.Equal(new[] { "hello selected" }, Said);
        }
    }
}
