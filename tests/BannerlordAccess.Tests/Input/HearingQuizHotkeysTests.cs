using System;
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

        /// <summary>The key that opens the quiz is the only one of that frame: an Escape would close it again, and a digit would play.</summary>
        [Theory]
        [InlineData(Key.Escape)]
        [InlineData(Key.Numpad6)]
        public void InTheFrameTheQuizOpens_NoOtherKeyOfItsActs(Key other)
        {
            _input.Hold(Key.LeftControl, Key.LeftShift);
            Tap(Key.F11, other);

            Assert.True(_quiz.IsOpen);
            Assert.Empty(_device.Played);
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

        /// <summary>
        /// The quiz itself lets a key do nothing while it is closed. The table does not even ask
        /// for the keys of an open one then: they would be eleven more questions to the game in
        /// every frame.
        /// </summary>
        [Fact]
        public void WhileClosed_NoKeyButTheQuizsOwnIsAskedFor()
        {
            _keys.Tick();
            Assert.Equal(new[] { Key.F11 }, _input.AskedFor);

            Open();
            Assert.Contains(Key.Numpad8, _input.AskedFor);
        }

        [Fact]
        public void EscapeClosesAnOpenQuiz()
        {
            Open();

            Tap(Key.Escape);

            Assert.False(_quiz.IsOpen);
            Assert.Equal("Hearing quiz closed.", _speech.Announced.Last().Text);
        }

        [Fact]
        public void EveryKeyWhileClosed_OnlyF11WithCtrlAndShiftOpensTheQuiz()
        {
            KeySweep.AssertEveryKey(
                new[] { "F11: nothing; Ctrl+Shift: opens the quiz" },
                (key, held) =>
                {
                    var quiz = new HearingQuizHotkeysTests();
                    quiz._input.Hold(held);
                    quiz.Tap(key);
                    return quiz._quiz.IsOpen ? "opens the quiz" : string.Empty;
                });
        }

        [Fact]
        public void EveryKeyWhileOpen_AloneAndWithModifiers()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "Escape: Hearing quiz closed.",
                    "Numpad7: Ahead and to the left.",
                    "Numpad8: Ahead.",
                    "Numpad9: Ahead and to the right.",
                    "Numpad4: Left.",
                    "Numpad5: Once around, from ahead to the right.",
                    "Numpad6: Right.",
                    "Numpad1: Behind and to the left.",
                    "Numpad2: Behind.",
                    "Numpad3: Behind and to the right.",
                    "Numpad0: Zero is for a sound you cannot place. It counts in the scored round.",
                    "F11: nothing; Ctrl+Shift: Hearing quiz closed.",
                },
                (key, held) => PressedInAnOpenQuiz(held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[]
                {
                    Key.F11, Key.Escape, Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
                    Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9,
                },
                (keys, held) => PressedInAnOpenQuiz(held, keys));
        }

        /// <summary>The keys are tapped with the given ones held, in a quiz of their own, and what is said within twenty seconds.</summary>
        private static string PressedInAnOpenQuiz(Key[] held, params Key[] keys)
        {
            var quiz = new HearingQuizHotkeysTests();
            quiz.Open();
            int spoken = quiz._speech.Announced.Count;
            quiz._input.Hold(held);
            quiz.Tap(keys);
            for (int tenths = 0; tenths < 200; tenths++)
            {
                quiz._clock.Advance(TimeSpan.FromSeconds(0.1));
                quiz._quiz.Tick();
            }

            return string.Join(" | ", quiz._speech.Announced.Skip(spoken).Select(line => line.Text));
        }
    }
}
