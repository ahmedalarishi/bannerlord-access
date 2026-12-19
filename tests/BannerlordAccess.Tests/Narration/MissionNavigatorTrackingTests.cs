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
    /// Tracking (round 109, the user's design after the beacon's first field test): the
    /// path beacon sounded for whatever the brackets were on, so browsing the list moved
    /// it from target to target. A key now makes the chosen target the tracked one. The
    /// beacon leads to the tracked target and to nothing else, while the brackets, the
    /// path key, the facing key and the repeat key go on working on whatever is chosen.
    /// The tracked target is the destination: "Reached" is said for it too.
    /// </summary>
    public class MissionNavigatorTrackingTests
    {
        private sealed class FakeTargetSource : IMissionNavTargetSource
        {
            public readonly List<NavTarget> Targets = new List<NavTarget>();

            public void Collect(List<NavTarget> into) => into.AddRange(Targets);
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeTargetSource _source = new FakeTargetSource();
        private NavPlayerState? _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f);

        private MissionNavigator CreateNavigator(KeyBindings? keys = null)
        {
            return new MissionNavigator(
                _reader,
                () => _player,
                new IMissionNavTargetSource[] { _source },
                new LogService(new FakeLogSink()),
                (x, y, pitch) => { },
                keys: keys);
        }

        /// <summary>A door thirty meters north, a chair ten meters east, a guard five meters north-east.</summary>
        private void AddADoorAChairAndAGuard()
        {
            _source.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _source.Targets.Add(new NavTarget("chair", "Chair", 10f, 0f, 0f));
            _source.Targets.Add(new NavTarget("guard", "Prison Guard", 4f, 3f, 0f, NavTargetCategories.Neutral, status: "standing guard"));
        }

        /// <summary>The brackets choose a target by its id, as a player would by pressing until they hear it.</summary>
        private void Choose(MissionNavigator navigator, string id)
        {
            for (int presses = 0; presses < 20 && navigator.SelectedId != id; presses++)
            {
                navigator.CycleNext();
            }

            Assert.Equal(id, navigator.SelectedId);
        }

        private string LastSpoken => _reader.Announced.Last().Text;

        /// <summary>The scene, with one of its targets chosen by the brackets.</summary>
        private MissionNavigator Choosing(string id)
        {
            AddADoorAChairAndAGuard();
            MissionNavigator navigator = CreateNavigator();
            if (id == "guard")
            {
                navigator.CycleCategoryNext(); // to the people
            }

            Choose(navigator, id);
            return navigator;
        }

        /// <summary>The scene with its door chosen and tracked: where most of these tests start.</summary>
        private MissionNavigator TrackingTheDoor()
        {
            MissionNavigator navigator = Choosing("door");
            navigator.ToggleTracking();
            return navigator;
        }

        /// <summary>The door tracked, and the brackets moved on to the chair.</summary>
        private MissionNavigator TrackingTheDoorWithTheBracketsOnTheChair()
        {
            MissionNavigator navigator = TrackingTheDoor();
            Choose(navigator, "chair");
            return navigator;
        }

        /// <summary>The player stands so far south of the door, which is thirty meters north of the start.</summary>
        private void StandFromTheDoor(float meters)
        {
            _player = new NavPlayerState(0f, 30f - meters, 0f, 0f, 1f);
        }

        /// <summary>What was spoken after a point in the test, as plain lines.</summary>
        private string[] SpokenSince(int count) => _reader.Announced.Skip(count).Select(line => line.Text).ToArray();

        // ---- the key -------------------------------------------------------------------------------

        [Fact]
        public void TheKeyTracksTheChosenTarget_AndSaysSoByItsBareName()
        {
            MissionNavigator navigator = Choosing("guard");
            Assert.Null(navigator.TrackedId);

            navigator.ToggleTracking();

            Assert.Equal("guard", navigator.TrackedId);
            Assert.Equal("Tracking Prison Guard.", LastSpoken); // no status: this is guidance, not choosing
            Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Last().Priority);
        }

        [Fact]
        public void WithTheBeaconOff_ItSaysThatToo()
        {
            MissionNavigator navigator = Choosing("door");

            navigator.ToggleTracking(beaconOn: false);

            Assert.Equal("door", navigator.TrackedId);
            Assert.Equal("Tracking Tavern, door. The path beacon is off.", LastSpoken);
        }

        [Theory]
        [InlineData(false)] // nothing was ever chosen
        [InlineData(true)]  // what was chosen has left the scene
        public void WithNothingToTrack_ItAsksForAChoice_AndTracksNothing(bool theChoiceLeftTheScene)
        {
            MissionNavigator navigator;
            if (theChoiceLeftTheScene)
            {
                navigator = Choosing("chair");
                _source.Targets.RemoveAll(target => target.Id == "chair");
            }
            else
            {
                AddADoorAChairAndAGuard();
                navigator = CreateNavigator();
            }

            navigator.ToggleTracking();

            Assert.Null(navigator.TrackedId);
            Assert.Equal("Choose a target with the brackets first.", LastSpoken);
        }

        /// <summary>Round 153: with nothing chosen, tracking names the player's keys for choosing.</summary>
        [Fact]
        public void TrackingWithNothingChosen_NamesThePlayersKeysForChoosing()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.With(SceneActions.NextTarget.Slots[0], Key.F10));
            AddADoorAChairAndAGuard();
            MissionNavigator navigator = CreateNavigator(keys);

            navigator.ToggleTracking();

            Assert.Null(navigator.TrackedId);
            Assert.Equal("Choose a target first. Next target: F10. Previous target: left bracket.", LastSpoken);
        }

        [Fact]
        public void TheKeyOnTheTrackedTargetStopsTracking()
        {
            MissionNavigator navigator = TrackingTheDoor();

            navigator.ToggleTracking();

            Assert.Null(navigator.TrackedId);
            Assert.Equal("Tracking stopped.", LastSpoken);
            Assert.False(navigator.TryReadCourse(out _));
        }

        [Fact]
        public void TheKeyOnAnotherTargetMovesTheTrackingThere()
        {
            MissionNavigator navigator = TrackingTheDoorWithTheBracketsOnTheChair();

            navigator.ToggleTracking();

            Assert.Equal("chair", navigator.TrackedId);
            Assert.Equal("Tracking Chair.", LastSpoken);
        }

        // ---- the course: to the tracked target, and to nothing else ----------------------------------

        [Fact]
        public void AChoiceAloneHasNoCourse_TheBeaconDoesNotFollowTheBrackets()
        {
            MissionNavigator navigator = Choosing("door");

            Assert.False(navigator.TryReadCourse(out _));
        }

        [Fact]
        public void TheCourseStaysWithTheTrackedTarget_WhateverTheBracketsChooseAfterwards()
        {
            MissionNavigator navigator = TrackingTheDoorWithTheBracketsOnTheChair();
            navigator.CycleCategoryNext();
            navigator.CycleNext();
            Assert.Equal("guard", navigator.SelectedId);

            Assert.True(navigator.TryReadCourse(out NavCourse course));
            Assert.Equal("door", course.TargetId);
            Assert.Equal((0f, 30f), (course.X, course.Y));
        }

        [Fact]
        public void ATrackedTargetOutOfTheListsRangeHasNoCourse_AndHasOneAgainWhenItIsBack()
        {
            MissionNavigator navigator = Choosing("guard");
            navigator.ToggleTracking();
            NavTarget guard = _source.Targets.Single(target => target.Id == "guard");

            _source.Targets.Remove(guard); // walked out of the range the list covers
            Assert.False(navigator.TryReadCourse(out _));
            Assert.Equal("guard", navigator.TrackedId);

            _source.Targets.Add(guard);
            Assert.True(navigator.TryReadCourse(out NavCourse course));
            Assert.Equal("guard", course.TargetId);
        }

        // ---- reached -------------------------------------------------------------------------------

        [Theory]
        [InlineData(true)]  // the brackets are on something else by then
        [InlineData(false)] // tracked and chosen are one target
        public void ReachedIsSaidForTheTrackedTarget_Once_WhereverTheBracketsAre(bool bracketsElsewhere)
        {
            MissionNavigator navigator = bracketsElsewhere ? TrackingTheDoorWithTheBracketsOnTheChair() : TrackingTheDoor();
            int spoken = _reader.Announced.Count;

            StandFromTheDoor(meters: 1);
            navigator.Tick();
            navigator.Tick();

            Assert.Equal(new[] { "Reached Tavern, door." }, SpokenSince(spoken));
            Assert.True(navigator.TryReadCourse(out NavCourse course));
            Assert.True(course.Arrived);
        }

        [Fact]
        public void ArrivedHoldsForTheTrackedTargetUntilReachedIsArmedAgain_WithTheBracketsElsewhere()
        {
            MissionNavigator navigator = TrackingTheDoorWithTheBracketsOnTheChair();
            StandFromTheDoor(meters: 1);
            navigator.Tick();

            // Three meters away again: not armed yet, the beacon stays silent.
            StandFromTheDoor(meters: 3);
            navigator.Tick();
            Assert.True(navigator.TryReadCourse(out NavCourse steppedBack));
            Assert.True(steppedBack.Arrived);

            StandFromTheDoor(meters: 10);
            navigator.Tick();
            Assert.True(navigator.TryReadCourse(out NavCourse walkedAway));
            Assert.False(walkedAway.Arrived);

            // And back at the door, it is said again.
            int spoken = _reader.Announced.Count;
            StandFromTheDoor(meters: 1);
            navigator.Tick();
            Assert.Equal(new[] { "Reached Tavern, door." }, SpokenSince(spoken));
        }

        [Fact]
        public void TrackingATargetThePlayerStandsAt_SaysReachedOnceAndNotAgainForTheSameStanding()
        {
            MissionNavigator navigator = Choosing("door");
            StandFromTheDoor(meters: 1);
            navigator.Tick();
            Assert.Equal("Reached Tavern, door.", LastSpoken);

            navigator.ToggleTracking();
            int spoken = _reader.Announced.Count;
            navigator.Tick();
            Choose(navigator, "chair");
            navigator.Tick();
            navigator.Tick();

            Assert.DoesNotContain(SpokenSince(spoken), line => line.StartsWith("Reached"));
        }

        [Fact]
        public void SwitchingCategoryAwayFromAReachedTrackedTarget_DoesNotSayReachedASecondTime()
        {
            MissionNavigator navigator = TrackingTheDoor();
            StandFromTheDoor(meters: 1);
            navigator.Tick();
            Assert.Equal("Reached Tavern, door.", LastSpoken);

            // On to the people, with no tick in between: the choice is dropped, the tracking is not.
            navigator.CycleCategoryNext();
            Assert.Null(navigator.SelectedId);
            int spoken = _reader.Announced.Count;
            navigator.Tick();
            navigator.Tick();

            Assert.Equal(spoken, _reader.Announced.Count);
            Assert.True(navigator.TryReadCourse(out NavCourse course));
            Assert.True(course.Arrived);
        }

        // ---- back to the tracked target ---------------------------------------------------------------

        [Fact]
        public void TheSecondKeyChoosesTheTrackedTargetAgain_AndReadsItsLine()
        {
            MissionNavigator navigator = TrackingTheDoor();
            navigator.CycleCategoryNext();
            navigator.CycleNext();
            Assert.Equal("guard", navigator.SelectedId);

            navigator.SelectTracked();

            Assert.Equal("door", navigator.SelectedId);
            Assert.Equal("Tavern, door, straight ahead, 30 meters, 2 of 2.", LastSpoken);

            // The brackets carry on from there, in the tracked target's own category.
            navigator.CyclePrevious();
            Assert.Equal("chair", navigator.SelectedId);
        }

        [Fact]
        public void ComingBackToAReachedTrackedTarget_DoesNotSayReachedASecondTime()
        {
            MissionNavigator navigator = TrackingTheDoorWithTheBracketsOnTheChair();
            StandFromTheDoor(meters: 1);
            navigator.Tick(); // "Reached Tavern, door.", for the tracked target

            navigator.SelectTracked();
            int spoken = _reader.Announced.Count;
            navigator.Tick();

            Assert.Equal(spoken, _reader.Announced.Count);
        }

        [Fact]
        public void TheSecondKeyWithNothingTracked_SaysSo()
        {
            MissionNavigator navigator = Choosing("chair");

            navigator.SelectTracked();

            Assert.Equal("Nothing is tracked.", LastSpoken);
            Assert.Equal("chair", navigator.SelectedId);
        }

        [Fact]
        public void TheSecondKeyWhenTheTrackedTargetIsOutOfRange_SaysSo_AndKeepsTracking()
        {
            MissionNavigator navigator = TrackingTheDoorWithTheBracketsOnTheChair();
            _source.Targets.RemoveAll(target => target.Id == "door");

            navigator.SelectTracked();

            Assert.Equal("The tracked target is out of range.", LastSpoken);
            Assert.Equal("door", navigator.TrackedId);
            Assert.Equal("chair", navigator.SelectedId);
        }
    }
}
