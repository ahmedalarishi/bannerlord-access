using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// Map lookup through the real key table (rounds 84 and 85): a camera panned away
    /// from the party and at rest speaks one short line; a following camera stays
    /// quiet; Period reads the details, on the party too; Shift+G clicks where the
    /// camera looks (travel there, or hold position on the party); PageUp and
    /// PageDown zoom with tap-or-hold; Home returns the camera through the game's own
    /// move; nothing happens off the map or while a screen owns the keys.
    /// </summary>
    public class MapLookupHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeMapLookupProvider _lookup = new FakeMapLookupProvider();
        private readonly FakeMapTravelProvider _travel = new FakeMapTravelProvider();
        private MapKeysReach _reach = MapKeysReach.Everything;

        private MapLookupHotkeys Create()
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 12f, 20f, MapDestinationCategories.Towns));
            var log = new LogService(new FakeLogSink());
            return KeyTables.MapLookup(
                _reader, _lookup, new MapTravelNavigator(_reader, _travel, log), () => _reach, _input, _location, log);
        }

        private void Tick(MapLookupHotkeys hotkeys, float dt, params Key[] keys)
        {
            _input.Press(keys);
            hotkeys.Tick(dt);
            _input.ReleaseAll();
        }

        private string Last => _reader.Announced.Last().Text;

        private void ShiftG(MapLookupHotkeys hotkeys)
        {
            _input.Hold(Key.LeftShift);
            Tick(hotkeys, 0.016f, Key.G);
        }

        [Fact]
        public void APannedCameraAtRestSpeaksOneShortLine()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(6f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            Assert.Empty(_reader.Announced);

            Tick(hotkeys, 0.2f);
            Assert.Empty(_reader.Announced);
            Tick(hotkeys, 0.2f);

            var announcement = Assert.Single(_reader.Announced);
            Assert.Equal("Steppe, east, about 2 hours away.", announcement.Text);

            Tick(hotkeys, 1f); // still resting: no repeat
            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void InTheFrameAKeyActs_OnlyItsAnswerIsSaid_AndNotTheRestingCamerasLine()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            Tick(hotkeys, 0.2f);

            // By this frame the camera has rested long enough for its line.
            Tick(hotkeys, 0.2f, Key.Period);

            var announcement = Assert.Single(_reader.Announced);
            Assert.Contains("Nearest settlement", announcement.Text);
        }

        [Fact]
        public void ACameraFollowingThePartyStaysQuiet()
        {
            MapLookupHotkeys hotkeys = Create();
            for (int i = 0; i < 5; i++)
            {
                _lookup.Camera = new MapCameraPoint(i * 3f, 0f, isLockedToParty: true);
                Tick(hotkeys, 0.016f);
            }

            Tick(hotkeys, 1f);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void PeriodReadsTheDetails_WithThePenaltyAndTheNearestSettlement()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => new MapTerrain("Forest", 30);
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(
                "Forest, east, about 1 hour away. Slows travel by up to 30 percent. Nearest settlement: Poros, north, about 2 hours away.",
                Last);
        }

        [Fact]
        public void PeriodOnThePartyReadsItsSpeedBreakdown_EvenWhenTheFollowingCameraLags()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.PartySpeed = "Party Speed. Base: 4.6. Total: 4.3";
            // The camera follows the party but its point lags a few units behind.
            _lookup.Camera = new MapCameraPoint(-4f, 0f, isLockedToParty: true);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(
                "Steppe, your party is here. Party Speed. Base: 4.6. Total: 4.3. Nearest settlement: Poros, northeast, about 2 hours away.",
                Last);
        }

        [Fact]
        public void ShiftGTravelsToThePointLikeAMapClick_AndTheCameraFollowsThePartyAgain()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true);
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);

            ShiftG(hotkeys);

            Assert.Equal((0f, 20f), Assert.Single(_travel.PointTravelRequests));
            Assert.Equal("Traveling there, about 2 hours away. Time is paused, press Space to start.", Last);
            Assert.Equal(1, _lookup.FollowCalls);
        }

        [Fact]
        public void ShiftGOnThePartyIsTheClickOnYourOwnParty_HoldPosition()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0.5f, 0f, isLockedToParty: false);
            ShiftG(hotkeys);
            Assert.Equal("Holding position.", Last);
            Assert.Equal(1, _travel.StopCalls);

            _lookup.Camera = new MapCameraPoint(30f, 0f, isLockedToParty: true);
            ShiftG(hotkeys);
            Assert.Equal(2, _travel.StopCalls);

            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _lookup.FollowCalls);
        }

        [Fact]
        public void BareGIsTheTravelTablesKey_NotTheLookups()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.G);

            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _travel.StopCalls);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void ARefusedPointTravelLeavesTheCameraWhereItIs()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.PointVerdict = PointTravelVerdict.Unreachable;
            _lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);

            ShiftG(hotkeys);

            Assert.Equal("Cannot travel there.", Last);
            Assert.Equal(0, _lookup.FollowCalls);
        }

        [Fact]
        public void PageUpZoomsInByOneNotch_PageDownOut_AndSpeaksTheHeight()
        {
            // Distance 38: one notch is a tenth of 58 = 5.8 (the game's wheel step).
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);

            Tick(hotkeys, 0.016f, Key.PageUp);
            Assert.Equal(32.2f, Assert.Single(_lookup.ZoomTargets), 2);
            Assert.Equal("Camera height 15 percent.", Last);

            Tick(hotkeys, 0.016f, Key.PageDown);
            Assert.Equal(37.42f, _lookup.ZoomTargets.Last(), 2);
            Assert.Equal("Camera height 17 percent.", Last);
        }

        [Fact]
        public void ZoomStopsAtTheGamesLimits()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Zoom = new MapCameraZoom(4f, 4f, 2.5f, 202.5f);

            Tick(hotkeys, 0.016f, Key.PageUp);

            Assert.Equal(2.5f, _lookup.ZoomTargets.Last(), 3);
            Assert.Equal("Closest view.", Last);
        }

        [Fact]
        public void AHeldZoomKeyKeepsGoingAndSpeaksOnceOnRelease()
        {
            MapLookupHotkeys hotkeys = Create();

            _input.Press(Key.PageDown);
            hotkeys.Tick(0.016f); // the tap: one notch, spoken
            Assert.Single(_reader.Announced);
            float afterTap = _lookup.ZoomTargets.Last();

            _input.Press();
            _input.Hold(Key.PageDown);
            hotkeys.Tick(0.2f); // still inside the hold delay
            Assert.Equal(afterTap, _lookup.ZoomTargets.Last());
            hotkeys.Tick(0.2f); // past the delay: continuous
            hotkeys.Tick(0.2f);
            Assert.True(_lookup.ZoomTargets.Last() > afterTap);
            Assert.Single(_reader.Announced); // no chatter while held

            _input.ReleaseAll();
            hotkeys.Tick(0.016f);
            Assert.Equal(2, _reader.Announced.Count);
            Assert.StartsWith("Camera height", Last);
        }

        [Fact]
        public void HomeReturnsTheCameraThroughTheGamesOwnMove()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(40f, 40f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Home);

            Assert.Equal(1, _lookup.ReturnCalls);
            Assert.Equal("Camera back on your party.", Last);
        }

        [Fact]
        public void OffTheMapPointsReadAsSuch()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => null;
            _lookup.Camera = new MapCameraPoint(900f, 900f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal("Off the map.", Last);
        }

        [Fact]
        public void APointWithoutGround_IsReadLikeAnyOther()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => new MapTerrain(string.Empty);
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.StartsWith("No open ground, east, ", Last);
        }

        /// <summary>Where the party cannot be read there is no direction and no way to say: the ground is said alone, by the camera at rest and by Period.</summary>
        [Fact]
        public void WithoutAParty_TheGroundIsSaidAlone()
        {
            MapLookupHotkeys hotkeys = Create();
            _travel.Party = null;
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(20f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);

            Tick(hotkeys, 0.5f);
            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(new[] { "Steppe", "Steppe" }, _reader.Announced.Select(line => line.Text));
        }

        [Fact]
        public void NothingHappensOffTheMapOrUnderAScreen()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, 0.016f, Key.Period);
            Tick(hotkeys, 0.016f, Key.Home);
            ShiftG(hotkeys);
            Tick(hotkeys, 0.016f, Key.PageUp);

            _location.IsOnCampaignMap = true;
            _reach = MapKeysReach.Nothing;
            Tick(hotkeys, 0.016f, Key.Period);
            Tick(hotkeys, 0.016f, Key.Home);
            ShiftG(hotkeys);
            Tick(hotkeys, 0.016f, Key.PageDown);

            Assert.Empty(_reader.Announced);
            Assert.Equal(0, _lookup.ReturnCalls);
            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _travel.StopCalls);
            Assert.Empty(_lookup.ZoomTargets);
        }

        /// <summary>
        /// Round 152, captivity: under a wait with nothing to choose the camera follows the captor,
        /// and no key of the game's pans it at a menu (MapCameraView, read from the game's code,
        /// v1.5.7). Period and the zoom answer as on the map. Home and Shift plus G, which would
        /// move the camera or the party, say the game's own reason. A camera that moves with the
        /// captor reads no line of its own.
        /// </summary>
        [Fact]
        public void UnderAWaitWithNothingToChoose_PeriodAndTheZoomAnswer_AndWhatWouldMoveSaysTheGamesReason()
        {
            const string Reason = "You cannot perform this action while you are imprisoned.";
            MapLookupHotkeys hotkeys = Create();
            _reach = MapKeysReach.TimeAndLook;
            _travel.MapActionRefusalText = Reason;
            _lookup.Camera = new MapCameraPoint(6f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            Tick(hotkeys, 0.5f);
            Assert.Empty(_reader.Announced);

            Tick(hotkeys, 0.016f, Key.Period);
            Assert.StartsWith("Steppe, your party is here.", Last);
            Tick(hotkeys, 0.016f, Key.PageUp);
            Assert.NotEmpty(_lookup.ZoomTargets);
            Tick(hotkeys, 0.016f, Key.Home);
            Assert.Equal(Reason, Last);
            ShiftG(hotkeys);
            Assert.Equal(Reason, Last);
            Assert.Equal(0, _lookup.ReturnCalls);
            Assert.Empty(_travel.PointTravelRequests);
            Assert.Equal(0, _travel.StopCalls);
        }

        /// <summary>
        /// Keys go down with the given ones held and come up in the next frame, on a map of
        /// their own. The camera rests away from the party.
        /// </summary>
        private static string Pressed(Key[] held, params Key[] keys)
        {
            var map = new MapLookupHotkeysTests();
            MapLookupHotkeys hotkeys = map.Create();
            map._lookup.Camera = new MapCameraPoint(0f, 20f, isLockedToParty: false);
            map.Tick(hotkeys, 0.016f);
            map._input.Hold(held);
            map.Tick(hotkeys, 0.016f, keys);
            map.Tick(hotkeys, 0.016f);
            return string.Join(" | ", map._reader.Announced.Select(line => line.Text)
                .Concat(map._travel.PointTravelRequests.Select(point => $"goes to {point.X:F0}, {point.Y:F0}")));
        }

        [Fact]
        public void EveryKey_AloneWithShiftWithCtrlAndWithBoth()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "G: nothing; Shift: Traveling there, about 2 hours away. | goes to 0, 20; Ctrl+Shift: Traveling there, about 2 hours away. | goes to 0, 20",
                    "Period: Steppe, north, about 2 hours away. Nearest settlement: Poros, east, about 1 hour away.",
                    "Home: Camera back on your party.",
                    "PageUp: Camera height 15 percent.",
                    "PageDown: Camera height 21 percent.",
                },
                (key, held) => Pressed(held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.Home, Key.Period, Key.G },
                (keys, held) => Pressed(held, keys));
        }
    }
}
