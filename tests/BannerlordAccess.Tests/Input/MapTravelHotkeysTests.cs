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
    /// The map travel key table through the input, location, and sentry seams, driving
    /// the real navigator over a scripted map: brackets cycle, Shift+brackets switch
    /// categories, M repeats, G travels (Shift+G belongs to the lookup table since
    /// round 86), and the game's own time keys report the resulting state a tick
    /// later — healing a stuck lock first.
    /// </summary>
    public class MapTravelHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeStuckLockSentry _sentry = new FakeStuckLockSentry();
        private readonly FakeMapTravelProvider _provider = new FakeMapTravelProvider();
        private bool _screenOwnsTheKeys;

        private MapTravelHotkeys Create()
        {
            // Party at origin: Poros 20 north (2 hours at speed 10), Ortysia 50 east.
            _provider.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            _provider.Destinations.Add(new MapDestination("ortysia", "Ortysia", 50f, 0f, MapDestinationCategories.Towns));
            var navigator = new MapTravelNavigator(_reader, _provider, new LogService(new FakeLogSink()));
            return new MapTravelHotkeys(navigator, () => _screenOwnsTheKeys, _input, _location, _sentry);
        }

        private void Tick(MapTravelHotkeys hotkeys, params Key[] keys)
        {
            _input.Press(keys);
            hotkeys.Tick();
        }

        private string Last => _reader.Announced.Last().Text;

        [Fact]
        public void BracketsCycleDestinations_AndMRepeats()
        {
            MapTravelHotkeys hotkeys = Create();

            Tick(hotkeys, Key.CloseBraces);
            Assert.Equal("Poros, north, about 2 hours away, 1 of 2.", Last);
            Tick(hotkeys, Key.CloseBraces);
            Assert.Equal("Ortysia, east, about 5 hours away, 2 of 2.", Last);
            Tick(hotkeys, Key.OpenBraces);
            Assert.StartsWith("Poros", Last);

            int spoken = _reader.Announced.Count;
            Tick(hotkeys, Key.M);
            Assert.Equal(spoken + 1, _reader.Announced.Count);
            Assert.StartsWith("Poros", Last);
        }

        [Fact]
        public void ShiftBracketsSwitchCategories()
        {
            _provider.Destinations.Add(new MapDestination("v1", "Aegosca", 0f, 5f, MapDestinationCategories.Villages));
            MapTravelHotkeys hotkeys = Create();

            _input.Hold(Key.LeftShift);
            Tick(hotkeys, Key.CloseBraces);

            Assert.Equal("Villages: 1 destination.", Last);
        }

        [Fact]
        public void GTravelsToTheSelection_AndShiftGStopsTheParty()
        {
            MapTravelHotkeys hotkeys = Create();
            Tick(hotkeys, Key.CloseBraces);

            Tick(hotkeys, Key.G);
            Assert.Equal(new[] { "poros" }, _provider.TravelRequests);
            Assert.StartsWith("Traveling to Poros", Last);

            // Shift+G is the lookup table's key (the click where the camera looks):
            // this table neither travels nor stops on it.
            int spoken = _reader.Announced.Count;
            _input.Hold(Key.LeftShift);
            Tick(hotkeys, Key.G);
            Assert.Equal(0, _provider.StopCalls);
            Assert.Single(_provider.TravelRequests);
            Assert.Equal(spoken, _reader.Announced.Count);
        }

        [Fact]
        public void TimeKeysReportTheResultingStateATickLater()
        {
            MapTravelHotkeys hotkeys = Create();

            Tick(hotkeys, Key.Space);
            Assert.Equal(1, _sentry.ClearAttempts);
            Assert.Empty(_reader.Announced);

            Tick(hotkeys);
            Assert.Equal("Time flowing.", Last);

            _provider.Party = new MapPartyState(0f, 0f, speedPerHour: 10f, isTimePaused: true);
            Tick(hotkeys, Key.D1);
            Tick(hotkeys);
            Assert.Equal("Paused.", Last);
        }

        [Fact]
        public void AStuckLockIsHealedAndAnnouncedOnTheTimeKey()
        {
            _sentry.ClearsLock = true;

            Tick(Create(), Key.Space);

            Assert.Equal("Cleared a stuck game popup.", Last);
        }

        [Fact]
        public void SilentAwayFromTheMap_OrWhileAScreenOwnsTheKeys()
        {
            MapTravelHotkeys hotkeys = Create();

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, Key.CloseBraces);
            Assert.Empty(_reader.Announced);

            _location.IsOnCampaignMap = true;
            _screenOwnsTheKeys = true;
            Tick(hotkeys, Key.CloseBraces);
            Tick(hotkeys, Key.Space);
            Assert.Empty(_reader.Announced);
            Assert.Equal(0, _sentry.Subscriptions);
        }

        [Fact]
        public void TheSentrySubscribesOnEveryLiveMapTick()
        {
            MapTravelHotkeys hotkeys = Create();

            Tick(hotkeys);
            Tick(hotkeys);

            Assert.Equal(2, _sentry.Subscriptions);
        }
    }
}
