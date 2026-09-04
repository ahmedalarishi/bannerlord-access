using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// On-demand campaign status keys, active on the campaign map and during character
    /// creation (the hero exists there, so cumulative attributes are readable while
    /// making story choices). F6 date/time, F7 gold and party, F8 location, F9 character
    /// stats. F5 is bound by the map (verified from MapHotKeyCategory); F6-F9 are free.
    /// Not active in missions: F-keys carry battle orders there. Keys and location come
    /// through seams, so the table runs under the offline tests.
    /// </summary>
    public sealed class MapStatusHotkeys
    {
        private readonly ICampaignStatusProvider _status;
        private readonly IScreenReaderService _screenReader;
        private readonly IInputSource _input;
        private readonly IGameLocation _location;

        public MapStatusHotkeys(
            ICampaignStatusProvider status, IScreenReaderService screenReader,
            IInputSource input, IGameLocation location)
        {
            _status = status;
            _screenReader = screenReader;
            _input = input;
            _location = location;
        }

        public void Tick()
        {
            if (!_location.IsOnCampaignMap && !_location.IsInCharacterCreation)
            {
                return;
            }

            if (_input.IsKeyPressed(Key.F6))
            {
                Announce(_status.ReadDateAndTime());
            }
            else if (_input.IsKeyPressed(Key.F7))
            {
                Announce(_status.ReadResources());
            }
            else if (_input.IsKeyPressed(Key.F8))
            {
                Announce(_status.ReadLocation());
            }
            else if (_input.IsKeyPressed(Key.F9))
            {
                Announce(_status.ReadCharacterStats());
            }
        }

        private void Announce(string? text)
        {
            _screenReader.Announce(text ?? "Status not available.", AnnouncementPriority.Interrupt);
        }
    }
}
