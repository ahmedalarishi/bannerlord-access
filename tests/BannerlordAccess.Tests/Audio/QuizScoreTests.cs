using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The hearing quiz's compass and its scoring (round 106, step 1c of the sound engine).
    /// The numpad is the compass: the key that lies in a direction on the pad stands for
    /// that direction. A round is judged by numbers fixed before it is played: nine in ten
    /// answers within one step of the truth, and ahead mixed up with behind at most one
    /// time in ten.
    /// </summary>
    public class QuizScoreTests
    {
        [Theory]
        [InlineData(8, 0, "ahead")]
        [InlineData(9, 1, "ahead and to the right")]
        [InlineData(6, 2, "right")]
        [InlineData(3, 3, "behind and to the right")]
        [InlineData(2, 4, "behind")]
        [InlineData(1, 5, "behind and to the left")]
        [InlineData(4, 6, "left")]
        [InlineData(7, 7, "ahead and to the left")]
        public void TheNumpadIsACompass(int digit, int direction, string name)
        {
            Assert.Equal(direction, QuizCompass.FromNumpad(digit));
            Assert.Equal(name, QuizCompass.Name(direction));
            Assert.Equal(direction * 45.0, QuizCompass.Degrees(direction));
        }

        [Fact]
        public void FiveAndZeroAreNoDirections()
        {
            Assert.Null(QuizCompass.FromNumpad(5));
            Assert.Null(QuizCompass.FromNumpad(0));
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(0, 1, 1)]
        [InlineData(0, 7, 1)]
        [InlineData(1, 7, 2)]
        [InlineData(0, 4, 4)]
        [InlineData(6, 1, 3)]
        public void StepsAreCountedAroundTheCircle(int from, int to, int steps)
        {
            Assert.Equal(steps, QuizCompass.Steps(from, to));
        }

        [Theory]
        [InlineData(0, 4, true)]   // ahead taken for behind
        [InlineData(4, 0, true)]
        [InlineData(1, 3, true)]   // ahead and right taken for behind and right
        [InlineData(7, 5, true)]
        [InlineData(2, 2, false)]  // right has no other side to be mixed up with
        [InlineData(2, 6, false)]  // right taken for left is another mistake
        [InlineData(0, 1, false)]
        public void AheadAndBehindAreMixedUpWhenTheAnswerIsTheMirrorAcrossTheEars(int truth, int answer, bool swapped)
        {
            Assert.Equal(swapped, QuizCompass.IsFrontBackSwap(truth, answer));
        }

        [Theory]
        [InlineData(2, 6, true)]
        [InlineData(1, 7, true)]
        [InlineData(3, 5, true)]
        [InlineData(0, 0, false)]
        [InlineData(0, 4, false)]
        public void LeftAndRightAreMixedUpWhenTheAnswerIsTheMirrorAcrossTheNose(int truth, int answer, bool swapped)
        {
            Assert.Equal(swapped, QuizCompass.IsLeftRightSwap(truth, answer));
        }

        private static List<QuizAnswer> Answers(params (int Truth, int Answer)[] pairs)
        {
            return pairs.Select(pair => new QuizAnswer(pair.Truth, pair.Answer, seconds: 1.5, replays: 0)).ToList();
        }

        [Fact]
        public void ARoundIsCounted()
        {
            QuizResult result = QuizResult.From(Answers(
                (0, 0), (0, 0), (0, 4),                 // ahead: twice right, once taken for behind
                (1, 2), (1, 1),                         // ahead and right: once a step off
                (2, 6),                                 // right taken for left
                (4, QuizCompass.CannotTell),            // could not tell
                (6, 6)));

            Assert.Equal(8, result.Total);
            Assert.Equal(4, result.Right);
            Assert.Equal(5, result.WithinOneStep);
            Assert.Equal(1, result.FrontBackSwaps);
            Assert.Equal(6, result.FrontBackChances); // every sound but the two straight to a side
            Assert.Equal(1, result.LeftRightSwaps);
            Assert.Equal(1, result.CouldNotTell);
            Assert.Equal(2, result.Count(0, 0));
            Assert.Equal(1, result.Count(0, 4));
            Assert.Equal(1, result.Count(4, QuizCompass.CannotTell));
        }

        [Fact]
        public void TheMarksAreNineInTenWithinOneStep_AndAheadForBehindAtMostOneTimeInTen()
        {
            // Forty sounds, five from each direction: 36 right, 4 a step off, no swaps.
            var good = new List<(int, int)>();
            for (int direction = 0; direction < 8; direction++)
            {
                for (int i = 0; i < 5; i++)
                {
                    good.Add((direction, direction));
                }
            }

            good[0] = (0, 1);
            good[5] = (1, 2);
            Assert.True(QuizResult.From(Answers(good.ToArray())).MeetsDirectionMark);
            Assert.True(QuizResult.From(Answers(good.ToArray())).MeetsFrontBackMark);

            // Five answers two steps off: 35 of 40 within one step is under nine in ten.
            var loose = new List<(int, int)>(good);
            for (int i = 10; i < 15; i++)
            {
                loose[i] = (2, 0);
            }

            Assert.False(QuizResult.From(Answers(loose.ToArray())).MeetsDirectionMark);

            // Four of the thirty sounds that have a mirror are taken for it: more than one in ten.
            var swapping = new List<(int, int)>(good);
            swapping[1] = (0, 4);
            swapping[2] = (0, 4);
            swapping[20] = (4, 0);
            swapping[21] = (4, 0);
            Assert.False(QuizResult.From(Answers(swapping.ToArray())).MeetsFrontBackMark);
        }

        [Fact]
        public void TheSummarySaysTheCountsTheMixUpsAndTheHardestDirection()
        {
            QuizResult result = QuizResult.From(Answers(
                (0, 0), (0, 0), (0, 0),
                (1, 2), (1, 2), (1, 1),
                (4, 0), (4, 4), (4, 4),
                (6, QuizCompass.CannotTell), (6, 6), (6, 6)));

            // One mix-up among the nine sounds that have another side is more than one in ten.
            Assert.Equal(
                "8 of 12 right, 10 within one step. Ahead and behind mixed up 1 time. Could not tell: 1. "
                + "Hardest: ahead and to the right, 1 of 3 right, mostly taken for right. "
                + "Mark missed: fewer than nine in ten within one step. "
                + "Mark missed: ahead and behind mixed up more than one time in ten.",
                result.Summary());
        }

        [Fact]
        public void APerfectRoundSaysSo()
        {
            QuizResult result = QuizResult.From(Answers((0, 0), (2, 2), (4, 4), (6, 6)));

            Assert.Equal("4 of 4 right. Ahead and behind never mixed up. Both marks met.", result.Summary());
        }

        [Fact]
        public void TheLogGetsOneLineForEachDirectionThatWasPlayed()
        {
            QuizResult result = QuizResult.From(Answers((0, 0), (0, 4), (2, 2), (2, QuizCompass.CannotTell)));

            Assert.Equal(
                new[]
                {
                    "ahead: 2 sounds, 1 right; heard as ahead 1, behind 1",
                    "right: 2 sounds, 1 right; heard as right 1, could not tell 1",
                },
                result.TableLines().ToArray());
        }

        [Fact]
        public void ARoundWithNoAnswersIsNoResult()
        {
            QuizResult result = QuizResult.From(new List<QuizAnswer>());

            Assert.Equal(0, result.Total);
            Assert.Equal("No sound was answered.", result.Summary());
        }
    }
}
