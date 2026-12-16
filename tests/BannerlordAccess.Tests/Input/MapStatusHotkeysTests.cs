using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The status key table through the input and location seams: F1 to F4 read the
    /// four campaign lines on the map and during character creation (round 86 moved
    /// them down from F6 to F9), and nothing anywhere else (missions bind the F-keys
    /// to battle orders).
    /// </summary>
    public class MapStatusHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation();
        private readonly FakeCampaignStatus _status = new FakeCampaignStatus();

        private MapStatusHotkeys Create() => KeyTables.MapStatus(_status, _reader, _input, _location);

        private void Tick(MapStatusHotkeys hotkeys, Key key)
        {
            _input.Press(key);
            hotkeys.Tick();
        }

        private string Last => _reader.Announced.Last().Text;

        [Fact]
        public void OnTheMap_F1ToF4ReadTheFourStatusLines()
        {
            _location.IsOnCampaignMap = true;
            MapStatusHotkeys hotkeys = Create();

            Tick(hotkeys, Key.F1);
            Assert.Equal("Day 12 of Summer, year 1084. Paused.", Last);
            Tick(hotkeys, Key.F2);
            Assert.Equal("Gold 1200. Influence 15. Party 34 of 40. Morale 67", Last);
            Tick(hotkeys, Key.F3);
            Assert.Equal("At Pravend.", Last);
            Tick(hotkeys, Key.F4);
            Assert.Equal("Aldric, level 5.", Last);
        }

        [Fact]
        public void TheOldF6ToF9ClusterIsRetired()
        {
            _location.IsOnCampaignMap = true;
            MapStatusHotkeys hotkeys = Create();

            Tick(hotkeys, Key.F6);
            Tick(hotkeys, Key.F9);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void AnUnavailableReadSaysSo()
        {
            _location.IsOnCampaignMap = true;
            _status.Resources = null;

            Tick(Create(), Key.F2);

            Assert.Equal("Status not available.", Last);
        }

        [Fact]
        public void SilentAwayFromTheMapAndCreation()
        {
            MapStatusHotkeys hotkeys = Create();

            Tick(hotkeys, Key.F1);
            Tick(hotkeys, Key.F4);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void DuringCharacterCreation_TheKeysWork()
        {
            _location.IsInCharacterCreation = true;

            Tick(Create(), Key.F4);

            Assert.Equal("Aldric, level 5.", Last);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void EveryKey_AloneAndWithModifiers(bool onTheMap, bool inCharacterCreation)
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "F1: Day 12 of Summer, year 1084. Paused.",
                    "F2: Gold 1200. Influence 15. Party 34 of 40. Morale 67",
                    "F3: At Pravend.",
                    "F4: Aldric, level 5.",
                },
                (key, held) => Pressed(onTheMap, inCharacterCreation, held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.F1, Key.F2, Key.F3, Key.F4 },
                (keys, held) => Pressed(onTheMap, inCharacterCreation, held, keys));
        }

        [Fact]
        public void EveryKeyElsewhere_IsSilent()
        {
            KeySweep.AssertEveryKey(new string[0], (key, held) => Pressed(onTheMap: false, inCharacterCreation: false, held, key));
        }

        /// <summary>The keys go down with the given ones held, at a table of their own; what was said.</summary>
        private static string Pressed(bool onTheMap, bool inCharacterCreation, Key[] held, params Key[] keys)
        {
            var map = new MapStatusHotkeysTests();
            map._location.IsOnCampaignMap = onTheMap;
            map._location.IsInCharacterCreation = inCharacterCreation;
            MapStatusHotkeys hotkeys = map.Create();
            map._input.Hold(held);
            map._input.Press(keys);
            hotkeys.Tick();
            map._input.Press();
            hotkeys.Tick();
            return string.Join(" | ", map._reader.Announced.Select(line => line.Text));
        }
    }
}
