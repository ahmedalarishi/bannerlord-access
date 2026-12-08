using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// One sound system's wait for the sound output (round 125). The path beacon, the
    /// sweep and the hearing quiz each had this in code of their own: ask for the
    /// output, once at a time; know whether it is there, still asked for, or did not
    /// open; act when the answer comes.
    ///
    /// Whether the output is open is the output's to say. A wait passes every asking on,
    /// and keeps only how its own last asking ended.
    /// </summary>
    public class OutputWaitTests
    {
        /// <summary>Every asking that was passed on to the output, as the call that answers it.</summary>
        private readonly List<Action<bool>> _passedOn = new List<Action<bool>>();

        private readonly List<bool> _told = new List<bool>();

        /// <summary>Set, the output answers during the asking itself: it is open already, or it is gone.</summary>
        private bool? _answersAtOnce;

        private Exception? _throwsOnAsking;

        private OutputWait Create()
        {
            return new OutputWait(whenEnded =>
            {
                _passedOn.Add(whenEnded);
                if (_answersAtOnce != null)
                {
                    whenEnded(_answersAtOnce.Value);
                }

                if (_throwsOnAsking != null)
                {
                    throw _throwsOnAsking;
                }
            });
        }

        [Fact]
        public void UntilItIsAskedNothingIsOpened_AndItIsNeitherReadyNorFailed()
        {
            OutputWait wait = Create();

            Assert.Empty(_passedOn);
            Assert.False(wait.IsAsked);
            Assert.False(wait.IsReady);
            Assert.False(wait.HasFailed);
        }

        [Fact]
        public void Asked_ItWaitsForTheAnswer()
        {
            OutputWait wait = Create();

            wait.Ask(_told.Add);

            Assert.Single(_passedOn);
            Assert.True(wait.IsAsked);
            Assert.False(wait.IsReady);
            Assert.False(wait.HasFailed);
            Assert.Empty(_told);
        }

        [Fact]
        public void WhileItWaits_AnotherAskingIsNotPassedOn_AndTheFirstAskerIsTheOneTold()
        {
            OutputWait wait = Create();
            var later = new List<bool>();
            wait.Ask(_told.Add);

            wait.Ask(later.Add);
            wait.Ask();

            Assert.Single(_passedOn);

            _passedOn.Single()(true);
            Assert.Equal(new[] { true }, _told);
            Assert.Empty(later);
        }

        [Fact]
        public void TheOutputOpens_ItIsReady_AndTheAskerIsToldOnceThatIsSo()
        {
            OutputWait wait = Create();
            bool? readyWhenTold = null;
            wait.Ask(opened =>
            {
                _told.Add(opened);
                readyWhenTold = wait.IsReady && !wait.IsAsked;
            });

            _passedOn.Single()(true);

            Assert.True(wait.IsReady);
            Assert.False(wait.IsAsked);
            Assert.False(wait.HasFailed);
            Assert.Equal(new[] { true }, _told);
            Assert.True(readyWhenTold); // what the asker does next may ask how things stand
        }

        [Fact]
        public void TheOutputDoesNotOpen_ItHasFailed_AndTheAskerIsToldOnceThatIsSo()
        {
            OutputWait wait = Create();
            bool? failedWhenTold = null;
            wait.Ask(opened =>
            {
                _told.Add(opened);
                failedWhenTold = wait.HasFailed && !wait.IsAsked;
            });

            _passedOn.Single()(false);

            Assert.False(wait.IsReady);
            Assert.False(wait.IsAsked);
            Assert.True(wait.HasFailed);
            Assert.Equal(new[] { false }, _told);
            Assert.True(failedWhenTold);
        }

        [Fact]
        public void AfterAFailureItCanBeAskedAgain_AndTheFailureIsForgottenWhileItWaits()
        {
            OutputWait wait = Create();
            wait.Ask();
            _passedOn[0](false);

            wait.Ask();

            Assert.Equal(2, _passedOn.Count);
            Assert.True(wait.IsAsked);
            Assert.False(wait.HasFailed);

            _passedOn[1](true);
            Assert.True(wait.IsReady);
            Assert.False(wait.HasFailed);
        }

        [Fact]
        public void AnOutputThatIsOpenAlready_AnswersDuringTheAsking()
        {
            _answersAtOnce = true;
            OutputWait wait = Create();

            wait.Ask(_told.Add);

            Assert.True(wait.IsReady);
            Assert.False(wait.IsAsked);
            Assert.Equal(new[] { true }, _told);
        }

        [Fact]
        public void EveryAskingGoesToTheOutput_EvenWhenItWasThereLastTime()
        {
            // The quiz asks each time it is opened. The output may be gone by then: the
            // mod is closing.
            _answersAtOnce = true;
            OutputWait wait = Create();
            wait.Ask();

            _answersAtOnce = false;
            wait.Ask(_told.Add);

            Assert.Equal(2, _passedOn.Count);
            Assert.False(wait.IsReady);
            Assert.True(wait.HasFailed);
            Assert.Equal(new[] { false }, _told);
        }

        [Fact]
        public void AnAskingThatThrows_HasEndedWithoutAnOutput_TheAskerIsTold_AndTheExceptionGoesOn()
        {
            _throwsOnAsking = new InvalidOperationException("no thread for the opening");
            OutputWait wait = Create();

            InvalidOperationException thrown = Assert.Throws<InvalidOperationException>(() => wait.Ask(_told.Add));

            Assert.Same(_throwsOnAsking, thrown);
            Assert.False(wait.IsAsked);
            Assert.False(wait.IsReady);
            Assert.True(wait.HasFailed);
            Assert.Equal(new[] { false }, _told);

            // It is not left waiting for an answer that will never come.
            _throwsOnAsking = null;
            wait.Ask(_told.Add);
            Assert.Equal(2, _passedOn.Count);
            Assert.True(wait.IsAsked);
        }

        [Fact]
        public void AnAskingHasOneEnd_ASecondAnswerToItIsDropped()
        {
            OutputWait wait = Create();
            wait.Ask(_told.Add);
            _passedOn[0](false);

            AssertALaterYesIsDropped(wait);
        }

        [Fact]
        public void AnAnswerThatComesAfterTheAskingThrew_IsDroppedToo()
        {
            _throwsOnAsking = new InvalidOperationException();
            OutputWait wait = Create();
            Assert.Throws<InvalidOperationException>(() => wait.Ask(_told.Add));

            AssertALaterYesIsDropped(wait);
        }

        /// <summary>The asking has ended with a no. A yes that comes for it afterwards changes nothing, and nobody is told.</summary>
        private void AssertALaterYesIsDropped(OutputWait wait)
        {
            _passedOn[0](true);

            Assert.Equal(new[] { false }, _told);
            Assert.False(wait.IsReady);
            Assert.True(wait.HasFailed);
        }

        [Fact]
        public void AnAskerThatThrowsWhenTold_IsToldOnce_AndTheOutputIsStillReady()
        {
            _answersAtOnce = true;
            OutputWait wait = Create();
            int told = 0;

            Assert.Throws<NotSupportedException>(() => wait.Ask(opened =>
            {
                told++;
                throw new NotSupportedException("the screen could not be shown");
            }));

            Assert.Equal(1, told);
            Assert.True(wait.IsReady);
            Assert.False(wait.HasFailed);
            Assert.False(wait.IsAsked);
        }

        [Fact]
        public void WithoutAnOutputToAskItCannotBeMade()
        {
            ArgumentNullException thrown = Assert.Throws<ArgumentNullException>(() => new OutputWait(null!));

            Assert.Equal("ensureSoundOutput", thrown.ParamName);
        }
    }
}
