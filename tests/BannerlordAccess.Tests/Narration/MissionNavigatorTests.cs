using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class MissionNavigatorTests
    {
        private sealed class FakeTargetSource : IMissionNavTargetSource
        {
            public readonly List<NavTarget> Targets = new List<NavTarget>();

            public void Collect(List<NavTarget> into) => into.AddRange(Targets);
        }

        private sealed class ThrowingTargetSource : IMissionNavTargetSource
        {
            public void Collect(List<NavTarget> into) => throw new System.InvalidOperationException("boom");
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeTargetSource _source = new FakeTargetSource();
        private readonly List<(float X, float Y, float Pitch)> _appliedFacings =
            new List<(float, float, float)>();
        private NavPlayerState? _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f);
        private readonly List<(float X, float Y)> _mountTurns = new List<(float, float)>();
        private bool _mounted;

        private MissionNavigator CreateNavigator(params IMissionNavTargetSource[] extraSources)
        {
            var sources = new List<IMissionNavTargetSource> { _source };
            sources.AddRange(extraSources);
            return new MissionNavigator(
                _reader,
                () => _player,
                sources,
                new LogService(_logSink),
                (x, y, pitch) => _appliedFacings.Add((x, y, pitch)),
                steerMount: (x, y) =>
                {
                    if (_mounted)
                    {
                        _mountTurns.Add((x, y));
                    }

                    return _mounted;
                });
        }

        private void AddThreeTargets()
        {
            // Player at origin facing north: far (50m north), near (10m north), mid (30m east).
            _source.Targets.Add(new NavTarget("far", "Mounted training", 0f, 50f, 0f));
            _source.Targets.Add(new NavTarget("near", "Bow training", 0f, 10f, 0f));
            _source.Targets.Add(new NavTarget("mid", "Melee training", 30f, 0f, 0f));
        }

        [Fact]
        public void SelectedTargetIsTheLiveSelection_OrNullWithoutOne()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            Assert.Null(navigator.SelectedTarget);

            navigator.CycleNext();
            Assert.Equal("near", navigator.SelectedTarget?.Id);

            _source.Targets.RemoveAll(t => t.Id == "near"); // the selection vanished from the scene
            Assert.Null(navigator.SelectedTarget);
        }

        /// <summary>A source that makes its targets afresh on every query, as the game's sources do.</summary>
        private sealed class FreshTargetSource : IMissionNavTargetSource
        {
            private readonly System.Func<IEnumerable<NavTarget>> _make;

            public FreshTargetSource(System.Func<IEnumerable<NavTarget>> make)
            {
                _make = make;
            }

            public void Collect(List<NavTarget> into) => into.AddRange(_make());
        }

        /// <summary>
        /// Three people whose status counts how often it is read: a person's is reflection
        /// work in the game. The navigator that sees them, and the counts.
        /// </summary>
        private MissionNavigator WithPeopleWhoseStatusReadsAreCounted(out Dictionary<string, int> reads)
        {
            var counts = new Dictionary<string, int> { ["near"] = 0, ["mid"] = 0, ["far"] = 0 };
            reads = counts;
            return CreateNavigator(new FreshTargetSource(() => new[]
            {
                new NavTarget("near", "Townsman", 0f, 10f, 0f, NavTargetCategories.Neutral,
                    readStatus: () => { counts["near"]++; return "walking"; }),
                new NavTarget("mid", "Guard", 20f, 0f, 0f, NavTargetCategories.Neutral,
                    readStatus: () => { counts["mid"]++; return "standing guard"; }),
                new NavTarget("far", "Trader", 0f, 40f, 0f, NavTargetCategories.Neutral,
                    readStatus: () => { counts["far"]++; return null; }),
            }));
        }

        [Fact]
        public void TheSelectionLineReadsTheStatusOfTheOneItSpeaks_AndNobodyElses()
        {
            // A bracket press speaks one line: it reads what that one person is doing, not
            // what everyone in range is doing (round 109).
            MissionNavigator navigator = WithPeopleWhoseStatusReadsAreCounted(out Dictionary<string, int> reads);

            navigator.CycleNext();

            Assert.Equal("Townsman, walking, straight ahead, 10 meters, 1 of 3.", _reader.Announced.Last().Text);
            Assert.Equal(1, reads["near"]);
            Assert.Equal(0, reads["mid"]);
            Assert.Equal(0, reads["far"]);

            navigator.CycleNext();
            Assert.StartsWith("Guard, standing guard, right,", _reader.Announced.Last().Text);
            Assert.Equal(1, reads["mid"]);
            Assert.Equal(0, reads["far"]);
        }

        [Fact]
        public void TheArrivalCheckAndTheGuidanceKeysReadNobodysStatus()
        {
            MissionNavigator navigator = WithPeopleWhoseStatusReadsAreCounted(out Dictionary<string, int> reads);
            navigator.CycleNext();
            int afterChoosing = reads.Values.Sum();
            Assert.Equal(1, afterChoosing);

            for (int i = 0; i < 10; i++)
            {
                navigator.Tick(); // the arrival check, twice a second in the game
            }

            navigator.TurnToPath();
            navigator.TurnToTarget();
            _ = navigator.SelectedTarget;
            _ = navigator.HasTargets;
            navigator.CycleCategoryNext();

            Assert.Equal(afterChoosing, reads.Values.Sum());
        }

        [Fact]
        public void AStatusIsReadWhenItIsFirstAskedFor_AndOnceForThatTarget()
        {
            int reads = 0;
            var person = new NavTarget("t", "Townsman", 0f, 10f, 0f, NavTargetCategories.Neutral,
                readStatus: () => { reads++; return "walking"; });
            Assert.Equal(0, reads);

            Assert.Equal("walking", person.Status);
            Assert.Equal("Townsman, walking", person.DisplayName);
            Assert.Equal("walking", person.Status);

            Assert.Equal(1, reads);
        }

        [Fact]
        public void AStatusGivenOutrightIsThatStatus_AndNoStatusIsNone()
        {
            Assert.Equal("fleeing", new NavTarget("a", "Looter", 0f, 1f, 0f, status: "fleeing").Status);
            Assert.Null(new NavTarget("b", "Door", 0f, 1f, 0f).Status);
            Assert.Equal("Door", new NavTarget("b", "Door", 0f, 1f, 0f).DisplayName);
        }

        [Fact]
        public void AStatusRidesTheSelectionLine_NeverTheWalkingGuidance()
        {
            _source.Targets.Add(new NavTarget("t", "Townsman", 0f, 10f, 0f, NavTargetCategories.Neutral, status: "walking"));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Townsman, walking, straight ahead, 10 meters, 1 of 1.", _reader.Announced.Last().Text);

            navigator.TurnToPath();
            Assert.Equal("Facing Townsman, 10 meters.", _reader.Announced.Last().Text);
            navigator.TurnToTarget();
            Assert.Equal("Facing Townsman, 10 meters.", _reader.Announced.Last().Text);

            _player = new NavPlayerState(0f, 9f, 0f, 0f, 1f);
            navigator.Tick();
            Assert.Equal("Reached Townsman.", _reader.Announced.Last().Text);

            navigator.AnnounceCurrent();
            Assert.Equal("Townsman, walking, straight ahead, 1 meter, 1 of 1.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void FirstCycleSelectsNearestTarget()
        {
            AddThreeTargets();
            CreateNavigator().CycleNext();

            var announcement = Assert.Single(_reader.Announced);
            Assert.Equal("Bow training, straight ahead, 10 meters, 1 of 3.", announcement.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, announcement.Priority);
        }

        [Fact]
        public void CycleNextWalksNearestFirstOrderAndWraps()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleNext();
            navigator.CycleNext();
            navigator.CycleNext(); // wraps back to the nearest

            Assert.Equal(4, _reader.Announced.Count);
            Assert.StartsWith("Bow training", _reader.Announced[0].Text);
            Assert.StartsWith("Melee training", _reader.Announced[1].Text);
            Assert.Equal("Melee training, right, 90 degrees, 30 meters, 2 of 3.", _reader.Announced[1].Text);
            Assert.StartsWith("Mounted training", _reader.Announced[2].Text);
            Assert.StartsWith("Bow training", _reader.Announced[3].Text);
        }

        [Fact]
        public void CyclePreviousFromFreshStateSelectsNearestThenWrapsBackward()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CyclePrevious();
            navigator.CyclePrevious(); // wraps to the farthest

            Assert.StartsWith("Bow training", _reader.Announced[0].Text);
            Assert.StartsWith("Mounted training", _reader.Announced[1].Text);
            Assert.EndsWith("3 of 3.", _reader.Announced[1].Text);
        }

        [Fact]
        public void AnnounceCurrentReReadsLiveData()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext(); // selects "near" at 10m

            _source.Targets.RemoveAll(t => t.Id == "near");
            _source.Targets.Add(new NavTarget("near", "Bow training", 0f, 20f, 0f));
            navigator.AnnounceCurrent();

            Assert.Equal("Bow training, straight ahead, 20 meters, 1 of 3.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void SelectionSurvivesReorderingByIdentity()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext(); // selects "near"

            // Player moves far north-east; "near" is now the farthest target.
            _player = new NavPlayerState(40f, 40f, 0f, 0f, 1f);
            navigator.AnnounceCurrent();

            string text = _reader.Announced.Last().Text;
            Assert.StartsWith("Bow training", text);
            Assert.EndsWith("3 of 3.", text);
        }

        [Fact]
        public void VanishedSelectionFallsBackToNearest()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext(); // selects "near"

            _source.Targets.RemoveAll(t => t.Id == "near");
            navigator.AnnounceCurrent();

            string text = _reader.Announced.Last().Text;
            Assert.StartsWith("Melee training", text);
            Assert.EndsWith("1 of 2.", text);
        }

        [Fact]
        public void NoTargetsAnnouncedHonestly()
        {
            CreateNavigator().CycleNext();
            Assert.Equal("No navigation targets.", Assert.Single(_reader.Announced).Text);
        }

        [Fact]
        public void MissingPlayerStateAnnouncedHonestly()
        {
            AddThreeTargets();
            _player = null;
            CreateNavigator().CycleNext();
            Assert.Equal("Navigation unavailable.", Assert.Single(_reader.Announced).Text);
        }

        [Fact]
        public void ThrowingSourceIsContainedAndLogged()
        {
            AddThreeTargets();
            CreateNavigator(new ThrowingTargetSource()).CycleNext();

            Assert.StartsWith("Bow training", Assert.Single(_reader.Announced).Text);
            Assert.Contains(_logSink.Entries, e => e.Level == LogLevel.Error);
        }

        [Fact]
        public void ArrivalAnnouncedOnceWithinRadius()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext(); // selects "near" at (0, 10)

            _player = new NavPlayerState(0f, 9f, 0f, 0f, 1f); // 1m away
            navigator.Tick();
            navigator.Tick();

            var arrivals = _reader.Announced.Where(a => a.Text == "Reached Bow training.").ToList();
            var arrival = Assert.Single(arrivals);
            Assert.Equal(AnnouncementPriority.Normal, arrival.Priority);
        }

        [Fact]
        public void ArrivalRearmsAfterLeavingHysteresisRadius()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext();

            _player = new NavPlayerState(0f, 9f, 0f, 0f, 1f);
            navigator.Tick(); // reached
            _player = new NavPlayerState(0f, 3f, 0f, 0f, 1f); // 7m away, beyond hysteresis
            navigator.Tick();
            _player = new NavPlayerState(0f, 9.5f, 0f, 0f, 1f);
            navigator.Tick(); // reached again

            Assert.Equal(2, _reader.Announced.Count(a => a.Text == "Reached Bow training."));
        }

        /// <summary>
        /// Round 97, from the field: "Reached Rouncey." at 1.8 meters, and F did nothing,
        /// because the game mounts only within 1.75 meters of a horse's middle. Where a
        /// target carries the game's own verdict, that verdict is the arrival.
        /// </summary>
        [Fact]
        public void ATargetWithTheGamesOwnReach_IsReachedWhenTheGameSaysSo_NotAtTwoMeters()
        {
            _source.Targets.Add(new NavTarget("agent:7", "Rouncey", 0f, 1.8f, 0f, NavTargetCategories.Mounts, inReach: false));
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.Tick();
            Assert.DoesNotContain(_reader.Announced, a => a.Text == "Reached Rouncey.");

            _source.Targets[0] = new NavTarget("agent:7", "Rouncey", 0f, 0.6f, 0f, NavTargetCategories.Mounts, inReach: true);
            navigator.Tick();
            navigator.Tick();

            Assert.Single(_reader.Announced, a => a.Text == "Reached Rouncey.");
        }

        [Fact]
        public void TheGamesReachDecidesBeyondTwoMetersToo()
        {
            _source.Targets.Add(new NavTarget("agent:7", "Rouncey", 0f, 2.6f, 0f, NavTargetCategories.Mounts, inReach: true));
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.Tick();

            Assert.Equal("Reached Rouncey.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void AReachTargetRearmsOnceItIsOutOfReachAndFarEnough()
        {
            _source.Targets.Add(new NavTarget("agent:7", "Rouncey", 0f, 1f, 0f, NavTargetCategories.Mounts, inReach: true));
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.Tick(); // reached

            // Stepping back a little is not leaving: no second arrival on the way back in.
            _source.Targets[0] = new NavTarget("agent:7", "Rouncey", 0f, 2.5f, 0f, NavTargetCategories.Mounts, inReach: false);
            navigator.Tick();
            _source.Targets[0] = new NavTarget("agent:7", "Rouncey", 0f, 1f, 0f, NavTargetCategories.Mounts, inReach: true);
            navigator.Tick();
            Assert.Single(_reader.Announced, a => a.Text == "Reached Rouncey.");

            _source.Targets[0] = new NavTarget("agent:7", "Rouncey", 0f, 6f, 0f, NavTargetCategories.Mounts, inReach: false);
            navigator.Tick();
            _source.Targets[0] = new NavTarget("agent:7", "Rouncey", 0f, 1f, 0f, NavTargetCategories.Mounts, inReach: true);
            navigator.Tick();
            Assert.Equal(2, _reader.Announced.Count(a => a.Text == "Reached Rouncey."));
        }

        /// <summary>
        /// A horse is walked to at its side, and faced at its body: the place to stand and
        /// the thing to look at are two points.
        /// </summary>
        [Fact]
        public void TurnAssistFacesTheThingItself_WhenThePlaceToStandIsBesideIt()
        {
            _player = new NavPlayerState(0f, 0f, 0f, 0f, 1f, eyeZ: 1.7f);
            _source.Targets.Add(new NavTarget(
                "agent:7", "Rouncey", 1f, 4f, 0f, NavTargetCategories.Mounts, facePoint: (0f, 4f, 1.15f)));
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TurnToTarget();

            var applied = Assert.Single(_appliedFacings);
            Assert.Equal(0f, applied.X, 3);
            Assert.Equal(1f, applied.Y, 3);
            Assert.Equal(System.Math.Atan2(1.15 - 1.7, 4.0), applied.Pitch, 3);
            Assert.Equal("Facing Rouncey, 4 meters.", _reader.Announced.Last().Text);
        }

        // Round 107 (the user's yes): the facing key turns to a person's chest, where it
        // turned to the ground under their feet. The line read while choosing says the
        // aim to that same point, so after the key the line has no aim left to correct.
        [Fact]
        public void APersonIsFacedAtTheChest_AndTheSelectionLineAimsThereToo()
        {
            _player = new NavPlayerState(0f, 0f, 0f, 0f, 1f, eyeZ: 1.7f, aimPitch: 0f);
            _source.Targets.Add(new NavTarget(
                "agent:3", "Looter", 0f, 10f, 0f, NavTargetCategories.Hostile, facePoint: (0f, 10f, 1.3f)));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Looter, straight ahead, 10 meters, aim 2 degrees down, 1 of 1.", _reader.Announced.Last().Text);

            navigator.TurnToTarget();
            var applied = Assert.Single(_appliedFacings);
            Assert.Equal(System.Math.Atan2(1.3 - 1.7, 10.0), applied.Pitch, 3);

            // The view now points at the chest: the line has nothing to add.
            _player = new NavPlayerState(0f, 0f, 0f, 0f, 1f, eyeZ: 1.7f, aimPitch: applied.Pitch);
            navigator.AnnounceCurrent();
            Assert.Equal("Looter, straight ahead, 10 meters, 1 of 1.", _reader.Announced.Last().Text);
        }

        // Round 107 (the user's ask): on horseback the path key also turns the horse, the
        // way a rider turns it. The navigator only says where to; whether there is a
        // horse to turn is the game side's answer.
        [Fact]
        public void OnHorseback_ThePathKeyAlsoTurnsTheHorse_AndSaysSo()
        {
            _mounted = true;
            _source.Targets.Add(new NavTarget("gate", "Gate", 10f, 0f, 0f));
            var navigator = CreateNavigator();

            navigator.TurnToPath();

            var turn = Assert.Single(_mountTurns);
            Assert.Equal(1f, turn.X, 3);
            Assert.Equal(0f, turn.Y, 3);
            Assert.Equal("Facing Gate, 10 meters. Turning your horse.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void OnFoot_ThePathKeyIsAsItWas()
        {
            _source.Targets.Add(new NavTarget("gate", "Gate", 10f, 0f, 0f));
            var navigator = CreateNavigator();

            navigator.TurnToPath();

            Assert.Empty(_mountTurns);
            Assert.Equal("Facing Gate, 10 meters.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TheFacingKeyNeverTurnsTheHorse_ItIsForLookingAndAiming()
        {
            _mounted = true;
            _source.Targets.Add(new NavTarget("gate", "Gate", 10f, 0f, 0f));
            var navigator = CreateNavigator();

            navigator.TurnToTarget();

            Assert.Empty(_mountTurns);
            Assert.Equal("Facing Gate, 10 meters.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void NoArrivalWithoutSelection()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            _player = new NavPlayerState(0f, 9.5f, 0f, 0f, 1f);
            navigator.Tick();
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void TurnAssistFacesSelectedTargetAndAnnounces()
        {
            AddThreeTargets();
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleNext(); // selects "mid" at (30, 0): due east

            navigator.TurnToTarget();

            var applied = Assert.Single(_appliedFacings);
            Assert.Equal(1f, applied.X, 3);
            Assert.Equal(0f, applied.Y, 3);
            Assert.Equal(0f, applied.Pitch, 3); // same height, no eye offset given
            Assert.Equal("Facing Melee training, 30 meters.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TurnAssistWithoutSelectionPicksNearest()
        {
            AddThreeTargets();
            CreateNavigator().TurnToTarget();

            var applied = Assert.Single(_appliedFacings);
            Assert.Equal(0f, applied.X, 3);
            Assert.Equal(1f, applied.Y, 3);
            Assert.Equal("Facing Bow training, 10 meters.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TurnAssistPitchesDownToAnItemBelowEyeLevel()
        {
            // Item on the ground 10 m ahead; the player's eyes are 1.7 m up.
            _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f, eyeZ: 1.7f);
            _source.Targets.Add(new NavTarget("sword", "Practice sword", 0f, 10f, 0f, NavTargetCategories.Items));

            CreateNavigator().TurnToTarget();

            var applied = Assert.Single(_appliedFacings);
            Assert.Equal((float)System.Math.Atan2(-1.7, 10.0), applied.Pitch, 3);
        }

        [Fact]
        public void TurnAssistPitchesUpToAnElevatedTarget()
        {
            _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f, eyeZ: 1.7f);
            _source.Targets.Add(new NavTarget("rampart", "Rampart", 0f, 10f, 5f));

            CreateNavigator().TurnToTarget();

            var applied = Assert.Single(_appliedFacings);
            Assert.Equal((float)System.Math.Atan2(3.3, 10.0), applied.Pitch, 3);
        }

        [Fact]
        public void TurnAssistWithNoTargetsAnnouncesHonestly()
        {
            CreateNavigator().TurnToTarget();
            Assert.Equal("No navigation targets.", Assert.Single(_reader.Announced).Text);
            Assert.Empty(_appliedFacings);
        }

        private void AddTwoItems()
        {
            _source.Targets.Add(new NavTarget("sword", "Practice sword", 0f, 5f, 0f, NavTargetCategories.Items));
            _source.Targets.Add(new NavTarget("bow1", "Hunting bow", 0f, 6f, 0f, NavTargetCategories.Items));
        }

        [Fact]
        public void CategoryCycleWalksFirstAppearanceOrderAndAnnouncesCounts()
        {
            AddThreeTargets();
            AddTwoItems();
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext();
            Assert.Equal("Items: 2 targets.", _reader.Announced.Last().Text);
            Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Last().Priority);

            navigator.CycleCategoryNext(); // wraps back to the first category
            Assert.Equal("Points of interest: 3 targets.", _reader.Announced.Last().Text);
        }

        // Round 77: chairs and benches (the board game's seat among them) get their own
        // category, ranked after points of interest and before items.
        [Fact]
        public void ObjectsRankBetweenPointsOfInterestAndItems()
        {
            AddThreeTargets();
            AddTwoItems();
            _source.Targets.Add(new NavTarget("chair", "Board game seat", 0f, 4f, 0f, NavTargetCategories.Objects));
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext();
            Assert.Equal("Objects: 1 target.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Items: 2 targets.", _reader.Announced.Last().Text);
        }

        // Round 105 (the user's ask): enemies get a category of their own, and it leads.
        // With anyone hostile near, the first bracket press lands on the nearest enemy,
        // whatever else the scene holds. The field log had "Characters: 220 targets." in
        // an arena, the fighters lost among the spectators.
        [Fact]
        public void HostileLeadsEveryOtherCategory()
        {
            AddThreeTargets();
            _source.Targets.Add(new NavTarget("quest", "Headman", 0f, 3f, 0f, NavTargetCategories.Quests));
            _source.Targets.Add(new NavTarget("agent:3", "Looter", 0f, 20f, 0f, NavTargetCategories.Hostile));
            _source.Targets.Add(new NavTarget("agent:5", "Looter", 0f, 8f, 0f, NavTargetCategories.Hostile, status: "mounted"));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Looter, mounted, straight ahead, 8 meters, 1 of 2.", _reader.Announced.Last().Text);

            navigator.CycleCategoryNext();
            Assert.Equal("Quest markers: 1 target.", _reader.Announced.Last().Text);
            navigator.CycleCategoryPrevious();
            Assert.Equal("Hostile: 2 targets.", _reader.Announced.Last().Text);
        }

        /// <summary>Round 167: the brackets go by the list that somebody stands in, and not by what they are to the player.</summary>
        [Fact]
        public void SomebodyWithAListOfTheirOwn_IsInThatListAlone()
        {
            _source.Targets.Add(new NavTarget("agent:3", "Looter", 0f, 20f, 0f, NavTargetCategories.Hostile));
            _source.Targets.Add(new NavTarget("agent:5", "Master", 0f, 8f, 0f, "Masters", kind: NavTargetCategories.Hostile));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Looter, straight ahead, 20 meters, 1 of 1.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Masters: 1 target.", _reader.Announced.Last().Text);
            navigator.CycleNext();
            Assert.Equal("Master, straight ahead, 8 meters, 1 of 1.", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 167: the trainers' list is there only where there are trainers, and then early:
        /// behind the enemies and the quest markers, which keep their places, and before the lists
        /// that every scene has.
        /// </summary>
        [Fact]
        public void TrainersComeBehindEnemiesAndQuests_AndBeforeAllOthers()
        {
            AddThreeTargets();
            _source.Targets.Add(new NavTarget("agent:4", "Townsman", 0f, 6f, 0f, NavTargetCategories.Neutral));
            _source.Targets.Add(new NavTarget("agent:7", "Ranged trainer", 0f, 9f, 0f, NavTargetCategories.Trainers, kind: NavTargetCategories.Friendly));
            _source.Targets.Add(new NavTarget("agent:8", "Melee trainer", 0f, 7f, 0f, NavTargetCategories.Trainers, kind: NavTargetCategories.Hostile));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Melee trainer, straight ahead, 7 meters, 1 of 2.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Points of interest: 3 targets.", _reader.Announced.Last().Text);

            _source.Targets.Add(new NavTarget("quest", "Headman", 0f, 3f, 0f, NavTargetCategories.Quests));
            _source.Targets.Add(new NavTarget("agent:3", "Looter", 0f, 20f, 0f, NavTargetCategories.Hostile));
            navigator.CycleCategoryPrevious();
            Assert.Equal("Trainers: 2 targets.", _reader.Announced.Last().Text);
            navigator.CycleCategoryPrevious();
            Assert.Equal("Quest markers: 1 target.", _reader.Announced.Last().Text);
            navigator.CycleCategoryPrevious();
            Assert.Equal("Hostile: 1 target.", _reader.Announced.Last().Text);
        }

        /// <summary>Whoever has no list of their own, and every thing, is of the kind that their list is.</summary>
        [Fact]
        public void WithoutAWordOnItsKind_ATargetIsOfTheKindOfItsList()
        {
            Assert.Equal(NavTargetCategories.Neutral, new NavTarget("agent:4", "Townsman", 0f, 6f, 0f, NavTargetCategories.Neutral).Kind);
            Assert.Equal(NavTargetCategories.PointsOfInterest, new NavTarget("door", "Tavern, door", 0f, 30f, 0f).Kind);
        }

        [Fact]
        public void WithNobodyHostileTheOrderIsAsBefore()
        {
            AddThreeTargets();
            _source.Targets.Add(new NavTarget("agent:4", "Townsman", 0f, 6f, 0f, NavTargetCategories.Neutral));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Bow training, straight ahead, 10 meters, 1 of 3.", _reader.Announced.Last().Text);
        }

        // Round 106: the people who are not enemies are two kinds, as the game has them:
        // friendly (on the player's side) and neutral (on no side). Friendly comes first.
        [Fact]
        public void FriendlyRanksBeforeNeutral_AndBothAfterItems()
        {
            AddTwoItems();
            _source.Targets.Add(new NavTarget("agent:4", "Townsman", 0f, 6f, 0f, NavTargetCategories.Neutral));
            _source.Targets.Add(new NavTarget("agent:6", "Gudra the Shieldmaiden", 0f, 9f, 0f, NavTargetCategories.Friendly, status: "following you"));
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext();
            Assert.Equal("Friendly: 1 target.", _reader.Announced.Last().Text);
            navigator.CycleNext();
            Assert.Equal("Gudra the Shieldmaiden, following you, straight ahead, 9 meters, 1 of 1.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Neutral: 1 target.", _reader.Announced.Last().Text);
        }

        // Round 95: riderless horses get their own category, after the people.
        [Fact]
        public void MountsRankAfterCharacters()
        {
            AddThreeTargets();
            _source.Targets.Add(new NavTarget("agent:4", "Townsman", 0f, 6f, 0f, NavTargetCategories.Neutral));
            _source.Targets.Add(new NavTarget("agent:9", "Sumpter Horse", 0f, 3f, 0f, NavTargetCategories.Mounts));
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext();
            Assert.Equal("Neutral: 1 target.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Mounts: 1 target.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void CategoryCyclePreviousWrapsBackward()
        {
            AddThreeTargets();
            AddTwoItems();
            var navigator = CreateNavigator();

            navigator.CycleCategoryPrevious(); // from the implicit first category, backward wraps
            Assert.Equal("Items: 2 targets.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TargetCyclingStaysInsideTheActiveCategory()
        {
            AddThreeTargets();
            _source.Targets.Add(new NavTarget("sword", "Practice sword", 0f, 5f, 0f, NavTargetCategories.Items));
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext(); // Items
            navigator.CycleNext();
            Assert.Equal("Practice sword, straight ahead, 5 meters, 1 of 1.", _reader.Announced.Last().Text);

            navigator.CycleNext(); // wraps within the single-item category
            Assert.Equal("Practice sword, straight ahead, 5 meters, 1 of 1.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void SwitchingCategoryResetsSelectionToNearest()
        {
            AddThreeTargets();
            AddTwoItems();
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleNext(); // second point of interest selected

            navigator.CycleCategoryNext(); // Items
            navigator.CycleNext();
            Assert.Equal("Practice sword, straight ahead, 5 meters, 1 of 2.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void SingularTargetCountReadsNaturally()
        {
            _source.Targets.Add(new NavTarget("sword", "Practice sword", 0f, 5f, 0f, NavTargetCategories.Items));
            CreateNavigator().CycleCategoryNext();
            Assert.Equal("Items: 1 target.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void CategoryCycleWithNoTargetsAnnouncesHonestly()
        {
            CreateNavigator().CycleCategoryNext();
            Assert.Equal("No navigation targets.", Assert.Single(_reader.Announced).Text);
        }

        [Fact]
        public void HasTargetsProbesLiveSourcesSilently()
        {
            var navigator = CreateNavigator();
            Assert.False(navigator.HasTargets);

            AddThreeTargets();
            Assert.True(navigator.HasTargets);

            _player = null;
            Assert.False(navigator.HasTargets);
            Assert.Empty(_reader.Announced); // probing never speaks
        }
    }
}
