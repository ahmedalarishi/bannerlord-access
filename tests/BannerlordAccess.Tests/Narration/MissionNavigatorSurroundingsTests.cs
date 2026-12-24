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
    /// everything the bracket lists hold, or one category of it, as it stands now. Until
    /// round 121 the sweep followed the category the brackets step through; by the
    /// owner's word it has nothing to do with it now, and leaves it alone. One thing is
    /// found again by its identity at the moment its sound is due.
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

        /// <summary>The scene with its door, its gate and its two people, and a first look at all of it.</summary>
        private MissionNavigator AfterALook()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            Assert.True(navigator.TryReadSurroundings(null, out _));
            _places.Collected = 0;
            _people.Collected = 0;
            return navigator;
        }

        private void AddALooter()
        {
            _people.Targets.Add(new NavTarget("looter", "Looter", 0f, 40f, 0f, NavTargetCategories.Hostile));
        }

        [Fact]
        public void EverythingAroundIsEveryBracketListTogether_NearestFirst_WithThePoseItWasReadWith()
        {
            AddADoorAGateAndTwoPeople();
            AddALooter();
            _player = new NavPlayerState(1f, 2f, 3f, facingX: 0f, facingY: 1f, headingX: 1f, headingY: 0f);
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSurroundings(null, out NavSurroundings surroundings));

            Assert.Equal(new[] { "guard", "gate", "townsman", "door", "looter" }, surroundings.Things.Select(thing => thing.Id));
            Assert.Equal(1f, surroundings.Player.X);
            Assert.Equal(2f, surroundings.Player.Y);
            Assert.Equal(3f, surroundings.Player.Z);
            Assert.Equal(1f, surroundings.Player.HeadingX);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void OneCategoryIsThatCategorysThingsOnly()
        {
            AddADoorAGateAndTwoPeople();
            AddALooter();
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSurroundings(NavTargetCategories.Hostile, out NavSurroundings surroundings));

            Assert.Equal(new[] { "looter" }, surroundings.Things.Select(thing => thing.Id));
            Assert.Empty(_reader.Announced);
        }

        /// <summary>Round 167: an enemy who stands in a list of their own is an enemy to the sweep of enemies all the same.</summary>
        [Fact]
        public void OneKindIsEverybodyOfThatKind_WhateverListTheyStandIn()
        {
            AddALooter();
            _people.Targets.Add(new NavTarget("master", "Master", 0f, 5f, 0f, "Masters", kind: NavTargetCategories.Hostile));
            _people.Targets.Add(new NavTarget("friend", "Master", 0f, 6f, 0f, "Masters", kind: NavTargetCategories.Friendly));
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSurroundings(NavTargetCategories.Hostile, out NavSurroundings surroundings));

            Assert.Equal(new[] { "master", "looter" }, surroundings.Things.Select(thing => thing.Id));
        }

        [Fact]
        public void ACategoryWithNothingInIt_IsAnAnswerToo_AndIsTheSweepsToSay()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();

            Assert.True(navigator.TryReadSurroundings(NavTargetCategories.Hostile, out NavSurroundings surroundings));

            Assert.Empty(surroundings.Things);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void TheCategoryTheBracketsStepThrough_DoesNotCount()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleCategoryNext(); // to the people

            Assert.True(navigator.TryReadSurroundings(null, out NavSurroundings surroundings));

            Assert.Equal(4, surroundings.Things.Count);
        }

        [Fact]
        public void AndALookLeavesThatCategoryAsItIs()
        {
            AddADoorAGateAndTwoPeople();
            AddALooter();
            MissionNavigator navigator = CreateNavigator();
            navigator.CycleCategoryNext(); // from the enemies, which lead, to the places

            navigator.TryReadSurroundings(null, out _);
            navigator.TryReadSurroundings(NavTargetCategories.Hostile, out _);
            navigator.CycleNext();

            Assert.Equal("gate", navigator.SelectedId);
        }

        [Fact]
        public void ALookBeforeAnyBracketKey_SettlesNoCategory()
        {
            AddADoorAGateAndTwoPeople();
            MissionNavigator navigator = CreateNavigator();
            navigator.TryReadSurroundings(null, out _);

            AddALooter(); // an enemy comes near: the first bracket press still lands on them
            navigator.CycleNext();

            Assert.Equal("looter", navigator.SelectedId);
        }

        [Fact]
        public void ItChoosesNothing_AndTracksNothing()
        {
            MissionNavigator navigator = AfterALook();

            Assert.Null(navigator.SelectedId);
            Assert.Null(navigator.TrackedId);
        }

        [Fact]
        public void ItLeavesAChoiceAsItIs()
        {
            MissionNavigator navigator = WithTheDoorChosen();
            Assert.Equal("door", navigator.SelectedId);

            navigator.TryReadSurroundings(null, out _);

            Assert.Equal("door", navigator.SelectedId);
        }

        [Fact]
        public void WithNothingInTheScene_ItSaysSo_AsTheBracketsDo()
        {
            MissionNavigator navigator = CreateNavigator();

            Assert.False(navigator.TryReadSurroundings(null, out _));

            Assert.Equal("No navigation targets.", _reader.Announced.Single().Text);
        }

        [Fact]
        public void WithoutAPlayerToHearFor_ItSaysNavigationIsUnavailable()
        {
            AddADoorAGateAndTwoPeople();
            _player = null;
            MissionNavigator navigator = CreateNavigator();

            Assert.False(navigator.TryReadSurroundings(null, out _));
            Assert.False(navigator.TryReadSurroundings(NavTargetCategories.Hostile, out _));

            Assert.Equal(new[] { "Navigation unavailable.", "Navigation unavailable." }, _reader.Announced.Select(said => said.Text));
        }

        // ---- one thing, found again ----------------------------------------------------------------

        [Fact]
        public void OneThingIsFoundAgainByItsIdentity_AsItStandsNow_WithThePoseNow()
        {
            MissionNavigator navigator = AfterALook();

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
        public void AThingThatHasLeftTheScene_IsNotFound_AndNothingIsSaid_AndNoOtherSourceIsAsked()
        {
            // In a battle people leave while a sweep plays. Each of them costs their own
            // source a look, not every source.
            MissionNavigator navigator = AfterALook();
            _people.Targets.RemoveAll(target => target.Id == "guard");

            Assert.False(navigator.TryReadThing("guard", out _, out _));

            Assert.Empty(_reader.Announced);
            Assert.Equal(0, _places.Collected);
            Assert.Equal(1, _people.Collected);
        }

        [Fact]
        public void AThingThatWasNeverInALook_IsNotFound()
        {
            MissionNavigator navigator = AfterALook();
            AddALooter();

            Assert.False(navigator.TryReadThing("looter", out _, out _));
            Assert.Equal(0, _places.Collected + _people.Collected);
        }

        [Fact]
        public void WithoutAPlayer_NoThingIsFound_AndNoSourceIsAsked()
        {
            MissionNavigator navigator = AfterALook();
            _player = null;

            Assert.False(navigator.TryReadThing("guard", out _, out _));

            Assert.Equal(0, _places.Collected + _people.Collected);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void FindingAThingAgain_AsksTheSourceThatHadItInTheLook_AndNoOther()
        {
            // A sweep finds each of its twelve things again within two or three seconds,
            // and they come mixed: a person, a door, a person. Some sources go through the
            // whole scene for a look. So each thing costs one source a look.
            MissionNavigator navigator = AfterALook();

            Assert.True(navigator.TryReadThing("townsman", out _, out _));
            Assert.True(navigator.TryReadThing("door", out _, out _));
            Assert.True(navigator.TryReadThing("guard", out _, out _));

            Assert.Equal(1, _places.Collected);
            Assert.Equal(2, _people.Collected);
        }

        [Fact]
        public void FindingThingsForASweep_DoesNotDisturbWhereTheTrackedTargetIsLookedFor()
        {
            MissionNavigator navigator = WithTheDoorChosen();
            navigator.ToggleTracking(); // the door, which the first source has
            navigator.TryReadCourse(out _);
            navigator.TryReadSurroundings(null, out _);
            navigator.TryReadThing("guard", out _, out _);
            int people = _people.Collected;

            Assert.True(navigator.TryReadCourse(out NavCourse course));

            Assert.Equal("door", course.TargetId);
            Assert.Equal(people, _people.Collected); // the door was found where it was last time
        }
    }
}
