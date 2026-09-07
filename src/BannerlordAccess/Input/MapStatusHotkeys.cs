using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// On-demand campaign status keys, active on the campaign map and during character
    /// creation (the hero exists there, so cumulative attributes are readable while
    /// making story choices). F1 date/time, F2 gold and party, F3 location, F4 character
    /// stats (round 86, the user's choice: the cluster moved down from F6 to F9). F1 to
    /// F4 are bound nowhere on the map or in character creation — every key category
    /// was checked (v1.4.8): the map binds only F5 for quick save, and the order keys
    /// F1 to F9 live in missions, where this table is inactive. Keys and location come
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

            if (_input.IsKeyPressed(Key.F1))
            {
                Announce(_status.ReadDateAndTime());
            }
            else if (_input.IsKeyPressed(Key.F2))
            {
                Announce(_status.ReadResources());
            }
            else if (_input.IsKeyPressed(Key.F3))
            {
                Announce(_status.ReadLocation());
            }
            else if (_input.IsKeyPressed(Key.F4))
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
