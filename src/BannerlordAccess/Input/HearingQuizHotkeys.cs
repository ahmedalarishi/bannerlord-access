using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The hearing quiz's keys (round 106, step 1c of the sound engine): one that opens and
    /// closes it, and while it is open its compass and the back key, which closes it as well.
    /// The keys of rows and choices reach the quiz as they reach every screen, through the
    /// screens' own table.
    /// </summary>
    internal sealed class HearingQuizHotkeys
    {
        private readonly KeyReader _keys;
        private readonly HearingQuiz _quiz;
        private readonly FirstPressed _whileOpen;

        internal HearingQuizHotkeys(KeyReader keys, HearingQuiz quiz)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _quiz = quiz ?? throw new ArgumentNullException(nameof(quiz));
            _whileOpen = new FirstPressed(keys)
            {
                { ScreenActions.Back, quiz.Close },
                { QuizActions.Compass, quiz.PressNumpad },
            };
        }

        public void Tick()
        {
            if (_keys.WentDown(AnywhereActions.HearingQuiz))
            {
                _quiz.Toggle();
            }
            else if (_quiz.IsOpen)
            {
                _whileOpen.Act();
            }
        }
    }
}
