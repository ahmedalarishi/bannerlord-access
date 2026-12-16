using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The hearing quiz's keys through the input seam (round 106): Ctrl plus Shift plus
    /// F11 opens and closes it since round 120, the owner's choice; while it is open the
    /// numpad's digits go to it, and Escape closes it. The arrows, Space and Enter are
    /// the screen keys' business, not this table's.
    /// </summary>
    public class HearingQuizHotkeysTests
    {
        /// <summary>The quiz's sounds, made once for all the quizzes here: making one takes longer than everything else a test does.</summary>
        private static readonly CueBank Sounds = new CueBank();

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeClock _clock = new FakeClock();
        private readonly HearingQuiz _quiz;
        private readonly HearingQuizHotkeys _keys;

        public HearingQuizHotkeysTests()
        {
            _quiz = new HearingQuiz(
                _device, _speech, new LogService(new FakeLogSink()), _clock, () => true,
                whenEnded => whenEnded(true), shown => { }, hidden => { }, seed: 1, cues: new CuePlayer(_device, Sounds));
            _keys = KeyTables.HearingQuiz(_input, _quiz);
        }

        private void Tap(params Key[] keys)
        {
            _input.Press(keys);
            _keys.Tick();
            _input.Press();
            _keys.Tick();
        }

        private void Open()
        {
            _input.Hold(Key.LeftControl, Key.LeftShift);
            Tap(Key.F11);
            _input.ReleaseAll();
        }

        [Theory]
        [InlineData(Key.LeftControl, Key.LeftShift)]
        [InlineData(Key.RightControl, Key.RightShift)]
        public void ControlShiftF11_OpensTheQuiz_AndClosesItAgain(Key control, Key shift)
        {
            _input.Hold(control, shift);
            Tap(Key.F11);
            Assert.True(_quiz.IsOpen);

            Tap(Key.F11);
            Assert.False(_quiz.IsOpen);
        }

        [Fact]
        public void F11_AloneIsNotTheQuizsKey()
        {
            Tap(Key.F11);

            Assert.False(_quiz.IsOpen);
        }

        [Fact]
        public void ShiftPlusF11_NoLongerOpensTheQuiz()
        {
            // Round 120: the owner moved the quiz from Shift plus F11, its key since round 111.
            _input.Hold(Key.LeftShift);
            Tap(Key.F11);

            Assert.False(_quiz.IsOpen);
            Assert.Empty(_speech.Announced);
        }

        [Fact]
        public void ControlPlusF11_IsTheOptionsScreensKey_AndNotTheQuizs()
        {
            _input.Hold(Key.LeftControl);
            Tap(Key.F11);

            Assert.False(_quiz.IsOpen);
        }

        [Fact]
        public void WhileOpen_TheNumpadGoesToTheQuiz()
        {
            Open();

            Tap(Key.Numpad6); // right
            Assert.Single(_device.Played);
            Assert.Equal(1f, _device.Played[0].Right, 3);

            Tap(Key.Numpad0);
            Assert.StartsWith("Zero is for a sound you cannot place.", _speech.Announced.Last().Text);
        }

        [Fact]
        public void WhileClosed_TheNumpadIsNobodysBusinessHere()
        {
            Tap(Key.Numpad6);
            Tap(Key.Numpad0);

            Assert.Empty(_device.Played);
            Assert.Empty(_speech.Announced);
        }

        [Fact]
        public void EscapeClosesAnOpenQuiz()
        {
            Open();

            Tap(Key.Escape);

            Assert.False(_quiz.IsOpen);
            Assert.Equal("Hearing quiz closed.", _speech.Announced.Last().Text);
        }
    }
}
