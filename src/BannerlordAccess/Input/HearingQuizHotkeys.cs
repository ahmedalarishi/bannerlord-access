using System;
using BannerlordAccess.Audio;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The hearing quiz's keys (round 106, step 1c of the sound engine). Shift plus F11
    /// opens and closes it since round 111, when the user gave Ctrl plus F11 to the
    /// options screen: F11 alone is the sound check's key, and the game binds F11 in no
    /// single-player category. While the quiz is open, the numpad's digits are its
    /// compass and Escape closes it. The arrows, Space and Enter reach the quiz as they
    /// reach every screen, through the screen keys.
    /// </summary>
    internal sealed class HearingQuizHotkeys
    {
        private static readonly Key[] Numpad =
        {
            Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9,
        };

        private readonly IInputSource _input;
        private readonly HearingQuiz _quiz;

        public HearingQuizHotkeys(IInputSource input, HearingQuiz quiz)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _quiz = quiz ?? throw new ArgumentNullException(nameof(quiz));
        }

        public void Tick()
        {
            bool shift = _input.IsKeyDown(Key.LeftShift) || _input.IsKeyDown(Key.RightShift);
            bool control = _input.IsKeyDown(Key.LeftControl) || _input.IsKeyDown(Key.RightControl);
            if (_input.IsKeyPressed(Key.F11) && shift && !control)
            {
                _quiz.Toggle();
                return;
            }

            if (!_quiz.IsOpen)
            {
                return;
            }

            if (_input.IsKeyPressed(Key.Escape))
            {
                _quiz.Close();
                return;
            }

            for (int digit = 0; digit < Numpad.Length; digit++)
            {
                if (_input.IsKeyPressed(Numpad[digit]))
                {
                    _quiz.PressNumpad(digit);
                    return;
                }
            }
        }
    }
}
