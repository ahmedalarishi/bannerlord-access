using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// Map lookup through the real key table (round 84): a camera panned away from the
    /// party and at rest reads its point; a following camera stays quiet; Period reads
    /// on demand, on the party too; Home returns the camera through the game's own
    /// move; nothing happens off the map or while a screen owns the keys.
    /// </summary>
    public class MapLookupHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeMapLookupProvider _lookup = new FakeMapLookupProvider();
        private readonly FakeMapTravelProvider _travel = new FakeMapTravelProvider();
        private bool _screenOwnsTheKeys;

        private MapLookupHotkeys Create()
        {
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 12f, 20f, MapDestinationCategories.Towns));
            return new MapLookupHotkeys(
                _reader, _lookup, _travel, () => _screenOwnsTheKeys, _input, _location, new LogService(new FakeLogSink()));
        }

        private void Tick(MapLookupHotkeys hotkeys, float dt, params Key[] keys)
        {
            _input.Press(keys);
            hotkeys.Tick(dt);
            _input.ReleaseAll();
        }

        [Fact]
        public void APannedCameraAtRestReadsItsPoint()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(2f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(6f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);
            Tick(hotkeys, 0.016f);
            Assert.Empty(_reader.Announced);

            Tick(hotkeys, 0.2f);
            Assert.Empty(_reader.Announced);
            Tick(hotkeys, 0.2f);

            var announcement = Assert.Single(_reader.Announced);
            Assert.Equal("Steppe. Nearest: Poros, north, about 2 hours away. Your party: west, about 1 hour away.", announcement.Text);

            Tick(hotkeys, 1f); // still resting: no repeat
            Assert.Single(_reader.Announced);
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
        public void PeriodReadsThePointOnDemand_OnThePartyToo()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(0f, 0f, isLockedToParty: true);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal(
                "Steppe. Nearest: Poros, northeast, about 2 hours away. Your party is here.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void HomeReturnsTheCameraThroughTheGamesOwnMove()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(40f, 40f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Home);

            Assert.Equal(1, _lookup.ReturnCalls);
            Assert.Equal("Camera back on your party.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void OffTheMapPointsReadAsSuch()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Terrain = (_, __) => null;
            _lookup.Camera = new MapCameraPoint(900f, 900f, isLockedToParty: false);

            Tick(hotkeys, 0.016f, Key.Period);

            Assert.Equal("Off the map.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void NothingHappensOffTheMapOrUnderAScreen()
        {
            MapLookupHotkeys hotkeys = Create();
            _lookup.Camera = new MapCameraPoint(12f, 0f, isLockedToParty: false);

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, 0.016f, Key.Period);
            Tick(hotkeys, 0.016f, Key.Home);

            _location.IsOnCampaignMap = true;
            _screenOwnsTheKeys = true;
            Tick(hotkeys, 0.016f, Key.Period);
            Tick(hotkeys, 0.016f, Key.Home);

            Assert.Empty(_reader.Announced);
            Assert.Equal(0, _lookup.ReturnCalls);
        }
    }
}
