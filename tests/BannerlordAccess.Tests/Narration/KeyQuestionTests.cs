using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A question that Enter or Escape answers, on a screen of the mod's own (round 158, out of
    /// the Controls tab of round 153). Every other key of the mod rests while it is asked, and an
    /// answer counts once its key is up again, so that key does nothing else.
    /// </summary>
    public class KeyQuestionTests
    {
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly KeyModes _modes = new KeyModes();
        private readonly KeyQuestion _question;

        public KeyQuestionTests()
        {
            _question = new KeyQuestion(_input, _modes);
        }

        private string Ask() => _question.Ask("the offer", "Enter puts it away, Escape keeps it.", () => "Put away.", () => "Kept.");

        /// <summary>A key goes down in one frame and comes up in the next: what the question says as it is up.</summary>
        private string? Press(Key key)
        {
            _input.Press(key);
            Assert.Null(_question.Tick()); // nothing is answered while the key is down
            _input.Press();
            return _question.Tick();
        }

        [Fact]
        public void Asked_ItGivesTheWordsToSay_AndEveryOtherKeyOfTheModRests()
        {
            Assert.False(_question.IsAsked);

            Assert.Equal("Enter puts it away, Escape keeps it.", Ask());

            Assert.True(_question.IsAsked);
            Assert.Equal("the offer", _question.About);
            Assert.False(_modes.IsLive(ScreenActions.Activate.Defaults[0]));
        }

        [Theory]
        [InlineData(Key.Enter, "Put away.")]
        [InlineData(Key.NumpadEnter, "Put away.")]
        [InlineData(Key.Escape, "Kept.")]
        public void EnterSaysYes_AndEscapeNo_OnceTheKeyIsUp_AndTheKeysActAgain(Key key, string answer)
        {
            Ask();

            Assert.Equal(answer, Press(key));

            Assert.False(_question.IsAsked);
            Assert.True(_modes.IsLive(ScreenActions.Activate.Defaults[0]));
            Assert.Null(Press(key)); // nothing is asked any longer
        }

        [Fact]
        public void AnyOtherKeySaysTheQuestionAgain_AndItStaysAsked()
        {
            Ask();

            Assert.Equal("Enter puts it away, Escape keeps it.", Press(Key.Space));
            Assert.True(_question.IsAsked);
            Assert.Equal("Kept.", Press(Key.Escape));
        }

        [Fact]
        public void TheKeyThatAsked_StillDown_IsNoAnswer()
        {
            _input.Hold(Key.Enter);
            Ask();
            Assert.Null(_question.Tick());

            _input.LetGo(Key.Enter);
            _input.Press();
            Assert.Null(_question.Tick());

            Assert.True(_question.IsAsked);
        }

        [Fact]
        public void Stopped_ItAsksNoLonger_AndTheKeysActAgain()
        {
            Ask();

            _question.Stop();

            Assert.False(_question.IsAsked);
            Assert.True(_modes.IsLive(ScreenActions.Activate.Defaults[0]));
            Assert.Null(Press(Key.Enter));
        }

        /// <summary>What Enter does may ask the next question: the keys stay at rest then.</summary>
        [Fact]
        public void AnAnswerMayAskAgain()
        {
            _question.Ask("first", "First?", () => _question.Ask("second", "Second?", () => "Yes.", () => "No."), () => "No.");

            Assert.Equal("Second?", Press(Key.Enter));

            Assert.Equal("second", _question.About);
            Assert.False(_modes.IsLive(ScreenActions.Activate.Defaults[0]));
        }
    }
}
