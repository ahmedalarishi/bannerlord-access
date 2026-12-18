using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The status key table through the input and location seams: F1 to F4 read the
    /// four campaign lines on the map (round 86 moved them down from F6 to F9), and nothing
    /// anywhere else (missions bind the F-keys to battle orders). In character creation F4
    /// reads the panel of the choices, as F1 does there through the screen (round 150, the
    /// owner's choice): the game keeps the hero at 2 in every attribute until creation ends.
    /// </summary>
    public class MapStatusHotkeysTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation();
        private readonly FakeCampaignStatus _status = new FakeCampaignStatus();

        private MapStatusHotkeys Create() =>
            KeyTables.MapStatus(_status, _reader, _input, _location, () => _reader.Announce("The panel.", AnnouncementPriority.Interrupt));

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

        /// <summary>
        /// The hero's stats say 2 in every attribute until creation ends, so F4 reads the panel
        /// that adds the choices up. F1 reads it as every screen's F1 does, and the map's
        /// gold, party and place are not on these screens: F2 and F3 rest.
        /// </summary>
        [Fact]
        public void DuringCharacterCreation_F4ReadsThePanel_AndTheOthersLeaveItToTheScreen()
        {
            _location.IsInCharacterCreation = true;
            MapStatusHotkeys hotkeys = Create();

            Tick(hotkeys, Key.F1);
            Tick(hotkeys, Key.F2);
            Tick(hotkeys, Key.F3);
            Assert.Empty(_reader.Announced);

            Tick(hotkeys, Key.F4);
            Assert.Equal("The panel.", Last);
        }

        [Fact]
        public void EveryKey_AloneAndWithModifiers_OnTheMap()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "F1: Day 12 of Summer, year 1084. Paused.",
                    "F2: Gold 1200. Influence 15. Party 34 of 40. Morale 67",
                    "F3: At Pravend.",
                    "F4: Aldric, level 5.",
                },
                (key, held) => Pressed(onTheMap: true, inCharacterCreation: false, held, key));
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.F1, Key.F2, Key.F3, Key.F4 },
                (keys, held) => Pressed(onTheMap: true, inCharacterCreation: false, held, keys));
        }

        [Fact]
        public void EveryKey_AloneAndWithModifiers_InCharacterCreation()
        {
            KeySweep.AssertEveryKey(
                new[] { "F4: The panel." },
                (key, held) => Pressed(onTheMap: false, inCharacterCreation: true, held, key));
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
