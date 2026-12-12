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

        // ---- where the two faces lie, and the body's own place (round 145) -----------------------
        //
        // From a session's log: at one spot at an arena's edge the game said no "between
        // two faces", to four enemies it had found ways to a meter beside the spot. The
        // line could not say why. It now says where each face lies, and what the game
        // answers when it is asked from the body's own place, as it asks for its own people.

        private static readonly PathAnswer NoBetweenTwoFaces =
            new PathAnswer(hasScene: true, startOnMesh: true, targetOnMesh: true, onOneFace: false, gameSaidYes: false, points: 0);

        private string NoneFor(PathAnswer answer)
        {
            _paths.Answer = answer;
            string line = LineFor(_ => null);
            const string start = "Way to Arena, door from 10.00, 20.00: ", end = ". For a body of 0.37 m: the same.";
            Assert.StartsWith(start, line, StringComparison.Ordinal);
            Assert.EndsWith(end, line, StringComparison.Ordinal);
            return line.Substring(start.Length, line.Length - start.Length - end.Length);
        }

        [Fact]
        public void WhereTheGameSaidNo_TheLineSaysOnWhichPartOfTheMeshEachFaceLiesAndHowHigh()
        {
            Assert.Equal(
                "none, the game says no, between two faces; the start's face is on island 1, its middle 6.80 m above the body; "
                + "the target's face is on island 0, its middle 0.12 m below it",
                NoneFor(NoBetweenTwoFaces.WithFaces(new FaceNote(1, 6.8f), new FaceNote(0, -0.12f))));
        }

        [Fact]
        public void AFaceTheGameGaveNoRecordOf_IsSaidAsSuch_AndTheOtherStillHasItsNumbers()
        {
            Assert.Equal(
                "none, the game says no, between two faces; the start's face has no record; "
                + "the target's face is on island 3, its middle 0.00 m above it",
                NoneFor(NoBetweenTwoFaces.WithFaces(null, new FaceNote(3, 0f))));
        }

        [Fact]
        public void WithNoFaceAskedAbout_TheLineIsTheOneItWas_AndTwoFacesWithoutARecordAreSaid()
        {
            Assert.Equal("none, the game says no, between two faces", NoneFor(NoBetweenTwoFaces));
            _sink.Entries.Clear();

            Assert.Equal(
                "none, the game says no, between two faces; the start's face has no record; the target's face has no record",
                NoneFor(NoBetweenTwoFaces.WithFaces(null, null)));
        }

        [Fact]
        public void AHeightThatRoundsToNothing_IsNotSaidAsBelow()
        {
            Assert.Contains(
                "the start's face is on island 2, its middle 0.00 m above the body",
                NoneFor(NoBetweenTwoFaces.WithFaces(new FaceNote(2, -0.004f), null)),
                StringComparison.Ordinal);
        }

        [Fact]
        public void WhereAPlaceHasNoFace_TheBodysOwnPlaceIsStillSaid()
        {
            var noMeshAtTheStart = new PathAnswer(hasScene: true, startOnMesh: false, targetOnMesh: true, onOneFace: false, gameSaidYes: false, points: 0);

            Assert.Equal(
                "none, no mesh at the start; "
                + "from the body's own place as the game keeps it, on island 0 with its middle 0.21 m below the body, the game says yes with 3 points",
                NoneFor(noMeshAtTheStart.WithTheBodysOwn(new BodysOwnAnswer(new FaceNote(0, -0.21f), hasFace: true, gameSaidYes: true, points: 3))));
        }

        [Fact]
        public void WithNoSceneToAsk_NothingMoreIsSaid()
        {
            var noScene = new PathAnswer(hasScene: false, startOnMesh: false, targetOnMesh: false, onOneFace: false, gameSaidYes: false, points: 0);

            Assert.Equal(
                "none, no scene to ask",
                NoneFor(noScene.WithFaces(new FaceNote(1, 1f), new FaceNote(1, 1f))
                    .WithTheBodysOwn(new BodysOwnAnswer(null, hasFace: false, gameSaidYes: false, points: 0))));
        }

        [Fact]
        public void TheBodysOwnPlace_IsSaidWithItsFaceAndWithWhatTheGameAnswersFromThere()
        {
            PathAnswer faces = NoBetweenTwoFaces.WithFaces(new FaceNote(1, 6.8f), new FaceNote(0, -0.12f));

            Assert.Equal(
                "none, the game says no, between two faces; the start's face is on island 1, its middle 6.80 m above the body; "
                + "the target's face is on island 0, its middle 0.12 m below it; "
                + "from the body's own place as the game keeps it, on island 0 with its middle 0.21 m below the body, the game says yes with 3 points",
                NoneFor(faces.WithTheBodysOwn(new BodysOwnAnswer(new FaceNote(0, -0.21f), hasFace: true, gameSaidYes: true, points: 3))));
            _sink.Entries.Clear();

            Assert.EndsWith(
                "; from the body's own place as the game keeps it, on island 1 with its middle 6.80 m above the body, the game says no",
                NoneFor(faces.WithTheBodysOwn(new BodysOwnAnswer(new FaceNote(1, 6.8f), hasFace: true, gameSaidYes: false, points: 0))),
                StringComparison.Ordinal);
            _sink.Entries.Clear();

            Assert.EndsWith(
                "; from the body's own place as the game keeps it, on a face with no record, the game says yes with 2 points",
                NoneFor(faces.WithTheBodysOwn(new BodysOwnAnswer(null, hasFace: true, gameSaidYes: true, points: 2))),
                StringComparison.Ordinal);
            _sink.Entries.Clear();

            Assert.EndsWith(
                "; the body's own place as the game keeps it has no face",
                NoneFor(faces.WithTheBodysOwn(new BodysOwnAnswer(null, hasFace: false, gameSaidYes: false, points: 0))),
                StringComparison.Ordinal);
        }

        [Fact]
        public void TheFacesAndTheBodysOwnPlace_AreKeptInWhicheverOrderTheyAreAdded()
        {
            var own = new BodysOwnAnswer(new FaceNote(0, -0.21f), hasFace: true, gameSaidYes: true, points: 3);
            string facesFirst = NoneFor(NoBetweenTwoFaces.WithFaces(new FaceNote(1, 6.8f), new FaceNote(0, -0.12f)).WithTheBodysOwn(own));
            _sink.Entries.Clear();

            Assert.Equal(facesFirst, NoneFor(NoBetweenTwoFaces.WithTheBodysOwn(own).WithFaces(new FaceNote(1, 6.8f), new FaceNote(0, -0.12f))));
            Assert.Contains("the start's face is on island 1", facesFirst, StringComparison.Ordinal);
            Assert.Contains("from the body's own place", facesFirst, StringComparison.Ordinal);
        }

        [Fact]
        public void TheBodysOwnPlace_IsSaidAlsoWhereNoFaceHasARecord()
        {
            Assert.Equal(
                "none, the game says no, between two faces; "
                + "from the body's own place as the game keeps it, on island 0 with its middle 0.21 m below the body, the game says yes with 3 points",
                NoneFor(NoBetweenTwoFaces.WithTheBodysOwn(new BodysOwnAnswer(new FaceNote(0, -0.21f), hasFace: true, gameSaidYes: true, points: 3))));
        }

        [Fact]
        public void TheNumbersAreWrittenWithAPoint_WhateverTheComputersLanguage()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                Assert.Contains("its middle 6.80 m above the body", NoneFor(NoBetweenTwoFaces.WithFaces(new FaceNote(1, 6.8f), null)), StringComparison.Ordinal);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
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
