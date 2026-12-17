using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The place in front of a game's keyboard: it takes the filter's judge, and a test lets
    /// the game's frames pass through it, each with so many questions.
    /// </summary>
    public sealed class FakeKeyboardFilter : IKeyboardFilter
    {
        private const int QuestionsOfAMeasurement = 1000;

        public IKeyJudge? Judge { get; private set; }

        public int TimesPutIn { get; private set; }

        /// <summary>The game is not as the filter expects it: it cannot be put in.</summary>
        public bool CannotBePutIn { get; set; }

        /// <summary>It is put in, and then cannot be measured.</summary>
        public bool CannotBeMeasured { get; set; }

        /// <summary>It cannot be taken out either.</summary>
        public bool CannotBeTakenOut { get; set; }

        public string StandingThere { get; set; } = "the filter";

        public void PutIn(IKeyJudge judge)
        {
            TimesPutIn++;
            Judge = CannotBePutIn ? throw new InvalidOperationException("planted at the putting in") : judge;
        }

        public void TakeOut() =>
            Judge = CannotBeTakenOut ? throw new InvalidOperationException("planted at the taking out") : (IKeyJudge?)null;

        public (double Without, double With) TimeOfAQuestion()
        {
            if (CannotBeMeasured)
            {
                throw new InvalidOperationException("planted at the measurement");
            }

            for (int question = 0; question < QuestionsOfAMeasurement; question++)
            {
                Judge?.Tell(Key.W, keyboardSays: false);
            }

            return (0.0512, 0.0678);
        }

        /// <summary>One frame of the game's: it reads its keyboard anew, and asks so many questions about a key that nobody presses.</summary>
        public void Frame(int questions = 0)
        {
            Judge?.NextFrame();
            for (int question = 0; question < questions; question++)
            {
                Judge?.Tell(Key.W, keyboardSays: false);
            }
        }
    }
}
