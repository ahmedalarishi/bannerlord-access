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
    /// The map travel key table through the input and location seams, driving the real
    /// navigator over a scripted map: brackets cycle, Shift+brackets switch categories, M
    /// repeats, and G travels (Shift+G belongs to the lookup table since round 86). The game's
    /// own time keys have a table of their own since round 158, MapTimeHotkeys.
    /// </summary>
    public class MapTravelHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeMapTravelProvider _provider = new FakeMapTravelProvider();
        private MapKeysReach _reach = MapKeysReach.Everything;

        private MapTravelHotkeys Create()
        {
            // Party at origin: Poros 20 north (2 hours at speed 10), Ortysia 50 east.
            _provider.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            _provider.Destinations.Add(new MapDestination("ortysia", "Ortysia", 50f, 0f, MapDestinationCategories.Towns));
            var navigator = new MapTravelNavigator(_reader, _provider, new LogService(new FakeLogSink()));
            return KeyTables.MapTravel(navigator, () => _reach, _input, _location);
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
        public void SilentAwayFromTheMap_OrWhileAScreenOwnsTheKeys()
        {
            MapTravelHotkeys hotkeys = Create();

            _location.IsOnCampaignMap = false;
            Tick(hotkeys, Key.CloseBraces);
            Assert.Empty(_reader.Announced);

            _location.IsOnCampaignMap = true;
            _reach = MapKeysReach.Nothing;
            Tick(hotkeys, Key.CloseBraces);
            Assert.Empty(_reader.Announced);
        }

        /// <summary>
        /// Round 152, captivity: under a wait with nothing to choose nothing of the map moves.
        /// The brackets and M read the places around, and G says the game's own reason. The same
        /// where the player turned to the map from a menu that waits (round 158).
        /// </summary>
        [Theory]
        [InlineData(MapKeysReach.TimeAndLook)]
        [InlineData(MapKeysReach.TurnedTo)]
        public void UnderAWait_TheReadingKeysAnswer_AndGSaysTheGamesReason(MapKeysReach reach)
        {
            MapTravelHotkeys hotkeys = Create();
            _reach = reach;
            _provider.MapActionRefusalText = "You cannot perform this action while you are imprisoned.";

            Tick(hotkeys, Key.CloseBraces);
            Assert.Equal("Poros, north, about 2 hours away, 1 of 2.", Last);
            Tick(hotkeys, Key.M);
            Assert.StartsWith("Poros", Last);
            Tick(hotkeys, Key.G);
            Assert.Equal("You cannot perform this action while you are imprisoned.", Last);
            Assert.Empty(_provider.TravelRequests);
        }

        /// <summary>
        /// The game has a reason for a prisoner and for a siege, and none for one who waits in a
        /// town (CampaignUIHelper.GetMapScreenActionIsEnabledWithReason, read from the game's code,
        /// v1.5.7). It moves neither the party nor the camera at any menu, so the mod says that.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void WhereTheGameGivesNoReason_GSaysThatAMenuIsOpen(string? reason)
        {
            MapTravelHotkeys hotkeys = Create();
            _reach = MapKeysReach.TurnedTo;
            _provider.MapActionRefusalText = reason;

            Tick(hotkeys, Key.CloseBraces);
            Tick(hotkeys, Key.G);

            Assert.Equal("Not while a menu is open.", Last);
            Assert.Empty(_provider.TravelRequests);
        }

        /// <summary>
        /// Keys go down with the given ones held and come up in the next frame, on a map of
        /// their own with three kinds of places. The middle town is chosen.
        /// </summary>
        private static string Pressed(Key[] held, params Key[] keys)
        {
            var map = new MapTravelHotkeysTests();
            MapTravelHotkeys hotkeys = map.Create();
            map._provider.Destinations.Add(new MapDestination("epicrotea", "Epicrotea", 0f, 80f, MapDestinationCategories.Towns));
            map._provider.Destinations.Add(new MapDestination("v1", "Aegosca", 0f, 5f, MapDestinationCategories.Villages));
            map._provider.Destinations.Add(new MapDestination("v2", "Elipa", 0f, 6f, MapDestinationCategories.Villages));
            map._provider.Destinations.Add(new MapDestination("c1", "Onira Castle", 0f, 7f, MapDestinationCategories.Castles));
            map.Tick(hotkeys, Key.CloseBraces);
            map.Tick(hotkeys, Key.CloseBraces);
            map.Tick(hotkeys);

            int spoken = map._reader.Announced.Count;
            map._input.Hold(held);
            map.Tick(hotkeys, keys);
            map.Tick(hotkeys);
            return string.Join(" | ", map._reader.Announced.Skip(spoken).Select(line => line.Text)
                .Concat(map._provider.TravelRequests.Select(place => "goes to " + place)));
        }

        [Fact]
        public void EveryKey_AloneWithShiftWithCtrlAndWithBoth()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "OpenBraces: Poros, north, about 2 hours away, 1 of 3.; Shift: Villages: 2 destinations.; Ctrl+Shift: Villages: 2 destinations.",
                    "CloseBraces: Epicrotea, north, about 8 hours away, 3 of 3.; Shift: Castles: 1 destination.; Ctrl+Shift: Castles: 1 destination.",
                    "G: Traveling to Ortysia, about 5 hours away. | goes to ortysia; Shift: nothing; Ctrl+Shift: nothing",
                    "M: Ortysia, east, about 5 hours away, 2 of 3.; Ctrl: nothing; Ctrl+Shift: nothing",
                },
                (key, held) => Pressed(held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.CloseBraces, Key.OpenBraces, Key.M, Key.G },
                (keys, held) => Pressed(held, keys));
        }
    }
}
