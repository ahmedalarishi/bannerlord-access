using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The course (round 108, step 2 of the sound engine): where the next stretch of the
    /// way to the tracked target leads, read live (the tracked target since round 109;
    /// until then whatever the brackets were on). It is the point the path key would
    /// turn to at that moment, so that the path beacon's sound and the spoken directions
    /// are one answer. Asked for a few times a second, so it is found without asking
    /// every source for everything.
    /// </summary>
    public class MissionNavigatorCourseTests
    {
        private sealed class CountingTargetSource : IMissionNavTargetSource
        {
            public readonly List<NavTarget> Targets = new List<NavTarget>();

            public int Collected;

            public void Collect(List<NavTarget> into)
            {
                Collected++;
                into.AddRange(Targets);
            }
        }

        private sealed class FakePathSource : IMissionPathSource
        {
            public Func<(float FromX, float FromY), IReadOnlyList<(float X, float Y)>?> Resolve = _ => null;

            public int Asked;

            public bool Throw;

            public IReadOnlyList<(float X, float Y)>? GetPathCorners(
                float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
            {
                Asked++;
                if (Throw)
                {
                    throw new InvalidOperationException("boom");
                }

                return Resolve((fromX, fromY));
            }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly CountingTargetSource _doors = new CountingTargetSource();
        private readonly CountingTargetSource _people = new CountingTargetSource();
        private readonly FakePathSource _paths = new FakePathSource();
        private readonly List<(float X, float Y, float Pitch)> _appliedFacings = new List<(float, float, float)>();
        private NavPlayerState? _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f);

        private MissionNavigator CreateNavigator(bool withPaths = true)
        {
            return new MissionNavigator(
                _reader,
                () => _player,
                new IMissionNavTargetSource[] { _doors, _people },
                new LogService(_logSink),
                (x, y, pitch) => _appliedFacings.Add((x, y, pitch)),
                withPaths ? _paths : null);
        }

        [Fact]
        public void WithNothingTrackedThereIsNoCourse()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            MissionNavigator navigator = CreateNavigator();

            Assert.Null(navigator.SelectedId);
            Assert.Null(navigator.TrackedId);
            Assert.False(navigator.TryReadCourse(out _));
            Assert.Equal(0, _paths.Asked);
        }

        /// <summary>The id says which thing it is and no longer where: a report about a walk is read with the place.</summary>
        [Fact]
        public void TheLogSaysWhereATrackedTargetStands()
        {
            _doors.Targets.Add(new NavTarget("passage:scene 12", "Tavern, door", 412.4f, 30f, 2f));
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.ToggleTracking();

            Assert.Contains(_logSink.Entries, entry => entry.Message == "Tracking Tavern, door (passage:scene 12) at 412, 30, 2.");
        }

        [Fact]
        public void TheCourseIsThePathsNextCorner_ThePointThePathKeyFaces()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 2f));
            _paths.Resolve = _ => new[] { (10f, 0f), (10f, 30f), (0f, 30f) };
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.ToggleTracking();

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal("door", navigator.TrackedId);
            Assert.Equal("door", course.TargetId);
            Assert.Equal((10f, 0f), (course.X, course.Y));
            Assert.False(course.IsLastStretch);
            Assert.False(course.Arrived);

            // A corner has no height of its own: it is said level, at the player's.
            Assert.Equal(0f, course.Z);

            navigator.TurnToPath();
            Assert.Equal((1f, 0f, 0f), _appliedFacings.Last());
        }

        [Fact]
        public void ACornerAlreadyReachedIsPassedOver_AsThePathKeyPassesIt()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _paths.Resolve = _ => new[] { (1f, 0f), (10f, 30f), (0f, 30f) };
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.ToggleTracking();

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal((10f, 30f), (course.X, course.Y));
        }

        [Fact]
        public void TheLastStretchLeadsToThePathsEnd_AndCarriesTheTargetsHeight()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 4f));
            _paths.Resolve = _ => new[] { (0.5f, 29f) };
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.ToggleTracking();

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.True(course.IsLastStretch);
            Assert.Equal((0.5f, 29f), (course.X, course.Y));
            Assert.Equal(4f, course.Z);
        }

        [Theory]
        [InlineData(false, false)] // the mesh has no way there
        [InlineData(true, false)]  // the path system failed
        [InlineData(false, true)]  // no path system at all
        public void WithoutAPathTheCourseIsTheTargetItself(bool pathThrows, bool noPathSystem)
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 20f, 30f, 1f));
            _paths.Throw = pathThrows;
            MissionNavigator navigator = CreateNavigator(withPaths: !noPathSystem);
            navigator.CycleNext();
            navigator.ToggleTracking();

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal((20f, 30f, 1f), (course.X, course.Y, course.Z));
            Assert.True(course.IsLastStretch);
            Assert.False(course.Arrived);
        }

        [Fact]
        public void AtTheTargetTheCourseSaysArrived_UntilTheNavigatorWouldSayReachedAgain()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _paths.Resolve = from => new[] { (0f, 30f) };
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.ToggleTracking();

            _player = new NavPlayerState(0f, 28.5f, 0f, 0f, 1f);
            Assert.True(navigator.TryReadCourse(out NavCourse atTheDoor));
            Assert.True(atTheDoor.Arrived); // before the half-second arrival check has even run

            navigator.Tick();
            Assert.Equal("Reached Tavern, door.", _reader.Announced.Last().Text);

            // Three meters away again: "Reached" is not armed again yet, and the course stays arrived.
            _player = new NavPlayerState(0f, 27f, 0f, 0f, 1f);
            navigator.Tick();
            Assert.True(navigator.TryReadCourse(out NavCourse steppedBack));
            Assert.True(steppedBack.Arrived);

            _player = new NavPlayerState(0f, 20f, 0f, 0f, 1f);
            navigator.Tick();
            Assert.True(navigator.TryReadCourse(out NavCourse walkedAway));
            Assert.False(walkedAway.Arrived);
        }

        [Fact]
        public void WhereTheGameHasItsOwnReach_ArrivedIsThatReach()
        {
            // A horse's mounting spot: in reach only where the game lets the player mount.
            _doors.Targets.Add(new NavTarget("horse", "Rouncey", 0f, 3f, 0f, NavTargetCategories.Mounts, inReach: false));
            MissionNavigator navigator = CreateNavigator(withPaths: false);
            navigator.CycleNext();
            navigator.ToggleTracking();
            _player = new NavPlayerState(0f, 1.5f, 0f, 0f, 1f);

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.False(course.Arrived);
        }

        [Fact]
        public void ATrackedTargetThatLeftTheSceneHasNoCourse()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.ToggleTracking();

            _doors.Targets.Clear();

            Assert.False(navigator.TryReadCourse(out _));
        }

        [Fact]
        public void TheCourseCarriesThePoseItWasReadWith()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            MissionNavigator navigator = CreateNavigator(withPaths: false);
            navigator.CycleNext();
            navigator.ToggleTracking();
            _player = new NavPlayerState(3f, 4f, 1f, 1f, 0f, headingX: 0f, headingY: -1f);

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal((3f, 4f, 1f), (course.Player.X, course.Player.Y, course.Player.Z));
            Assert.Equal((0f, -1f), (course.Player.HeadingX, course.Player.HeadingY));
        }

        [Fact]
        public void OnFootTheHeadingIsWhereThePlayerLooks()
        {
            var onFoot = new NavPlayerState(0f, 0f, 0f, facingX: 0.6f, facingY: 0.8f);

            Assert.Equal((0.6f, 0.8f), (onFoot.HeadingX, onFoot.HeadingY));
        }

        [Fact]
        public void ReadingTheCourseAgainAsksOnlyTheSourceThatHasTheTarget()
        {
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 5f, 5f, 0f, NavTargetCategories.Neutral));
            MissionNavigator navigator = CreateNavigator(withPaths: false);
            navigator.CycleCategoryNext(); // from the doors' category to the people's
            navigator.CycleNext();
            navigator.ToggleTracking();
            Assert.Equal("guard", navigator.SelectedId);
            Assert.True(navigator.TryReadCourse(out _)); // finds out which source has it

            int doorsBefore = _doors.Collected;
            int peopleBefore = _people.Collected;
            for (int i = 0; i < 5; i++)
            {
                Assert.True(navigator.TryReadCourse(out NavCourse course));
                Assert.Equal("guard", course.TargetId);
            }

            Assert.Equal(doorsBefore, _doors.Collected);
            Assert.Equal(peopleBefore + 5, _people.Collected);
        }

        [Fact]
        public void TheArrivalCheckAsksOnlyTheSourceThatHasTheTarget()
        {
            // Twice a second while anything is chosen: it must not ask every source for everything (round 109).
            _doors.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 5f, 5f, 0f, NavTargetCategories.Neutral));
            MissionNavigator navigator = CreateNavigator(withPaths: false);
            navigator.CycleCategoryNext();
            navigator.CycleNext();
            navigator.Tick(); // finds out which source has it

            int doorsBefore = _doors.Collected;
            int peopleBefore = _people.Collected;
            for (int i = 0; i < 6; i++)
            {
                navigator.Tick();
            }

            Assert.Equal(doorsBefore, _doors.Collected);
            Assert.Equal(peopleBefore + 6, _people.Collected);

            // And it still says "Reached" when the player gets there.
            _player = new NavPlayerState(5f, 4f, 0f, 0f, 1f);
            navigator.Tick();
            Assert.Equal("Reached Prison Guard.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ATargetThatMovedToAnotherSourceIsStillFound()
        {
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 5f, 5f, 0f, NavTargetCategories.Neutral));
            MissionNavigator navigator = CreateNavigator(withPaths: false);
            navigator.CycleNext();
            navigator.ToggleTracking();
            Assert.True(navigator.TryReadCourse(out _));

            // The same id from the other source now (someone who became a quest's person, say).
            _people.Targets.Clear();
            _doors.Targets.Add(new NavTarget("guard", "Prison Guard", 6f, 5f, 0f, NavTargetCategories.Quests));

            Assert.True(navigator.TryReadCourse(out NavCourse course));
            Assert.Equal(6f, course.X);
        }

        [Fact]
        public void ASourceThatFailsIsLoggedAndPassedOver()
        {
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 5f, 5f, 0f, NavTargetCategories.Neutral));
            var navigator = new MissionNavigator(
                _reader,
                () => _player,
                new IMissionNavTargetSource[] { new ThrowingTargetSource(), _people },
                new LogService(_logSink),
                (x, y, pitch) => { });
            navigator.CycleNext();
            navigator.ToggleTracking();

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal("guard", course.TargetId);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }

        private sealed class ThrowingTargetSource : IMissionNavTargetSource
        {
            public void Collect(List<NavTarget> into) => throw new InvalidOperationException("boom");
        }
    }
}
