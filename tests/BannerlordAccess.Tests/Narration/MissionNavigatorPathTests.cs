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
    /// Dynamic navigation (user design): announcements and the M snap follow the real
    /// walkable path from the game's navigation mesh — the next corner to walk toward —
    /// while the straight line to the target stays available on its own key. Reaching an
    /// announced corner speaks the next leg on its own; walking away from the path stays
    /// silent (guide, don't handhold — divergence is the player's right).
    /// </summary>
    public class MissionNavigatorPathTests
    {
        private sealed class FakeTargetSource : IMissionNavTargetSource
        {
            public readonly List<NavTarget> Targets = new List<NavTarget>();

            public void Collect(List<NavTarget> into) => into.AddRange(Targets);
        }

        private sealed class FakePathSource : IMissionPathSource
        {
            public Func<(float FromX, float FromY), IReadOnlyList<(float X, float Y)>?> Resolve =
                _ => null;

            public IReadOnlyList<(float X, float Y)>? GetPathCorners(
                float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
            {
                return Resolve((fromX, fromY));
            }
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeTargetSource _source = new FakeTargetSource();
        private readonly FakePathSource _paths = new FakePathSource();
        private readonly List<(float X, float Y, float Pitch)> _appliedFacings =
            new List<(float, float, float)>();
        private NavPlayerState? _player = new NavPlayerState(0f, 0f, 0f, facingX: 0f, facingY: 1f);

        private MissionNavigator CreateNavigator(Action<NavPlayerState, NavTarget>? measureWay = null)
        {
            return new MissionNavigator(
                _reader,
                () => _player,
                new IMissionNavTargetSource[] { _source },
                new LogService(new FakeLogSink()),
                (x, y, pitch) => _appliedFacings.Add((x, y, pitch)),
                _paths,
                measureWay: measureWay);
        }

        private void AddThreeTargets()
        {
            _source.Targets.Add(new NavTarget("far", "Mounted training", 0f, 50f, 0f));
            _source.Targets.Add(new NavTarget("near", "Bow training", 0f, 10f, 0f));
            _source.Targets.Add(new NavTarget("mid", "Melee training", 30f, 0f, 0f));
        }

        [Fact]
        public void SelectionWithACorneredPath_AnnouncesTheTurnAndThePathTotal()
        {
            AddThreeTargets();
            // A wall between player and target: the path goes east first.
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) };

            CreateNavigator().CycleNext();

            Assert.Equal(
                "Bow training, path: right, 90 degrees, 5 meters to the turn, 16 meters to go, 1 of 3.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void SelectionWithADirectPath_SoundsExactlyLikeBefore()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (0f, 10f) }; // one corner: the target itself

            CreateNavigator().CycleNext();

            Assert.Equal("Bow training, straight ahead, 10 meters, 1 of 3.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void SelectionWithNoPath_KeepsTheStraightLineAndSaysSo()
        {
            AddThreeTargets();
            _paths.Resolve = _ => null;

            CreateNavigator().CycleNext();

            Assert.Equal(
                "Bow training, straight ahead, 10 meters, 1 of 3. No walkable path found.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void TurnToPath_FacesTheNextCornerFlat_AndSpeaksTheDistances()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) };

            CreateNavigator().TurnToPath();

            var facing = Assert.Single(_appliedFacings);
            Assert.Equal(1f, facing.X, precision: 3); // due east, toward the corner
            Assert.Equal(0f, facing.Y, precision: 3);
            Assert.Equal(0f, facing.Pitch, precision: 3); // walking guidance stays level
            Assert.Equal(
                "On path to Bow training: 5 meters to the turn, 16 meters to go.",
                _reader.Announced.Last().Text);
        }

        [Theory]
        [InlineData("a bend")]
        [InlineData("no path")]
        [InlineData("a failure")]
        public void TurnToPath_HandsItsWayToTheMeasurement_OnceItHasSpoken(string paths)
        {
            AddThreeTargets();
            _paths.Resolve = _ => paths == "a failure" ? throw new InvalidOperationException("boom")
                : paths == "a bend" ? new[] { (5f, 0f), (0f, 10f) }
                : null;
            var measured = new List<string>();
            MissionNavigator navigator = CreateNavigator(
                (player, target) => measured.Add($"{target.Name} from {player.X} {player.Y}, after {_reader.Announced.Count} lines"));

            navigator.CycleNext();
            Assert.Empty(measured); // only the path key is measured

            navigator.TurnToPath();
            Assert.Equal(new[] { "Bow training from 0 0, after 2 lines" }, measured);
        }

        [Fact]
        public void TurnToPath_WithoutATarget_MeasuresNothing()
        {
            var measured = new List<string>();

            CreateNavigator((player, target) => measured.Add(target.Name)).TurnToPath();

            Assert.Empty(measured);
        }

        [Fact]
        public void TurnToPath_OnTheFinalLeg_FacesTheTargetAndSaysItIsAhead()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (0f, 10f) };

            CreateNavigator().TurnToPath();

            var facing = Assert.Single(_appliedFacings);
            Assert.Equal(0f, facing.X, precision: 3);
            Assert.Equal(1f, facing.Y, precision: 3); // due north, toward the target
            Assert.Equal("Bow training straight ahead, 10 meters.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TurnToPath_WithNoPath_FallsBackToTheTargetHonestly()
        {
            AddThreeTargets();
            _paths.Resolve = _ => null;

            CreateNavigator().TurnToPath();

            var facing = Assert.Single(_appliedFacings);
            Assert.Equal(0f, facing.X, precision: 3);
            Assert.Equal(1f, facing.Y, precision: 3);
            Assert.Equal(
                "No walkable path. Facing Bow training, 10 meters.",
                _reader.Announced.Last().Text);
        }

        // ---- riding (round 109): the words count from the horse, as the beacon does ---------------------

        /// <summary>A rider whose horse heads east while they look north: the two do not have to agree.</summary>
        private static NavPlayerState RiderHeadingEastLookingNorth(float x = 0f, float y = 0f, float eyeZ = float.NaN)
        {
            return new NavPlayerState(x, y, 0f, facingX: 0f, facingY: 1f, eyeZ: eyeZ, aimPitch: 0f, headingX: 1f, headingY: 0f);
        }

        [Fact]
        public void OnAHorse_TheSelectionLineCountsFromWhereTheHorseHeads()
        {
            // From the field (round 109): just mounted, the words said the path was
            // "left, 64 degrees", counted from where the rider looked, while the beacon,
            // counting from the horse, had it behind on the right. A rider steers the
            // horse, so both count from the horse now.
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (0f, 10f) }; // nothing in the way
            _player = RiderHeadingEastLookingNorth();

            CreateNavigator().CycleNext();

            // Ten meters north of a horse that heads east: on its left.
            Assert.Equal("Bow training, left, 90 degrees, 10 meters, 1 of 3.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void OnAHorse_ThePathLineCountsFromTheHorseToo()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) };
            _player = RiderHeadingEastLookingNorth();

            CreateNavigator().CycleNext();

            // The first stretch leads east: straight ahead of the horse.
            Assert.Equal(
                "Bow training, path: straight ahead, 5 meters to the turn, 16 meters to go, 1 of 3.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void OnAHorse_TheNextLegCountsFromTheHorseToo()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) };
            _player = RiderHeadingEastLookingNorth();
            var navigator = CreateNavigator();
            navigator.TurnToPath();

            // At the corner, still heading east: the last leg lies behind on the left.
            _player = RiderHeadingEastLookingNorth(x: 4.5f);
            _paths.Resolve = _ => new[] { (0f, 10f) };
            navigator.Tick();

            Assert.Equal("Next: Bow training, left, 114 degrees, 11 meters.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void OnAHorse_TheAimReadoutStaysWithTheRidersLook()
        {
            // How far to tilt the look is the rider's own: the horse has no part in it.
            _source.Targets.Add(new NavTarget(
                "guard", "Prison Guard", 0f, 3f, 0f, NavTargetCategories.Neutral, facePoint: (0f, 3f, 1.4f)));
            _paths.Resolve = _ => new[] { (0f, 3f) };
            _player = RiderHeadingEastLookingNorth(eyeZ: 2.5f);

            CreateNavigator().CycleNext();

            Assert.Equal(
                "Prison Guard, left, 90 degrees, 3 meters, aim 20 degrees down, 1 of 1.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void OnFoot_NothingChanges_TheWordsCountFromWhereThePlayerLooks()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (0f, 10f) };
            _player = new NavPlayerState(0f, 0f, 0f, facingX: 1f, facingY: 0f); // looking east, on foot

            CreateNavigator().CycleNext();

            Assert.Equal("Bow training, left, 90 degrees, 10 meters, 1 of 3.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ReachingAnAnnouncedCorner_SpeaksTheNextLegOnItsOwn()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) };
            var navigator = CreateNavigator();
            navigator.TurnToPath(); // arms guidance toward the corner at (5, 0)

            // The player walks to the corner; the fresh path from there is the final leg.
            _player = new NavPlayerState(4.5f, 0f, 0f, facingX: 0f, facingY: 1f);
            _paths.Resolve = _ => new[] { (0f, 10f) };
            navigator.Tick();

            var leg = _reader.Announced.Last();
            Assert.Equal("Next: Bow training, slightly left, 24 degrees, 11 meters.", leg.Text);
            Assert.Equal(AnnouncementPriority.Normal, leg.Priority);

            // Lingering at the corner must not repeat the instruction.
            int announcedCount = _reader.Announced.Count;
            navigator.Tick();
            Assert.Equal(announcedCount, _reader.Announced.Count);
        }

        [Fact]
        public void WalkingAwayFromThePath_StaysSilent()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) };
            var navigator = CreateNavigator();
            navigator.TurnToPath();
            int announcedCount = _reader.Announced.Count;

            // The player diverges (their right — guide, don't handhold): no corner is
            // ever reached, so guidance says nothing until asked again.
            _player = new NavPlayerState(-20f, -20f, 0f, facingX: 0f, facingY: 1f);
            navigator.Tick();

            Assert.Equal(announcedCount, _reader.Announced.Count);
        }

        [Fact]
        public void TurnToTarget_StillFacesTheTargetItself_WithAim()
        {
            AddThreeTargets();
            _paths.Resolve = _ => new[] { (5f, 0f), (0f, 10f) }; // path bends east...

            CreateNavigator().TurnToTarget();

            var facing = Assert.Single(_appliedFacings);
            Assert.Equal(0f, facing.X, precision: 3); // ...but the straight-line key ignores it
            Assert.Equal(1f, facing.Y, precision: 3);
            Assert.Equal("Facing Bow training, 10 meters.", _reader.Announced.Last().Text);
        }
    }
}
