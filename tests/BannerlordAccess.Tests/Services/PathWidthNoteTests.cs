using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The measurement of the path key (round 121): <see cref="PathWidthNote"/> says what it is for.</summary>
    public class PathWidthNoteTests
    {
        private sealed class FakePoints : IPathPointSource
        {
            public readonly List<string> Asked = new List<string>();

            public Func<float, IReadOnlyList<(float X, float Y)>?> Resolve = _ => null;

            public IReadOnlyList<(float X, float Y)>? GetPathPoints(
                float fromX, float fromY, float fromZ, float toX, float toY, float toZ, float bodyRadius)
            {
                Asked.Add(FormattableString.Invariant($"{fromX} {fromY} {fromZ} to {toX} {toY} {toZ}, radius {bodyRadius}"));
                return Resolve(bodyRadius);
            }

            /// <summary>What the game is said to have answered where it gave no path.</summary>
            public PathAnswer Answer = new PathAnswer(hasScene: true, startOnMesh: true, targetOnMesh: true, onOneFace: false, gameSaidYes: false, points: 0);

            public readonly List<string> AskedAgain = new List<string>();

            public PathAnswer AskAgain(
                float fromX, float fromY, float fromZ, float toX, float toY, float toZ, float bodyRadius)
            {
                AskedAgain.Add(FormattableString.Invariant($"{fromX} {fromY} {fromZ} to {toX} {toY} {toZ}, radius {bodyRadius}"));
                return Answer;
            }
        }

        private static readonly (float X, float Y)[] AlongTheFence = { (10f, 20f), (10f, 30f), (40f, 30f), (40f, 70f) };
        private static readonly (float X, float Y)[] ClearOfTheFence = { (10f, 20f), (9.63f, 20f), (9.63f, 30f), (40f, 30f), (40f, 70f) };

        private readonly FakePoints _paths = new FakePoints();
        private readonly FakeLogSink _sink = new FakeLogSink();

        private string LineFor(Func<float, IReadOnlyList<(float X, float Y)>?> resolve)
        {
            _paths.Resolve = resolve;
            new PathWidthNote(_paths, () => 0.37f, new LogService(_sink)).Write(
                new NavPlayerState(10f, 20f, 1.5f, facingX: 0f, facingY: 1f),
                new NavTarget("arena", "Arena, door", 40f, 70f, 2.5f));
            return Assert.Single(_sink.Entries).Message;
        }

        [Fact]
        public void TheLogGetsBothWays_EachWithItsPointsItsLengthAndWhereItBegins()
        {
            Assert.Equal(
                "Way to Arena, door from 10.00, 20.00: 4 points, 80.00 m, first 10.00 20.00; 10.00 30.00; 40.00 30.00. "
                + "For a body of 0.37 m: 5 points, 80.74 m, first 10.00 20.00; 9.63 20.00; 9.63 30.00.",
                LineFor(radius => radius == 0f ? AlongTheFence : ClearOfTheFence));
        }

        [Fact]
        public void BothAreAskedForTheSameTwoPlaces()
        {
            LineFor(_ => AlongTheFence);

            Assert.Equal(new[] { "10 20 1.5 to 40 70 2.5, radius 0", "10 20 1.5 to 40 70 2.5, radius 0.37" }, _paths.Asked);
        }

        [Fact]
        public void TheSameWayIsSaidInAWord_AlsoWhenAPointDiffersByLessThanACentimeter()
        {
            Assert.EndsWith(
                "40.00 30.00. For a body of 0.37 m: the same.",
                LineFor(radius => AlongTheFence.Select(point => (point.X + radius / 100f, point.Y)).ToArray()));
        }

        [Fact]
        public void AWayThatDiffersOnlyAtItsEnd_IsNotTheSame()
        {
            (float X, float Y)[] other = AlongTheFence.ToArray();
            other[3] = (40f, 69f);

            Assert.EndsWith("For a body of 0.37 m: 4 points, 79.00 m, first 10.00 20.00; 10.00 30.00; 40.00 30.00.", LineFor(radius => radius == 0f ? AlongTheFence : other));
        }

        [Fact]
        public void NoWayIsSaidToo()
        {
            Assert.EndsWith(
                "40.00 30.00. For a body of 0.37 m: none, the game says no, between two faces.",
                LineFor(radius => radius == 0f ? AlongTheFence : null));
        }

        [Fact]
        public void NoWayEitherWay()
        {
            Assert.Equal(
                "Way to Arena, door from 10.00, 20.00: none, the game says no, between two faces. For a body of 0.37 m: the same.",
                LineFor(_ => null));
        }

        /// <summary>
        /// Round 129, from a session's log: one meter from a fighter at an arena's edge the
        /// line said "none", and nothing said which of the game's answers that was. The
        /// line now names it, so the next log can tell.
        /// </summary>
        [Theory]
        [InlineData(false, true, true, false, false, 0, "none, no scene to ask")]
        [InlineData(true, false, true, false, false, 0, "none, no mesh at the start")]
        [InlineData(true, true, false, false, false, 0, "none, no mesh at the target")]
        [InlineData(true, false, false, false, false, 0, "none, no mesh at the start and none at the target")]
        [InlineData(true, true, true, false, false, 0, "none, the game says no, between two faces")]
        [InlineData(true, true, true, true, false, 0, "none, the game says no, on one face")]
        [InlineData(true, true, true, true, true, 0, "none, the game says yes with 0 points, on one face")]
        public void NoWaySaysWhichOfTheGameAnswersItWas(
            bool hasScene, bool startOnMesh, bool targetOnMesh, bool onOneFace, bool gameSaidYes, int points, string said)
        {
            _paths.Answer = new PathAnswer(hasScene, startOnMesh, targetOnMesh, onOneFace, gameSaidYes, points);

            Assert.Equal(
                "Way to Arena, door from 10.00, 20.00: " + said + ". For a body of 0.37 m: the same.",
                LineFor(_ => null));
        }

        [Fact]
        public void TheGameIsAskedAgainOnlyWhereThereWasNoWay_ForTheSamePlacesAndTheSameWidth()
        {
            LineFor(radius => radius == 0f ? AlongTheFence : null);

            Assert.Equal(new[] { "10 20 1.5 to 40 70 2.5, radius 0.37" }, _paths.AskedAgain);
        }

        [Fact]
        public void WhereBothWaysAreFound_TheGameIsNotAskedAgain()
        {
            LineFor(_ => AlongTheFence);

            Assert.Empty(_paths.AskedAgain);
        }

        [Fact]
        public void TheNumbersHaveAPointInEveryLanguage()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // writes a comma in numbers
                Assert.StartsWith("Way to Arena, door from 10.00, 20.00: 4 points, 80.00 m, first 10.00 20.00;", LineFor(_ => AlongTheFence));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Fact]
        public void AQueryThatFailsIsLogged_AndGoesNoFurther()
        {
            Assert.Contains("could not be measured", LineFor(_ => throw new InvalidOperationException("boom")));
        }
    }
}
