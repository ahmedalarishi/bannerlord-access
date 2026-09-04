using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The status key table through the input and location seams: F6 to F9 read the
    /// four campaign lines on the map and during character creation, and nothing
    /// anywhere else (missions bind the F-keys to battle orders).
    /// </summary>
    public class MapStatusHotkeysTests
    {
        private sealed class FakeCampaignStatus : ICampaignStatusProvider
        {
            public string? Resources { get; set; } = "Gold 1200. Influence 15. Party 34 of 40. Morale 67";

            public bool IsCampaignActive => true;

            public string? ReadDateAndTime() => "Day 12 of Summer, year 1084. Paused.";

            public string? ReadResources() => Resources;

            public string? ReadLocation() => "At Pravend.";

            public string? ReadCharacterStats() => "Aldric, level 5.";
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeGameLocation _location = new FakeGameLocation();
        private readonly FakeCampaignStatus _status = new FakeCampaignStatus();

        private MapStatusHotkeys Create() => new MapStatusHotkeys(_status, _reader, _input, _location);

        private void Tick(MapStatusHotkeys hotkeys, Key key)
        {
            _input.Press(key);
            hotkeys.Tick();
        }

        private string Last => _reader.Announced.Last().Text;

        [Fact]
        public void OnTheMap_F6ToF9ReadTheFourStatusLines()
        {
            _location.IsOnCampaignMap = true;
            MapStatusHotkeys hotkeys = Create();

            Tick(hotkeys, Key.F6);
            Assert.Equal("Day 12 of Summer, year 1084. Paused.", Last);
            Tick(hotkeys, Key.F7);
            Assert.Equal("Gold 1200. Influence 15. Party 34 of 40. Morale 67", Last);
            Tick(hotkeys, Key.F8);
            Assert.Equal("At Pravend.", Last);
            Tick(hotkeys, Key.F9);
            Assert.Equal("Aldric, level 5.", Last);
        }

        [Fact]
        public void AnUnavailableReadSaysSo()
        {
            _location.IsOnCampaignMap = true;
            _status.Resources = null;

            Tick(Create(), Key.F7);

            Assert.Equal("Status not available.", Last);
        }

        [Fact]
        public void SilentAwayFromTheMapAndCreation()
        {
            MapStatusHotkeys hotkeys = Create();

            Tick(hotkeys, Key.F6);
            Tick(hotkeys, Key.F9);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void DuringCharacterCreation_TheKeysWork()
        {
            _location.IsInCharacterCreation = true;

            Tick(Create(), Key.F9);

            Assert.Equal("Aldric, level 5.", Last);
        }
    }
}
