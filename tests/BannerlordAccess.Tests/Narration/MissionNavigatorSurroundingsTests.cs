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
    /// What is around the player, for the sweep (round 111, step 3 of the sound engine):
    /// the things of the category the brackets step through, as they stand now. The
    /// sweep is that list made audible, so it reads the very list the brackets would,
    /// and settles the category the way a bracket key would. One thing is found again
    /// by its identity at the moment its sound is due.
    /// </summary>
    public class MissionNavigatorSurroundingsTests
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

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly CountingTargetSource _places = new CountingTargetSource();
        private readonly CountingTargetSource _people = new CountingTargetSource();
        private NavPlayerState? _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f);

        private MissionNavigator CreateNavigator()
        {
            return new MissionNavigator(
                _reader,
                () => _player,
                new IMissionNavTargetSource[] { _places, _people },
                new LogService(_logSink),
                (x, y, pitch) => { });
        }

        /// <summary>A door thirty meters north and a gate twelve meters east; a guard five meters away and a townsman twenty.</summary>
        private void AddADoorAGateAndTwoPeople()
        {
            _places.Targets.Add(new NavTarget("door", "Tavern, door", 0f, 30f, 0f));
            _places.Targets.Add(new NavTarget("gate", "Gate", 12f, 0f, 0f));
            _people.Targets.Add(new NavTarget("townsman", "Townsman", -20f, 0f, 0f, NavTargetCategories.Neutral));
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 4f, 3f, 0f, NavTargetCategories.Neutral, status: "standing guard"));
        }

        /// <summary>The scene with its door chosen: the bracket key pressed twice.</summary>
        private MissionNavigator WithTheDoorChosen()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleNext();
            return navigator;
        }

        [Fact]
        public void TheSurroundingsAreTheListTheBracketsStepThrough_NearestFirst_WithThePoseTheyWereReadWith()
        {
            AddADoorAGateAndTwoPeople();
            _player = new NavPlayerState(1f, 2f, 3f, facingX: 0f, facingY: 1f, headingX: 1f, headingY: 0f);
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSurroundings(out NavSurroundings surroundings));

            Assert.Equal(NavTargetCategories.PointsOfInterest, surroundings.Category);
            Assert.Equal(new[] { "gate", "door" }, surroundings.Things.Select(thing => thing.Id));
            Assert.Equal(1f, surroundings.Player.X);
            Assert.Equal(2f, surroundings.Player.Y);
            Assert.Equal(3f, surroundings.Player.Z);
            Assert.Equal(1f, surroundings.Player.HeadingX);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void AfterTheCategoryKey_TheyAreThatCategorysThings()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleCategoryNext();
            _reader.Announced.Clear();

            Assert.True(navigator.TryReadSurroundings(out NavSurroundings surroundings));

            Assert.Equal(NavTargetCategories.Neutral, surroundings.Category);
            Assert.Equal(new[] { "guard", "townsman" }, surroundings.Things.Select(thing => thing.Id));
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void WithAnyoneHostileNear_TheFirstLookIsAtThem()
        {
            AddADoorAGateAndTwoPeople();
            _people.Targets.Add(new NavTarget("looter", "Looter", 0f, 40f, 0f, NavTargetCategories.Hostile));
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSurroundings(out NavSurroundings surroundings);

            Assert.Equal(NavTargetCategories.Hostile, surroundings.Category);
            Assert.Equal(new[] { "looter" }, surroundings.Things.Select(thing => thing.Id));
        }

        [Fact]
        public void ALookBeforeAnyBracketKey_SettlesTheCategoryTheBracketsThenStepThrough()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSurroundings(out NavSurroundings surroundings);
            navigator.CycleNext();

            Assert.Equal("gate", navigator.SelectedId);
            Assert.Contains($"1 of {surroundings.Things.Count}", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ItChoosesNothing_AndTracksNothing()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();

            navigator.TryReadSurroundings(out _);

            Assert.Null(navigator.SelectedId);
            Assert.Null(navigator.TrackedId);
        }

        [Fact]
        public void ItLeavesAChoiceAsItIs()
        {
            MissionNavigator navigator = WithTheDoorChosen();
            Assert.Equal("door", navigator.SelectedId);

            navigator.TryReadSurroundings(out _);

            Assert.Equal("door", navigator.SelectedId);
        }

        [Fact]
        public void WithNothingInTheScene_ItSaysSo_AsTheBracketsDo()
        {
            MissionNavigator navigator = CreateNavigator();

            Assert.False(navigator.TryReadSurroundings(out _));

            Assert.Equal("No navigation targets.", _reader.Announced.Single().Text);
        }

        [Fact]
        public void WithoutAPlayerToHearFor_ItSaysNavigationIsUnavailable()
        {
            AddADoorAGateAndTwoPeople();
            _player = null;
            MissionNavigator navigator = CreateNavigator();

            Assert.False(navigator.TryReadSurroundings(out _));

            Assert.Equal("Navigation unavailable.", _reader.Announced.Single().Text);
        }

        // ---- one thing, found again ----------------------------------------------------------------

        [Fact]
        public void OneThingIsFoundAgainByItsIdentity_AsItStandsNow_WithThePoseNow()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadThing("guard", out NavPlayerState player, out NavTarget guard));
            Assert.Equal(4f, guard.X);
            Assert.Equal(0f, player.X);

            // The guard walks on and the player steps aside: the next look has both.
            _people.Targets.RemoveAll(target => target.Id == "guard");
            _people.Targets.Add(new NavTarget("guard", "Prison Guard", 9f, 3f, 0f, NavTargetCategories.Neutral));
            _player = new NavPlayerState(2f, 0f, 0f, facingX: 1f, facingY: 0f);

            Assert.True(navigator.TryReadThing("guard", out player, out guard));
            Assert.Equal(9f, guard.X);
            Assert.Equal(2f, player.X);
            Assert.Equal(1f, player.HeadingX);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void AThingThatHasLeftTheScene_IsNotFound_AndNothingIsSaid()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            _people.Targets.RemoveAll(target => target.Id == "guard");

            Assert.False(navigator.TryReadThing("guard", out _, out _));

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void WithoutAPlayer_NoThingIsFound_AndNoSourceIsAsked()
        {
            AddADoorAGateAndTwoPeople();
            _player = null;
            MissionNavigator navigator = CreateNavigator();

            Assert.False(navigator.TryReadThing("guard", out _, out _));

            Assert.Equal(0, _places.Collected + _people.Collected);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void FindingAThingAgain_AsksTheSourceThatHadItLast_AndNoOther()
        {
            // A sweep of twelve people finds each of them again within two or three
            // seconds. That must cost one source a look, not every source.
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            navigator.TryReadThing("guard", out _, out _);
            int places = _places.Collected, people = _people.Collected;

            navigator.TryReadThing("townsman", out _, out _);
            navigator.TryReadThing("guard", out _, out _);

            Assert.Equal(places, _places.Collected);
            Assert.Equal(people + 2, _people.Collected);
        }

        [Fact]
        public void FindingThingsForASweep_DoesNotDisturbWhereTheTrackedTargetIsLookedFor()
        {
            MissionNavigator navigator = WithTheDoorChosen();
            navigator.ToggleTracking(); // the door, which the first source has
            navigator.TryReadCourse(out _);
            navigator.TryReadThing("guard", out _, out _);
            int people = _people.Collected;

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal("door", course.TargetId);
            Assert.Equal(people, _people.Collected); // the door was found where it was last time
        }
    }
}
